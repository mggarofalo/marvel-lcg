using System.Collections.Immutable;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Rules.Tests.Play;

/// <summary>What a thwart ignores is left out of the rules that would bind it, and nothing else is.</summary>
public sealed class ThwartIgnoredTests : BasicPowerTestBase
{
    private static readonly ImmutableSortedSet<string> Nothing = Ignorable.None;
    private static readonly ImmutableSortedSet<string> Crisis = Ignorable.None.Add(Ignorable.Crisis);
    private static readonly ImmutableSortedSet<string> Patrol = Ignorable.None.Add(Ignorable.Patrol);
    private static readonly ImmutableSortedSet<string> Both = Crisis.Add(Ignorable.Patrol);

    private static (World World, Printed Printed, Card Main) Bound(bool crisis, bool patrol)
    {
        var printed = new Printed().With("sideScheme", ("Crisis", "1")).With("minion", ("Patrol", "1"), ("HP", "3"));
        var world = Board(printed);
        var main = world.TheCardIn(DeckType.MainSchemesArea)!;
        main.PlaceTokens("k_threat", 5);
        if (crisis) world.CreateCard("sideScheme", world.AreaOf(DeckType.SideSchemesArea)).PlaceTokens("k_threat", 2);
        if (patrol) world.CreateCard("minion", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        return (world, printed, main);
    }

    private static ImmutableSortedSet<string> Set(string names) => names switch
    {
        "" => Nothing, "crisis" => Crisis, "patrol" => Patrol, _ => Both,
    };

    [Rule("rr:ignore")]
    [Rule("rr:crisis-icon.1")]
    [Rule("rr:patrol.1")]
    [Theory]
    [InlineData(false, false, "", true)]
    [InlineData(true, false, "", false)]
    [InlineData(false, true, "", false)]
    [InlineData(true, false, "crisis", true)]
    [InlineData(true, false, "patrol", false)]
    [InlineData(false, true, "patrol", true)]
    [InlineData(false, true, "crisis", false)]
    [InlineData(true, true, "crisis", false)]
    [InlineData(true, true, "patrol", false)]
    [InlineData(true, true, "both", true)]
    public void TheMainSchemeIsThwartableExactlyWhenEverythingBindingItIsIgnored(bool crisis, bool patrol, string ignored, bool thwartable)
    {
        // rr:ignore: "An ability that ignores some ability, icon, or cost treats that ability,
        // icon, or cost as not being in effect or present while that ability is resolving."
        // rr:crisis-icon.1: "Player cards cannot remove threat from the main scheme."
        // rr:patrol.1: "The engaged player cannot thwart the main scheme."
        var (world, printed, main) = Bound(crisis, patrol);
        Assert.Equal(thwartable, BasicPowers.Thwartable(world, printed, 0, Set(ignored)).Any(scheme => scheme.ObjectId == main.ObjectId));
    }

    [Rule("rr:ignore")]
    [Rule("rr:patrol.1")]
    [Theory]
    [InlineData("", false)]
    [InlineData("crisis", false)]
    [InlineData("patrol", true)]
    public void AThwartWhoseTargetIsNotChosenIsStoppedByPatrolUnlessItIgnoresPatrol(string ignored, bool allowed)
    {
        // rr:patrol.1 forbids the thwart, not only the choice of its target.
        var (world, printed, main) = Bound(crisis: false, patrol: true);
        Assert.Equal(allowed, BasicThwartPowers.CanAutomaticallyThwart(world, printed, 0, main, Set(ignored)));
        Assert.False(BasicThwartPowers.CanAutomaticallyThwart(world, printed, 0, main));
    }

    [Rule("rr:crisis-icon.1")]
    [Rule("rr:crisis-icon.2")]
    [Rule("rr:ignore")]
    [Fact]
    public void ACrisisIconBindsTheMainSchemeAloneAndNotAnAbilityThatIgnoresIt()
    {
        var (world, printed, main) = Bound(crisis: true, patrol: false);
        var side = world.AreaOf(DeckType.SideSchemesArea).Cards[0];
        Assert.True(MainScheme.CrisisBinds(world, printed, main, Nothing));
        Assert.True(MainScheme.CrisisBinds(world, printed, main, Patrol));
        Assert.False(MainScheme.CrisisBinds(world, printed, main, Crisis));
        Assert.False(MainScheme.CrisisBinds(world, printed, side, Nothing));
        var (open, facts, free) = Bound(crisis: false, patrol: false);
        Assert.False(MainScheme.CrisisBinds(open, facts, free, Nothing));
        Assert.False(MainScheme.CrisisBinds(main, Nothing, crisis: false));
        Assert.True(MainScheme.CrisisBinds(main, Nothing, crisis: true));
    }

    [Rule("rr:ignore")]
    [Rule("rr:crisis-icon.1")]
    [Fact]
    public void AScheduledThwartHoldsWhatItIgnores()
    {
        // What the thwart ignores is read once as it is scheduled and held by the thwart; holding
        // it there is our choice.
        var (world, printed, main) = Bound(crisis: true, patrol: false);
        var source = world.CreateCard("event", world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0));
        BasicThwartPowers.CardThwart(world, printed, new(0, source, main, 4, "event") { Ignores = Crisis, MayIgnore = Crisis }, []);
        var step = Assert.Single(world.Agenda.Outstanding, step => step.Operation is CharacterThwartOperation);
        Assert.Equal(Crisis, ((CharacterThwartOperation)step.Operation!).Thwart.Ignores);
    }

    [Rule("rr:target.3.3")]
    [Rule("rr:initiating-abilities.step.2")]
    [Rule("rr:crisis-icon.1")]
    [Theory]
    [InlineData("", "", false)]
    [InlineData("", "crisis", true)]
    [InlineData("crisis", "crisis", true)]
    [InlineData("", "patrol", false)]
    public void SchedulingAcceptsATargetAnyReadingOfTheThwartsTextMakesLegal(string holds, string may, bool scheduled)
    {
        // rr:target.3.3: "The cost of an ability or game function is not considered when
        // determining if that ability or game function can affect a target." A target judged at
        // initiation is not refused because paying made the thwart's own condition false, so the
        // check made at scheduling reads everything the text can ignore. A target no reading
        // makes legal is still refused.
        var (world, printed, main) = Bound(crisis: true, patrol: false);
        var source = world.CreateCard("event", world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0));
        var power = new CardPowerInvocation(0, source, main, 4, "event") { Ignores = Set(holds), MayIgnore = Set(may) };
        if (scheduled)
        {
            BasicThwartPowers.CardThwart(world, printed, power, []);
            Assert.Contains(world.Agenda.Outstanding, step => step.Operation is CharacterThwartOperation);
        }
        else
        {
            Assert.Throws<RulesNotImplementedException>(() => BasicThwartPowers.CardThwart(world, printed, power, []));
        }
    }

    [Rule("rr:ignore")]
    [Fact]
    public void OnlyAThwartHasThingsItCanIgnore()
    {
        // The names a rule of each kind of activity reads; which activities have any is the
        // engine's catalog, taken from the rules that read them.
        Assert.Equal([Ignorable.Crisis, Ignorable.Patrol], Ignorable.During(Marvel.Rules.Timing.ActivityKind.Thwart).Order(StringComparer.Ordinal));
        Assert.Empty(Ignorable.During(Marvel.Rules.Timing.ActivityKind.Attack));
        Assert.Empty(Ignorable.During(Marvel.Rules.Timing.ActivityKind.Activation));
    }
}

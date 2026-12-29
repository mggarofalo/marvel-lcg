using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>An interrupt to the consequential damage an ally would take, and to no other damage.</summary>
public sealed class ConsequentialDamageInterruptTests
{
    // Printed 42020 Cannonball: "Interrupt: When Cannonball would take any amount of consequential
    // damage, reduce that amount by X, where X is the number of AERIAL cards in your hand."
    private const string Holder = "42020";
    private const string Aerial = "01005";

    private static AbilityRunner Runner(string timing = "Interrupt") => new(AbilityCatalog.Parse($$$"""
        {"cards":[{"card":"{{{Holder}}}","abilities":[{
          "trigger":{"event":"WhenConsequentialDamageWouldBeDealt","timing":"{{{timing}}}","damage":"taken","target":"this"},
          "effect":{"preventDamage":{"card":"trigger.target","amount":{"count":{"select":{"in":"yourHand","trait":"AERIAL"} } } } } }]}]}
        """));

    private static (World World, Card Ally) Board(AbilityRunner runner, int aerial, bool tough = false)
    {
        Card? ally = null;
        var (_, world) = Playing(board =>
        {
            ally = board.CreateCard(Holder, board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
            foreach (var held in board.Seats[0].Hand.Cards.ToArray()) World.MoveToTop(held, board.Seats[0].Deck);
            for (int index = 0; index < aerial; index++) board.CreateCard(Aerial, board.Seats[0].Hand);
            if (tough) Statuses.Give(board, ally, Statuses.Tough);
        }, hero: true, abilities: runner);
        return (world, ally!);
    }

    private static void Attack(World world, Card ally) => BasicPowers.AllyPower(
        world, world.Facts, ally, world.TheCardIn(DeckType.VillainArea)!, BasicPowers.AttackVerb, []);

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 0)]
    [InlineData(3, 0)]
    [Rule("rr:prevent.1")]
    [Rule("rr:consequential-damage.1")]
    public void TheAllyTakesItsConsequentialDamageLessTheAmountReduced(int aerial, int taken)
    {
        // rr:prevent.1: "When damage is prevented, reduce the amount of damage the target takes".
        var runner = Runner();
        var (world, ally) = Board(runner, aerial);
        Assert.Equal(2, world.Facts.ConsequentialDamage(ally.FaceId, "ATK"));

        Attack(world, ally);
        var prompt = Sequence.Work(world, world.Facts, runner, [])!;
        Sequence.Answer(world, world.Facts, runner, prompt, new(Assert.Single(prompt.Affordances).Id, []), []);
        Sequence.Finish(world, world.Facts, runner, []);

        Assert.Equal(taken, ally.Damage);
    }

    [Fact]
    [Rule("rr:prevent.1")]
    public void AReductionThatComesToNothingReducesNothing()
    {
        // "reduce the amount of damage the target takes": by X, and X is 0 with no AERIAL card in hand.
        var runner = Runner();
        var (world, ally) = Board(runner, aerial: 0);

        Attack(world, ally);
        var prompt = Sequence.Work(world, world.Facts, runner, [])!;
        Sequence.Answer(world, world.Facts, runner, prompt, new(Assert.Single(prompt.Affordances).Id, []), []);
        Sequence.Finish(world, world.Facts, runner, []);

        // Two consequential damage on two hit points: taken in full, he is defeated.
        Assert.Equal(DeckType.DiscardPile, ally.Area.Type);
    }

    [Fact]
    [Rule("rr:consequential-damage.1")]
    public void OrdinaryDamageToTheAllyIsNotConsequentialDamage()
    {
        var runner = Runner();
        var (world, ally) = Board(runner, aerial: 2);
        var villain = world.TheCardIn(DeckType.VillainArea)!;

        DamagePlacement.Resolve(world, world.Facts, new DamageRequest(villain, ally, 1, "test", "Damage"), []);

        Assert.Null(Sequence.Work(world, world.Facts, runner, []));
        Assert.Equal(1, ally.Damage);
    }

    [Fact]
    [Rule("rr:tough.2")]
    public void AToughStatusCardPreventsTheDamageBeforeTheInterruptCould()
    {
        // ruling:67496593f4b1ff67: "the consequential damage dealt to her would be prevented by Tough".
        var runner = Runner();
        var (world, ally) = Board(runner, aerial: 1, tough: true);

        Attack(world, ally);

        Assert.Null(Sequence.Work(world, world.Facts, runner, []));
        Assert.Equal(0, ally.Damage);
        Assert.False(Statuses.Has(world, ally, Statuses.Tough));
    }

    [Theory]
    [InlineData("Response")]
    [InlineData("Action")]
    public void TheDamageIsQualifiedOnlyInAnInterrupt(string timing)
    {
        var failure = Assert.Throws<AbilityException>(() => Runner(timing));

        Assert.Contains("qualifies damage outside a damage interrupt", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheDamageOfAnyOtherConditionIsNotQualified()
    {
        var failure = Assert.Throws<AbilityException>(() => new AbilityRunner(AbilityCatalog.Parse($$$"""
            {"cards":[{"card":"{{{Holder}}}","abilities":[{
              "trigger":{"event":"WhenAttackExcessDamageWouldBeDealt","timing":"Interrupt","damage":"taken","target":"this"},
              "effect":{"draw":{"player":"you","count":1} } }]}]}
            """)));

        Assert.Contains("qualifies damage outside a damage interrupt", failure.Message, StringComparison.Ordinal);
    }
}

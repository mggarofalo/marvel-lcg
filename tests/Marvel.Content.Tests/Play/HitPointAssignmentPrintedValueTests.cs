using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>A hit-point dial set to a value a card prints, on the live board and on a projected one.</summary>
public sealed class HitPointAssignmentPrintedValueTests
{
    private const string HelaUnbounded = "21136b";
    private const string HelaNumbered = "21136a";
    private const string PrintedHitPoints = """{"measure":{"of":"CARD","total":"health","printed":"true"}}""";

    [Fact]
    [Rule("rr:hit-points")]
    public void ADialIsSetToTheHitPointsItsCardPrints()
    {
        // rr:hit-points.1: "An identity's printed hit point value". Spider-Man prints 10.
        var runner = ActionAbilitySupportFixtures.Runner(AuthoredCards.AuntMay, "Action", Set("you", "you"));
        Card? source = null;
        var (game, world) = ActionAbilitySupportFixtures6.Playing(board =>
        {
            board.Seats[0].IdentityCard.TakeDamage(7);
            source = board.CreateCard(AuthoredCards.AuntMay, board.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0));
        }, abilities: runner);
        var identity = world.Seats[0].IdentityCard;

        game.Resolve(Decision.Take(Assert.Single(game.Pending!.Affordances,
            item => item.AnchorId == source!.ObjectId && item.Verb == Game.ActionVerb).Id));

        Assert.Equal(10, DamagePlacement.Health(world, world.Facts, identity) - identity.Damage);
    }

    [Fact]
    [Rule("rr:hit-points")]
    public void ADialAlreadyAtItsPrintedValueDoesNotChangeSoTheAbilityIsNotOffered()
    {
        var runner = ActionAbilitySupportFixtures.Runner(AuthoredCards.AuntMay, "Action",
            "{\"then\":{\"effect\":" + Set("you", "you") + ",\"then\":{\"discard\":\"this\"}}}");
        Card? source = null;
        var (game, _) = ActionAbilitySupportFixtures6.Playing(board =>
            source = board.CreateCard(AuthoredCards.AuntMay, board.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0)),
            abilities: runner);

        Assert.DoesNotContain(game.Pending!.Affordances, item => item.AnchorId == source!.ObjectId && item.Verb == Game.ActionVerb);
    }

    [Fact]
    [Rule("rr:per-player-icon")]
    public void AWrittenPerPlayerValueIsMultipliedByThePlayersWhoStarted()
    {
        // "multiplies that value by the number of players who started the scenario": two players, 3 each.
        var runner = ActionAbilitySupportFixtures.Runner(AuthoredCards.AuntMay, "Action",
            """{"setHitPoints":{"card":"theVillain","amount":{"perPlayer":3}}}""");
        Card? source = null;
        var (game, world) = ActionAbilitySupportFixtures6.Playing(board =>
            source = board.CreateCard(AuthoredCards.AuntMay, board.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0)),
            heroes: ["spider_man", "captain_marvel"], abilities: runner);
        var villain = world.TheCardIn(DeckType.VillainArea)!;

        game.Resolve(Decision.Take(Assert.Single(game.Pending!.Affordances,
            item => item.AnchorId == source!.ObjectId && item.Verb == Game.ActionVerb).Id));

        Assert.Equal(6, DamagePlacement.Health(world, world.Facts, villain) - villain.Damage);
    }

    [Fact]
    [Rule("rr:hit-points")]
    public void PrintedHitPointsThatAreNoNumberRaiseAndSetNoDial()
    {
        // Hela's second side prints HP as unbounded. Zero, or her other side's number, would be a guess.
        var (world, groups, _) = WreckingProjectionFixture.Create(firstVillain: HelaUnbounded);
        var hela = groups[0].Villain;
        var scope = ResolvedBy(world, hela);
        var effect = Effect("this");
        var state = new AreaProjectionState(scope.Context);

        Assert.Throws<RulesNotImplementedException>(() => AbilityHitPointAssignment.Outcome(effect, scope));
        Assert.Throws<RulesNotImplementedException>(() => AbilityHitPointAssignment.ProjectedOutcome(effect, state, scope.Context));
        Assert.Equal(0, hela.Damage);
    }

    [Fact]
    [Rule("rr:flip")]
    public void ABoardProjectedThroughAFlipReadsTheFaceThatNowShows()
    {
        // rr:flip: "the face that was faceup is now facedown". Ruling 7130a7550f1a2d8b reads the
        // per-player value of the side a villain has flipped to. Hela's first side prints 8 per
        // player; the side showing on the live board prints no number.
        var (world, groups, _) = WreckingProjectionFixture.Create(firstVillain: $"{HelaUnbounded},{HelaNumbered}");
        var hela = groups[0].Villain;
        hela.TakeDamage(3);
        var scope = ResolvedBy(world, hela);
        var effect = Effect("this");
        var state = new AreaProjectionState(scope.Context);
        state.SetFace(hela, HelaNumbered);

        Assert.Equal(AbilityProjectionResolution.Full, AbilityHitPointAssignment.ProjectedOutcome(effect, state, scope.Context));
        var projection = new AbilityAreaProjection([], null, new HashSet<DeckType>(), scope.Context, 1);
        var traced = Assert.Single(AbilityHitPointAssignment.Trace(projection, effect, [state])!);

        // Set to the 8 per player the first side prints, of the 8 per player it has: no damage is left.
        Assert.Equal(0, traced.DamageOf(hela));
        Assert.Equal(8 * world.Players, traced.HealthOf(scope.Context, hela));
        Assert.Throws<RulesNotImplementedException>(() =>
            AbilityHitPointAssignment.ProjectedOutcome(effect, new AreaProjectionState(scope.Context), scope.Context));
    }

    [Fact]
    public void NothingMayFollowAFlipSoFlipThenSetRaisesBeforeItIsOffered()
    {
        // Our limit: no projection follows the board a flip leaves, so the row a card that prints
        // "flip this card, then set its hit point dial to its printed hit points" lowers to is
        // refused before it is offered, and never judged on the side that showed before the flip.
        var runner = ActionAbilitySupportFixtures.Runner(AuthoredCards.AuntMay, "Action",
            "{\"then\":{\"effect\":{\"flip\":{\"card\":\"this\"}},\"then\":" + Set("this", "this") + "}}");

        var error = Assert.Throws<RulesNotImplementedException>(() => ActionAbilitySupportFixtures6.Playing(board =>
            board.CreateCard(AuthoredCards.AuntMay, board.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0)),
            abilities: runner));
        Assert.Contains("flip", error.Message);
    }

    [Fact]
    [Rule("rr:non-numerical-variable")]
    public void AMeasureOfNoCardIsZeroWhichNoDialIsSetTo()
    {
        // "If the variable is not defined ... treat that variable as being equal to 0": nothing was chosen, so
        // the measured card is no card. A dial is never set to zero, so every board raises.
        var (world, _, scope) = WreckingProjectionFixture.Create();
        var identity = world.Seats[0].IdentityCard;
        identity.TakeDamage(4);
        var effect = Effect("you", measured: "chosen");
        var power = new AbilityPowerState(0, 0, identity.Damage, false, [], [], [], [], [], [], [], [], [], [], [], -1, 0, false);

        Assert.Throws<RulesNotImplementedException>(() => AbilityHitPointAssignment.Outcome(effect, scope));
        Assert.Throws<RulesNotImplementedException>(() =>
            AbilityHitPointAssignment.ProjectedOutcome(effect, new AreaProjectionState(scope.Context), scope.Context));
        Assert.Throws<RulesNotImplementedException>(() => AbilityHitPointAssignment.ProjectPower(effect, scope, power));
        Assert.Equal(4, identity.Damage);
    }

    [Theory]
    [Rule("rr:hit-points")]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public void APowersBoardReadsAnIdentitysLiveFaceAndRaisesOnceItsFormMayHaveChanged(bool turned, bool mayChange, bool raises)
    {
        // Our limit: a power's board takes an identity's maximum from its live face, so a printed
        // value is not read from the face a projected form change turned up, nor guessed where
        // the board only knows the form may have changed.
        var (world, _, scope) = WreckingProjectionFixture.Create();
        var identity = world.Seats[0].IdentityCard;
        identity.TakeDamage(4);
        var effect = Effect("you");
        var state = new AbilityPowerState(mayChange ? 1UL : 0UL, 0, identity.Damage, false, [], [], [], [], [], [], [], [], [], [], [], -1, 0, false)
        {
            IdentityFaces = turned
                ? ImmutableDictionary<int, string>.Empty.Add(0, "01001b")
                : ImmutableDictionary<int, string>.Empty,
        };

        if (raises)
        {
            Assert.Throws<RulesNotImplementedException>(() => AbilityHitPointAssignment.ProjectPower(effect, scope, state));
            return;
        }
        // Spider-Man prints 10 and has 10: set to the printed value, no damage is left.
        Assert.Equal(0, AbilityPowerStateProjection.PowerDamage(AbilityHitPointAssignment.ProjectPower(effect, scope, state), identity));
    }

    // The card's own ability resolving, so "this" is the card whose dial is set and whose value is read.
    private static AbilityAdmission.AbilityAdmissionScope ResolvedBy(World world, Card source)
    {
        var query = new AbilityQueryContext(world, source, new Occurrence(0, []), 0, source.Incarnation, null, null, null, []);
        var expression = new AbilityExpressionContext(query, ImmutableDictionary<string, long>.Empty, [], "", 0, false, null);
        return new(new AbilityAdmissionContext(AuthoredCards.Program, world.ResourceAbilities, expression, new(), null));
    }

    private static string Set(string card, string measured) =>
        "{\"setHitPoints\":{\"card\":\"" + card + "\",\"amount\":"
        + PrintedHitPoints.Replace("CARD", measured, StringComparison.Ordinal) + "}}";

    private static AbilityEffect Effect(string card, string? measured = null) =>
        AbilityLowering.Book(AbilityCatalog.Parse("""
            {"cards":[{"card":"test","abilities":[{
            "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
            "effect":EFFECT}]}]}
            """.Replace("EFFECT", Set(card, measured ?? card), StringComparison.Ordinal))).Abilities.Single().Effect;
}

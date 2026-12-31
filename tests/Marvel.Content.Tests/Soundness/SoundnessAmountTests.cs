using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>What the engine decides of the counters on a card, a sum, a per-player value and a comparison.</summary>
public sealed class SoundnessAmountTests(ITestOutputHelper output)
{
    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Cells = new(() =>
        [.. SoundnessAmountGrammar.Programs().SelectMany(SoundnessProbe.Run)]);

    [Fact]
    [Rule("rr:search")]
    public void AnAmountOverAHiddenAreaOrOneNoCardPrintsIsRefusedAtLoadAndEveryOtherIsDecided()
    {
        // rr:search: "the player is permitted to look at each of the cards in the searched area",
        // so only a search looks through a deck, and an amount may not say what one holds.
        // Every other amount is read from public cards, so the engine answers and never raises.
        foreach (var cell in Cells.Value.Where(cell => cell.Outcome == SoundnessOutcome.RaisedBeforeOffer))
            output.WriteLine($"{cell.Scene} {cell.Program.Name}");
        string[] refused = ["{deckAlly}", "{encounterMinion}", "perPlayer(-1)",
            "mul(count([every]),count([every]))", "min()", "floorDiv(3,0)", .. SoundnessMeasureGrammar.RefusedOutsidePlay];

        Assert.All(Cells.Value, cell => Assert.Equal(
            refused.Any(name => cell.Program.Name.Contains(name, StringComparison.Ordinal)),
            cell.Outcome == SoundnessOutcome.RefusedAtLoad));
        Assert.DoesNotContain(Cells.Value, cell => cell.Outcome == SoundnessOutcome.RaisedBeforeOffer);
    }

    [Fact]
    public void AnAmountAndAComparisonAreStatedFromTheirRecordsAlone()
    {
        // A phrase says what is measured and what must hold, never the board's answer.
        var mover = new AbilityNumber.Counters(new AbilityCardSelection.Bound(AbilityCardBinding.This), "momentum");
        var sum = new AbilityNumber.Sum([mover, new AbilityNumber.PerPlayer(2)]);
        var least = new AbilityCondition.AtLeast(sum, new AbilityNumber.Constant(3));

        Assert.Equal("the number of momentum counters on this card plus 2 per player", AbilityValuePhrase.Amount(sum));
        Assert.Equal("the number of momentum counters on this card plus 2 per player is at least 3", AbilityConditionPhrase.Of(least));
        Assert.Equal("it is not the case that the number of momentum counters on this card plus 2 per player is at least 3",
            AbilityConditionPhrase.Of(new AbilityCondition.Negated(least)));
    }

    [Fact]
    public void AComparisonAnEarlierStepDecidesIsJudgedOnTheBoardThatStepLeaves()
    {
        // The mover holds no counter when the Action is offered and one once the first step has
        // resolved, so each test changes its answer between the offer and its own resolution.
        string[] decided =
        [
            "seq(placeCounters(this);if(atLeast(countersOn(this),1),draw(you)))",
            "and(placeCounters(this);placeCounters(you,countersOn(this)))",
            "seq(placeCounters(this);placeCounters(you,countersOn(this)))",
            "seq(moveCard(this,ownerHand);if(not(exists([titled])),draw(you)))",
            // rr:then: a placement puts every counter it names, so it is "fully ... resolved"
            // and the text after "then" reads the counter it placed.
            "then(placeCounters(this);if(atLeast(countersOn(this),1),draw(you)))",
            "then(placeCounters(this);placeCounters(you,countersOn(this)))",
        ];
        var cells = Cells.Value.Where(cell => decided.Contains(cell.Program.Name)).ToList();

        Assert.Equal(decided.Length * SoundnessScenes.Names.Length, cells.Count);
        Assert.All(cells, cell => Assert.Equal(SoundnessOutcome.Ran, cell.Outcome));
        Assert.All(cells, cell => Assert.Empty(cell.Failures));
    }

    [Fact]
    [Rule("rr:non-numerical-variable")]
    public void TheCountersOnSeveralSelectedCardsAreTheirTotalAndOnNoCardZero()
    {
        // rr:non-numerical-variable: "If the variable is not defined ... treat that variable as
        // being equal to 0". The total over several cards is our choice, as count is their number.
        var (evaluator, mover, identity) = Dealt();
        mover.PlaceTokens("c_soundness", 2);
        identity.PlaceTokens("c_soundness", 3);

        Assert.Equal(2, evaluator.Amount(Counters(new AbilityCardSelection.Bound(AbilityCardBinding.This))));
        Assert.Equal(2, evaluator.Amount(Counters(Select(new AbilityCardFilter([]) { Title = "Black Cat" }))));
        Assert.Equal(5, evaluator.Amount(Counters(Select(new AbilityCardFilter([])))));
        Assert.Equal(0, evaluator.Amount(Counters(Select(new AbilityCardFilter([]) { Title = "Nobody" }))));
    }

    [Fact]
    [Rule("rr:per-player-icon")]
    public void APerPlayerValueIsMultipliedByThePlayersWhoStartedAndASumNeverWraps()
    {
        // rr:per-player-icon: "multiplies that value by the number of players who started the scenario".
        var (evaluator, _, _) = Dealt();
        long players = SoundnessScenes.Deal("dealt", AuthoredCards.Runner()).World.Players;

        Assert.Equal(3 * players, evaluator.Amount(new AbilityNumber.PerPlayer(3)));
        Assert.Equal(long.MaxValue, evaluator.Amount(new AbilityNumber.PerPlayer(long.MaxValue)));
        Assert.Equal(long.MaxValue, evaluator.Amount(Sum(long.MaxValue, 1)));
        Assert.Equal(long.MinValue, evaluator.Amount(Sum(long.MinValue, -1)));
        Assert.Equal(-2, evaluator.Amount(Sum(1, -3)));
        Assert.Equal(0, evaluator.Amount(new AbilityNumber.Sum([])));
    }

    [Theory]
    [InlineData(1L, new[] { long.MaxValue, 1L, long.MinValue + 1 })]
    [InlineData(long.MaxValue - 1, new[] { long.MaxValue, 1L, -2L })]
    [InlineData(long.MinValue + 1, new[] { long.MinValue, -1L, 2L })]
    [InlineData(long.MaxValue, new[] { long.MaxValue, long.MaxValue, -1L })]
    [InlineData(-2L, new[] { long.MinValue, long.MinValue, long.MaxValue, long.MaxValue })]
    public void ASumIsItsExactTotalAndOnlyThatTotalIsHeldAtABound(long total, long[] operands)
    {
        // Our choice: no rule says what a value beyond the engine's range is, so a total stays at
        // the bound. A partial sum is not a value any rule reads, so one beyond the range is not held.
        var (evaluator, _, _) = Dealt();

        Assert.Equal(total, evaluator.Amount(Sum(operands)));
        Assert.Equal(total, evaluator.Amount(Sum([.. operands.AsEnumerable().Reverse()])));
    }

    [Theory]
    [InlineData(long.MaxValue, new[] { long.MaxValue, 2L })]
    [InlineData(long.MinValue, new[] { long.MaxValue, -2L })]
    [InlineData(long.MinValue, new[] { long.MaxValue, 2L, -1L })]
    [InlineData(long.MaxValue, new[] { long.MinValue, -1L })]
    [InlineData(long.MaxValue, new[] { long.MaxValue, long.MaxValue, long.MaxValue })]
    [InlineData(0L, new[] { long.MaxValue, long.MaxValue, 0L })]
    [InlineData(long.MinValue, new[] { long.MinValue, 1L })]
    [InlineData(-long.MaxValue, new[] { long.MaxValue, -1L })]
    [InlineData(-6L, new[] { 2L, -3L })]
    [InlineData(1L, new long[0])]
    public void AProductIsItsExactValueAndOnlyThatValueIsHeldAtABound(long product, long[] operands)
    {
        // Our choice, as for a sum: a product beyond the engine's range stays at the bound instead
        // of wrapping, and a partial product is not held, so the order of the operands changes nothing.
        var (context, _, _) = Context();
        var evaluator = context.Evaluator();
        var villain = context.World.AreaOf(DeckType.VillainArea).Cards[0];
        var cast = new AbilityAdmission.AbilityAdmissionScope(context);

        Assert.Equal(product, evaluator.Amount(Product(operands)));
        Assert.Equal(product, evaluator.Amount(Product([.. operands.AsEnumerable().Reverse()])));
        if (operands.Length == 0) return;
        Assert.True(AbilityProjection.TryTraceCountAmount(Product(operands), villain, cast, Changes([]), 0, out long traced));
        Assert.Equal(product, traced);
    }

    [Theory]
    [InlineData(-2L, -3L, 2L)]
    [InlineData(-1L, -1L, 2L)]
    [InlineData(1L, 3L, 2L)]
    [InlineData(0L, 1L, 2L)]
    [InlineData(-3L, -3L, 1L)]
    public void ADivisionRoundsTowardTheLesserNumberBelowZeroAsAboveIt(long quotient, long value, long divisor)
    {
        // Our choice: cards print "rounded down"; rr:modifiers.5 rounds up, and only for modifiers.
        var (evaluator, _, _) = Dealt();
        var division = new AbilityNumber.FloorDivide([new AbilityNumber.Sum([new AbilityNumber.Constant(value)]), new AbilityNumber.Constant(divisor)]);

        Assert.Equal(quotient, evaluator.Amount(division));
    }

    [Fact]
    [Rule("rr:max-maximum.6")]
    public void AMinimumIsTheLeastOfItsAmounts()
    {
        // rr:max-maximum.6: "(to a maximum of [value])" imposes a maximum on the ability.
        var (evaluator, mover, _) = Dealt();
        mover.PlaceTokens("c_soundness", 7);
        AbilityNumber counters = Counters(new AbilityCardSelection.Bound(AbilityCardBinding.This));

        Assert.Equal(5, evaluator.Amount(new AbilityNumber.Minimum([new AbilityNumber.Constant(5), counters])));
        Assert.Equal(7, evaluator.Amount(new AbilityNumber.Minimum([new AbilityNumber.Constant(9), counters])));
        Assert.Equal(-1, evaluator.Amount(new AbilityNumber.Minimum([counters, new AbilityNumber.Constant(-1)])));
    }

    [Fact]
    [Rule("rr:choose-game-element.1")]
    public void ASelectorInAOneCardSlotIsItsOnlyCardAndIsNotDecidedWhenSeveralMatch()
    {
        // rr:choose-game-element.1: "The player resolving the ability that uses the word "choose" is
        // the player who makes the choice", which only chooseCard asks, so several matches raise
        // before the Action is offered. One is acted on.
        var cells = SoundnessGrammar.Selectors()
            .Where(program => program.Name is "placeCounters([titled])" or "placeCounters([every])")
            .SelectMany(SoundnessProbe.Run).ToList();

        Assert.Equal(2 * SoundnessScenes.Names.Length, cells.Count);
        Assert.All(cells, cell => Assert.Equal(
            cell.Program.Name == "placeCounters([titled])" ? SoundnessOutcome.Ran : SoundnessOutcome.RaisedBeforeOffer, cell.Outcome));
        Assert.All(cells, cell => Assert.Empty(cell.Failures));
    }

    [Fact]
    [Rule("rr:non-numerical-variable")]
    public void TheVillainTraceReadsTheCountersOnSeveralCardsWithoutAskingForOne()
    {
        // The trace of a villain's defeat answers an amount only where the defeat changes it, and
        // otherwise leaves it to the board. The counters on a selection are a total over every
        // card selected, so several cards are not a reason to raise; the counters on an identity
        // the trace removed read zero ("treat that variable as being equal to 0").
        var (context, _, identity) = Context();
        var cast = new AbilityAdmission.AbilityAdmissionScope(context);
        var villain = context.World.AreaOf(DeckType.VillainArea).Cards[0];
        var identities = Counters(Select(new AbilityCardFilter([CardKind.Hero, CardKind.AlterEgo])));

        // The identity and Black Cat: two cards, neither of which a villain's defeat removes.
        var characters = Counters(Select(new AbilityCardFilter([CardKind.Hero, CardKind.AlterEgo, CardKind.Ally])));

        Assert.Equal(2, context.Selectors().Every(characters.Card).Count);
        Assert.False(AbilityProjection.TryTraceCountAmount(characters, villain, cast, Changes([]), 0, out _));
        Assert.False(AbilityProjection.TryTraceCountAmount(characters, villain, cast, Changes([identity.ObjectId]), 0, out _));
        Assert.False(AbilityProjection.TryTraceCountAmount(identities, villain, cast, Changes([]), 0, out _));
        Assert.True(AbilityProjection.TryTraceCountAmount(identities, villain, cast, Changes([identity.ObjectId]), 0, out long removed));
        Assert.Equal(0, removed);
    }

    private static VillainTraceChanges Changes(HashSet<int> discarded) => new(discarded,
        new Dictionary<int, long>(), new Dictionary<int, long>(), new Dictionary<(int Card, string Field), long>(),
        new Dictionary<int, HashSet<string>>(), new HashSet<(int Card, string Status)>(), new Dictionary<int, int>());

    private static AbilityNumber.Sum Sum(params long[] operands) =>
        new([.. operands.Select(operand => (AbilityNumber)new AbilityNumber.Constant(operand))]);

    private static AbilityNumber.Product Product(params long[] operands) =>
        new([.. operands.Select(operand => (AbilityNumber)new AbilityNumber.Constant(operand))]);

    private static AbilityNumber.Counters Counters(AbilityCardSelection card) => new(card, "soundness");

    private static AbilityCardSelection.Filtered Select(AbilityCardFilter filter) => new(filter);

    private static (AbilityExpressionEvaluation Evaluator, Card Mover, Card Identity) Dealt()
    {
        var (context, mover, identity) = Context();
        return (context.Evaluator(), mover, identity);
    }

    private static (AbilityAdmissionContext Context, Card Mover, Card Identity) Context()
    {
        var runner = AuthoredCards.Runner();
        var scene = SoundnessScenes.Deal("dealt", runner);
        var mover = scene.Find(new SceneCard(SoundnessBook.Mover));
        var occurrence = new Occurrence(0, [Steps.TurnAction], Subject: mover.ObjectId, Player: 0);
        var query = new AbilityQueryContext(scene.World, mover, occurrence, 0, mover.Incarnation, null, null, null, []);
        var expressions = new AbilityExpressionContext(query, ImmutableDictionary<string, long>.Empty, [], string.Empty, -1, false, null);
        return (new AbilityAdmissionContext(AuthoredCards.Program, runner, expressions, new AbilityReachabilityContext(), Power: null),
            mover, scene.World.Seats[0].IdentityCard);
    }
}

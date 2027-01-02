using Marvel.Rules;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;
using static Marvel.Content.Tests.Play.WouldBeDiscardedBoard;

namespace Marvel.Content.Tests.Play;

/// <summary>
/// Synthetic contracts for a replacement that keeps a card in play in place of its
/// discard, spelt <c>cancelOccurrence: "trigger"</c> on a would-be-discarded
/// interrupt. See <see cref="WouldBeDiscardedBoard"/>.
/// </summary>
public sealed class WouldBeDiscardedKeptInPlayTests : CoreCardTestBase
{
    private const string Temporary = "33005";
    private const string Keep = """{"cancelOccurrence":"trigger"}""";
    private const string Draw = """{"draw":{"player":"you","count":1}}""";
    private const string OnlyAllies = """{"kind":["ally"]}""";
    private const string OnlyUpgrades = """{"kind":["support","attachment"]}""";

    private static readonly string DiscardThenDraw = Action(
        """{"then":{"effect":{"discard":{"titled":"Mockingbird"}},"then":""" + Draw + "}}");
    // "Discard Mockingbird. If a Spy was discarded this way, draw 1 card."
    private static readonly string DiscardAndDrawForASpy = Action(
        """{"seq":[{"discard":{"titled":"Mockingbird"}},{"if":{"test":{"atLeast":{"value":{"measure":{"of":"discarded","total":"traits","trait":"SPY"}},"count":1}},"then":"""
        + Draw + "}}]}");
    // "Discard each ally. If two Spies were discarded this way, draw 1 card."
    private static readonly string DiscardAllies = Action(
        """{"seq":[{"discard":{"cards":{"select":{"kind":"ally"}}}},{"if":{"test":{"atLeast":{"value":{"measure":{"of":"discarded","total":"traits","trait":"SPY"}},"count":2}},"then":"""
        + Draw + "}}]}");
    private static readonly string ReturnAllies = Action(
        """{"moveCard":{"cards":{"select":{"kind":"ally"}},"to":"ownerDiscardPile"}}""");
    private static readonly string DiscardSelfToDraw = Action(Draw, cost: """{"discard":"this"}""");
    private static readonly string DamageMinions = Action("""{"dealDamage":{"cards":{"select":{"kind":["minion"]}},"amount":9}}""");

    private static Prompt? Work(World world, Marvel.Cards.Run.AbilityRunner runner, List<GameEvent> events) =>
        Sequence.Work(world, world.Facts, runner, events);

    [Fact]
    [Rule("rr:replacement-effect.1")]
    [Rule("rr:then.2")]
    public void AReplacementThatMovesNothingKeepsTheCardInPlayAndItWasNotDiscarded()
    {
        // rr:replacement-effect.1: "the original effect is treated as if it did not
        // occur". rr:then.2: "If the pre-'then' text of an effect does not fully
        // resolve, the post-'then' text does not attempt to resolve."
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Keep), [ArcReactor] = DiscardThenDraw });
        InPlay(world, First, 0);
        var ally = Ally(world, 1);
        int copy = ally.Incarnation;
        int hand = world.Seats[1].Hand.Cards.Count;

        var events = new List<GameEvent>();
        Assert.Null(Start(world, runner, events));

        Assert.Equal(DeckType.AlliesArea, ally.Area.Type);
        Assert.Equal(copy, ally.Incarnation);
        Assert.DoesNotContain(events, item => item is CardsMoved moved && Moves(moved, ally));
        Assert.Equal(hand, world.Seats[1].Hand.Cards.Count);
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Rule("rr:replacement-effect.1")]
    public void ACardKeptInPlayIsNotAmongTheCardsTheAbilityDiscarded(bool kept)
    {
        // ruling:9abcb89111e37613: a card an interrupt sent elsewhere was still
        // discarded. rr:replacement-effect.1: one kept in play was not, so a later
        // instruction that reads what was discarded does not find it.
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt", kept ? Keep : Remove), [ArcReactor] = DiscardAndDrawForASpy,
        });
        InPlay(world, First, 0);
        var ally = Ally(world, 1);
        int hand = world.Seats[1].Hand.Cards.Count;

        Assert.Null(Start(world, runner, []));

        Assert.Equal(kept, DeckTypes.IsInPlay(ally.Area.Type));
        Assert.Equal(hand + (kept ? 0 : 1), world.Seats[1].Hand.Cards.Count);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:replacement-effect.1")]
    public void NothingElseAnswersADiscardThatWasReplacedInPlace()
    {
        // rr:replacement-effect.1: "When an effect is replaced, it is no longer
        // considered imminent and no further interrupts or responses to that effect
        // can be triggered." rr:forced.4 resolves the forced ability first.
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt", Keep), [Owned] = Watcher("Interrupt", ToHand), [ArcReactor] = DiscardThenDraw,
        });
        InPlay(world, First, 0);
        InPlay(world, Owned, 1);
        var ally = Ally(world, 1);

        Assert.Null(Start(world, runner, []));

        Assert.Equal(DeckType.AlliesArea, ally.Area.Type);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:replacement-effect")]
    public void AReplacementMayDiscardItsOwnCardInPlaceOfTheOneItKeeps()
    {
        // "Interrupt: When a card you control would be discarded, discard this card
        // instead of discarding that card." The card's own discard is another
        // card's discard, with its own window, which nothing here answers.
        var (world, runner) = Board(new()
        {
            [Owned] = Watcher("Interrupt", """{"seq":[{"cancelOccurrence":"trigger"},{"discard":"this"}]}""", OnlyAllies),
            [ArcReactor] = DiscardThenDraw,
        });
        var watcher = InPlay(world, Owned, 1);
        var ally = Ally(world, 1);

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Equal([ally.ObjectId], prompt.ContextCardIds);
        Assert.Null(Answer(world, runner, prompt, Decision.Take(Assert.Single(prompt.Affordances).Id), events));

        Assert.Equal(DeckType.AlliesArea, ally.Area.Type);
        Assert.Equal(DeckType.DiscardPile, watcher.Area.Type);
        Assert.Contains(events, item => item is CardsMoved { Verb: "Discard" } moved && Moves(moved, watcher));
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Rule("rr:replacement-effect.1")]
    [Rule("rr:discard.3")]
    public void OneCardOfAnInstructionMayBeKeptWhileTheOthersAreDiscarded(bool keep)
    {
        // Each card of the instruction has its own window. The one kept in play
        // was not discarded; the other was, and only it is counted afterwards.
        var (world, runner) = Board(new() { [Owned] = Watcher("Interrupt", Keep), [ArcReactor] = DiscardAllies });
        InPlay(world, Owned, 1);
        Card[] allies = [Ally(world, 1), Ally(world, 1)];
        int hand = world.Seats[1].Hand.Cards.Count;

        var events = new List<GameEvent>();
        var order = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Equal(Question.Order, order.Asking);
        var first = Assert.IsType<Prompt>(Answer(world, runner, order,
            new Decision(Assert.Single(order.Affordances).Id, [allies[0].ObjectId, allies[1].ObjectId]), events));
        Assert.Equal([allies[0].ObjectId], first.ContextCardIds);
        var second = Assert.IsType<Prompt>(Answer(world, runner, first,
            keep ? Decision.Take(Assert.Single(first.Affordances).Id) : Decision.Decline, events));
        Assert.Equal([allies[1].ObjectId], second.ContextCardIds);
        Assert.Null(Answer(world, runner, second, Decision.Decline, events));

        Assert.Equal(keep ? DeckType.AlliesArea : DeckType.DiscardPile, allies[0].Area.Type);
        Assert.Equal(DeckType.DiscardPile, allies[1].Area.Type);
        Assert.Equal(hand + (keep ? 0 : 1), world.Seats[1].Hand.Cards.Count);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:replacement-effect.1")]
    [Rule("rr:discard")]
    public void AMoveToTheOwnersDiscardPileMayBeReplacedInPlace()
    {
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Keep), [ArcReactor] = ReturnAllies });
        InPlay(world, First, 0);
        var ally = Ally(world, 1);

        var events = new List<GameEvent>();
        Assert.Null(Start(world, runner, events));

        Assert.Equal(DeckType.AlliesArea, ally.Area.Type);
        Assert.DoesNotContain(events, item => item is CardsMoved moved && Moves(moved, ally));
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:replacement-effect.1")]
    [Rule("rr:triggering-condition.1")]
    public void ACardKeptInPlayHasANewWindowWhenItWouldBeDiscardedAgain()
    {
        // rr:triggering-condition.1: each discard is its own condition. The first
        // was replaced; the second is answered in its own window.
        var (world, runner) = Board(new() { [Owned] = Watcher("Interrupt", Keep), [ArcReactor] = DiscardThenDraw });
        InPlay(world, Owned, 1);
        var ally = Ally(world, 1);

        var events = new List<GameEvent>();
        var first = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Null(Answer(world, runner, first, Decision.Take(Assert.Single(first.Affordances).Id), events));
        Assert.Equal(DeckType.AlliesArea, ally.Area.Type);

        var second = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Equal([ally.ObjectId], second.ContextCardIds);
        Assert.Null(Answer(world, runner, second, Decision.Decline, events));

        Assert.Equal(DeckType.DiscardPile, ally.Area.Type);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:temporary.1")]
    [Rule("rr:replacement-effect.1")]
    public void ATemporaryCardKeptInPlayStaysThroughTheEndingAndIsNotAskedAgain()
    {
        // rr:temporary.1: "Forced Interrupt: When the round ends, discard this card
        // from play." That discard was replaced, so the round ends with the card in
        // play; the ending does not attempt the discard a second time.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Keep) });
        InPlay(world, First, 0);
        var temporary = InPlay(world, Temporary, 1);
        world.Effects.Register(new ContinuousEffect(
            EffectSource.LastingEffect, "attack", Amount: 1, Lasts: Duration.UntilEndOf(TimingPoints.EndOfRound)));
        world.Agenda.Add(new PhaseStep(new PhaseTransitionOperation(PhaseTransitionKind.EndVillainPhase), 3, 6));

        var events = new List<GameEvent>();
        Assert.Null(Work(world, runner, events));

        Assert.Equal(DeckType.UpgradesArea, temporary.Area.Type);
        Assert.DoesNotContain(events, item => item is CardsMoved moved && Moves(moved, temporary));
        Assert.Empty(world.Effects.Active());
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:cost.1")]
    public void KeepingACardWhoseDiscardIsACostRaises()
    {
        // ruling:9abcb89111e37613 says a cost is paid when its card "ends up in a
        // different game area". Nothing says whether it is paid when the card stays.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Keep), [ArcReactor] = DiscardSelfToDraw });
        InPlay(world, First, 0);
        var reactor = InPlay(world, ArcReactor, 1);

        var raised = Assert.Throws<RulesNotImplementedException>(() => Use(world, runner, reactor, []));

        Assert.Contains("replaced in place", raised.Message, StringComparison.Ordinal);
        Assert.True(DeckTypes.IsInPlay(reactor.Area.Type));
    }

    [Fact]
    [Rule("rr:defeat.1")]
    public void KeepingADefeatedCardRaises()
    {
        // rr:defeat.1: a defeated card "is discarded". Nothing says what a defeated
        // minion with no hit points left is while it stays in play.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Keep), [ArcReactor] = DamageMinions });
        InPlay(world, First, 0);
        var minion = KangTemporalFixture.Engaged(world, Minion, 1);

        var raised = Assert.Throws<RulesNotImplementedException>(() => Start(world, runner, []));

        Assert.Contains("replaced in place", raised.Message, StringComparison.Ordinal);
        Assert.True(DeckTypes.IsInPlay(minion.Area.Type));
    }

    [Fact]
    [Rule("rr:leaves-play.2")]
    public void KeepingAnAttachmentWhoseHostIsLeavingRaises()
    {
        // rr:leaves-play.2: "Discard each card attached to or tucked under that
        // card." Nothing says where an attachment is once its host has gone and
        // its own discard was replaced in place.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Keep, OnlyUpgrades), [ArcReactor] = DiscardThenDraw });
        InPlay(world, First, 0);
        var ally = Ally(world, 1);
        var attached = world.CreateCard(Second, world.AreaOf(DeckType.UpgradesArea, ally.Area.PlayArea, ally.ObjectId, -1));

        var raised = Assert.Throws<RulesNotImplementedException>(() => Start(world, runner, []));

        Assert.Contains("replaced in place", raised.Message, StringComparison.Ordinal);
        Assert.True(DeckTypes.IsInPlay(ally.Area.Type));
        Assert.True(DeckTypes.IsInPlay(attached.Area.Type));
    }

    [Fact]
    [Rule("rr:ally-limit")]
    public void KeepingAnAllyTheLimitDiscardsRaises()
    {
        // The limit would ask again for ever while every chosen ally stays.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Keep) });
        InPlay(world, First, 0);
        Card[] allies = [.. Enumerable.Range(0, 4).Select(_ => Ally(world, 1))];
        world.Agenda.Add(new PhaseStep(new PlayerLimitOperation(PlayerLimitKind.ChooseAllyForLimit), 0, 0, Seat: 1, Plan: true));

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Work(world, runner, events));

        var raised = Assert.Throws<RulesNotImplementedException>(
            () => Answer(world, runner, prompt, Decision.Take(allies[0].ObjectId), events));
        Assert.Contains("replaced in place", raised.Message, StringComparison.Ordinal);
        Assert.All(allies, ally => Assert.Equal(DeckType.AlliesArea, ally.Area.Type));
    }
}

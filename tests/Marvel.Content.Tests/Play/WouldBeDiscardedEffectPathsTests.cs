using Marvel.Rules;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;
using static Marvel.Content.Tests.Play.WouldBeDiscardedBoard;

namespace Marvel.Content.Tests.Play;

/// <summary>
/// Synthetic contracts for the card-effect discards from play that wait for the
/// would-be-discarded window: a discard paid as a cost, a move to the owner's
/// discard pile, and a card that loses its last Uses counter. Web-Shooter (01008)
/// stands for a card with Uses. See <see cref="WouldBeDiscardedBoard"/>.
/// </summary>
public sealed class WouldBeDiscardedEffectPathsTests : CoreCardTestBase
{
    private const string WebShooter = "01008";
    private const string Draw = """{"draw":{"player":"you","count":1}}""";
    private static readonly string DiscardSelfToDraw = Action(Draw, cost: """{"discard":"this"}""");
    private static readonly string ReturnAllies = Action(
        """{"moveCard":{"cards":{"select":{"kind":"ally"}},"to":"ownerDiscardPile"}}""");
    private static readonly string SpendWebToDraw = Action(Draw,
        cost: """{"removeCounters":{"card":"this","counter":"web","count":1}}""");
    private static readonly string RemoveWebThenDraw = Action(
        """{"seq":[{"removeCounters":{"card":{"titled":"Web-Shooter"},"counter":"web","count":1}},""" + Draw + "]}");

    [Fact]
    [Rule("rr:discard")]
    public void ACostWhoseDiscardIsRedirectedIsPaidAndItsEffectResolves()
    {
        // ruling:9abcb89111e37613: "Discarding is the act of attempting to place a
        // card into a discard pile. Even if the Tech upgrade ends up in a different
        // game area, the cost ... was still paid".
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = DiscardSelfToDraw });
        InPlay(world, First, 0);
        var reactor = InPlay(world, ArcReactor, 1);
        int hand = world.Seats[1].Hand.Cards.Count;

        var events = new List<GameEvent>();
        Assert.Null(Use(world, runner, reactor, events));

        Assert.Equal(DeckType.RemovedArea, reactor.Area.Type);
        Assert.DoesNotContain(events, item => item is CardsMoved { Verb: "Discard" });
        Assert.Equal(hand + 1, world.Seats[1].Hand.Cards.Count);
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Rule("rr:interrupt.3.1")]
    public void ACostDiscardWaitsForAnOptionalInterruptBeforeTheEffect(bool take)
    {
        // rr:interrupt.3.1: a "would" interrupt resolves before the discard. The
        // effect after the arrow does not begin until the cost's window is done.
        var (world, runner) = Board(new() { [Owned] = Watcher("Interrupt", ToHand), [ArcReactor] = DiscardSelfToDraw });
        var watcher = InPlay(world, Owned, 1);
        var reactor = InPlay(world, ArcReactor, 1);
        int hand = world.Seats[1].Hand.Cards.Count;

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Use(world, runner, reactor, events));
        Assert.Equal(Question.Opportunity, prompt.Asking);
        Assert.Equal([reactor.ObjectId], prompt.ContextCardIds);
        Assert.Equal(hand, world.Seats[1].Hand.Cards.Count);
        Assert.True(DeckTypes.IsInPlay(reactor.Area.Type));
        Assert.Null(Answer(world, runner, prompt,
            take ? new Decision(Assert.Single(prompt.Affordances, item => item.AnchorId == watcher.ObjectId).Id, []) : Decision.Decline,
            events));

        Assert.Equal(take ? DeckType.HandsArea : DeckType.DiscardPile, reactor.Area.Type);
        Assert.Equal(hand + 1 + (take ? 1 : 0), world.Seats[1].Hand.Cards.Count);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:discard")]
    public void AMoveToTheOwnersDiscardPileFromPlayIsADiscardThatWaits()
    {
        // rr:discard: "the act of attempting to move a card from a non-discard-pile
        // play area to a discard pile", whatever word the instruction uses.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = ReturnAllies });
        InPlay(world, First, 0);
        Card[] allies = [Ally(world, 1), Ally(world, 1)];

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Equal(Question.Order, prompt.Asking);
        int[] chosen = [allies[1].ObjectId, allies[0].ObjectId];
        Assert.Null(Answer(world, runner, prompt, new Decision(Assert.Single(prompt.Affordances).Id, chosen), events));

        Assert.Equal(chosen, Departures(events, allies));
        Assert.All(allies, ally => Assert.Equal(DeckType.RemovedArea, ally.Area.Type));
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:discard")]
    public void AMoveToTheOwnersDiscardPileNothingReplacesKeepsItsVerb()
    {
        var (world, runner) = Board(new() { [Owned] = Watcher("Interrupt", ToHand), [ArcReactor] = ReturnAllies });
        InPlay(world, Owned, 1);
        var ally = Ally(world, 1);

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Null(Answer(world, runner, prompt, Decision.Decline, events));

        Assert.Equal(DeckType.DiscardPile, ally.Area.Type);
        Assert.Single(events, item => item is CardsMoved { Verb: "Return_To_Discard" } moved && Moves(moved, ally));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Rule("rr:uses-x-type")]
    public void ACardThatLosesItsLastUsesCounterWaitsForItsWindow(bool asCost)
    {
        // rr:uses-x-type: "When the last all-purpose counter is removed from a card
        // with uses, discard that card." That discard is from play, so an interrupt
        // answers it, and the ability that removed the counter goes on afterwards.
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt", Remove),
            [WebShooter] = asCost ? SpendWebToDraw : "[]",
            [ArcReactor] = RemoveWebThenDraw,
        });
        InPlay(world, First, 0);
        var shooter = InPlay(world, WebShooter, 1);
        shooter.PlaceTokens("c_web", 1);
        int hand = world.Seats[1].Hand.Cards.Count;

        var events = new List<GameEvent>();
        Assert.Null(asCost ? Use(world, runner, shooter, events) : Start(world, runner, events));

        Assert.Equal(DeckType.RemovedArea, shooter.Area.Type);
        Assert.DoesNotContain(events, item => item is CardsMoved { Verb: "Discard" });
        Assert.Equal(hand + 1, world.Seats[1].Hand.Cards.Count);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:uses-x-type")]
    public void ACardWithUsesLeftIsNotDiscardedAndNothingIsAsked()
    {
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = RemoveWebThenDraw });
        InPlay(world, First, 0);
        var shooter = InPlay(world, WebShooter, 1);
        shooter.PlaceTokens("c_web", 2);

        Assert.Null(Start(world, runner, []));

        Assert.True(DeckTypes.IsInPlay(shooter.Area.Type));
        Assert.Equal(1, shooter.Tokens["c_web"]);
    }
}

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
/// Synthetic contracts for one instruction that discards several cards from play
/// while an interrupt waits for a discard. See <see cref="WouldBeDiscardedBoard"/>.
/// </summary>
public sealed class WouldBeDiscardedTogetherTests : CoreCardTestBase
{
    private static readonly string DiscardAllies = Action(
        """{"seq":[{"discard":{"cards":{"select":{"kind":"ally"}}}},{"draw":{"player":"you","count":1}}]}""");
    private static readonly string DiscardMinions = Action("""{"discard":{"cards":{"select":{"kind":"minion"}}}}""");
    private static readonly string DiscardSupports = Action(
        """{"discard":{"cards":{"select":{"kind":"support","controller":"you"}}}}""");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Rule("rr:discard.3")]
    public void APlayerOrdersTheirOwnCardsAndEachIsAnsweredInThatOrder(bool reversed)
    {
        // rr:discard.3: "place those cards in the appropriate discard pile in any
        // order." Owner's choice: each player orders the cards they control. The
        // ability resumes with its next instruction once every card has been taken.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = DiscardAllies });
        InPlay(world, First, 0);
        Card[] allies = [Ally(world, 1), Ally(world, 1)];
        int hand = world.Seats[1].Hand.Cards.Count;

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Equal(Question.Order, prompt.Asking);
        Assert.Equal(1, prompt.Player);
        Assert.False(prompt.Cancellable);
        var order = Assert.Single(prompt.Affordances);
        Assert.Equal(allies.Select(card => card.ObjectId), order.Targets!.Legal);
        Assert.Equal((2, 2), (order.Targets.Min, order.Targets.Max));
        Assert.Equal(allies.Select(card => card.ObjectId), prompt.ContextCardIds);
        Assert.All(allies, ally => Assert.Equal(DeckType.AlliesArea, ally.Area.Type));
        int[] chosen = reversed ? [allies[1].ObjectId, allies[0].ObjectId] : [allies[0].ObjectId, allies[1].ObjectId];
        Assert.Null(Answer(world, runner, prompt, new Decision(order.Id, chosen), events));

        Assert.Equal(chosen, Departures(events, allies));
        Assert.All(allies, ally => Assert.Equal(DeckType.RemovedArea, ally.Area.Type));
        Assert.Equal(hand + 1, world.Seats[1].Hand.Cards.Count);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:discard.3")]
    public void AnOrderingThatIsNotEveryCardOnceIsRefused()
    {
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = DiscardAllies });
        InPlay(world, First, 0);
        Card[] allies = [Ally(world, 1), Ally(world, 1)];

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Start(world, runner, events));
        int id = Assert.Single(prompt.Affordances).Id;

        Assert.Throws<RulesNotImplementedException>(() =>
            Sequence.Answer(world, world.Facts, runner, prompt, new Decision(id, [allies[0].ObjectId]), events));
        Assert.Throws<RulesNotImplementedException>(() =>
            Sequence.Answer(world, world.Facts, runner, prompt, new Decision(id, [allies[0].ObjectId, allies[0].ObjectId]), events));
        Assert.Throws<RulesNotImplementedException>(() =>
            Sequence.Answer(world, world.Facts, runner, prompt, Decision.Decline, events));
        Assert.All(allies, ally => Assert.Equal(DeckType.AlliesArea, ally.Area.Type));
    }

    [Fact]
    [Rule("rr:in-player-order")]
    public void PlayersWithOneCardEachAreNotAskedAndGoInPlayerOrder()
    {
        // Engine choice: a player with one card has nothing to order, and the
        // players' cards follow one another in player order.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = DiscardAllies });
        InPlay(world, First, 0);
        Card[] allies = [Ally(world, 1), Ally(world, 0)];

        var events = new List<GameEvent>();
        Assert.Null(Start(world, runner, events));

        Assert.Equal(world.PlayerOrder.Select(seat => allies.Single(ally => ally.Owner == seat).ObjectId),
            Departures(events, allies));
        Assert.All(allies, ally => Assert.Equal(DeckType.RemovedArea, ally.Area.Type));
    }

    [Fact]
    [Rule("rr:discard.3")]
    public void TheFirstPlayerOrdersEncounterCards()
    {
        // Owner's choice: the first player orders the encounter cards, whoever
        // they are engaged with.
        var (world, runner) = Board(new() { [Owned] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = DiscardMinions });
        InPlay(world, Owned, 1);
        Card[] minions = [KangTemporalFixture.Engaged(world, Minion, 1), KangTemporalFixture.Engaged(world, Minion, 0)];

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Equal(world.FirstPlayer, prompt.Player);
        var order = Assert.Single(prompt.Affordances);
        Assert.Equal(minions.Select(card => card.ObjectId).Order(), order.Targets!.Legal.Order());
        int[] chosen = [minions[1].ObjectId, minions[0].ObjectId];
        Assert.Null(Answer(world, runner, prompt, new Decision(order.Id, chosen), events));

        Assert.Equal(chosen, Departures(events, minions));
        Assert.All(minions, minion => Assert.Equal(DeckType.RemovedArea, minion.Area.Type));
    }

    [Theory]
    [InlineData(true, DeckType.DiscardPile)]
    [InlineData(false, DeckType.HandsArea)]
    [Rule("rr:discard.3")]
    [Rule("rr:replacement-effect.1")]
    public void TheOrderDecidesWhetherAWatcherAmongTheCardsStillAnswers(bool watcherFirst, DeckType other)
    {
        // The case the order exists for: the interrupt sits on one of the cards
        // being discarded. Taken first, it saves itself and is gone when the other
        // card is discarded; taken last, it answers the other card's discard too.
        var (world, runner) = Board(new() { [Owned] = Watcher("ForcedInterrupt", ToHand), [ArcReactor] = DiscardSupports });
        var watcher = InPlay(world, Owned, 1);
        var support = InPlay(world, "01091", 1);

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Start(world, runner, events));
        var order = Assert.Single(prompt.Affordances);
        int[] chosen = watcherFirst ? [watcher.ObjectId, support.ObjectId] : [support.ObjectId, watcher.ObjectId];
        Assert.Null(Answer(world, runner, prompt, new Decision(order.Id, chosen), events));

        Assert.Equal(DeckType.HandsArea, watcher.Area.Type);
        Assert.Equal(other, support.Area.Type);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:interrupt.5")]
    public void ADeclinedInterruptLeavesTheCardsDiscardedInTheChosenOrder()
    {
        var (world, runner) = Board(new() { [Owned] = Watcher("Interrupt", ToHand), [ArcReactor] = DiscardAllies });
        InPlay(world, Owned, 1);
        Card[] allies = [Ally(world, 1), Ally(world, 1)];

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Start(world, runner, events));
        int[] chosen = [allies[1].ObjectId, allies[0].ObjectId];
        prompt = Assert.IsType<Prompt>(Answer(world, runner, prompt, new Decision(Assert.Single(prompt.Affordances).Id, chosen), events));
        Assert.Equal([chosen[0]], prompt.ContextCardIds);
        prompt = Assert.IsType<Prompt>(Answer(world, runner, prompt, Decision.Decline, events));
        Assert.Equal([chosen[1]], prompt.ContextCardIds);
        Assert.Null(Answer(world, runner, prompt, Decision.Decline, events));

        var pile = world.AreaOf(DeckType.DiscardPile, PlayArea.Of(1), cardOwner: 1);
        Assert.Equal(chosen, pile.Cards.Select(card => card.ObjectId).Where(chosen.Contains));
        Assert.Equal(2, events.Count(item => item is CardsMoved { Verb: "Discard" }));
    }

    [Fact]
    [Rule("rr:discard.3")]
    public void SeveralCardsNothingWaitsForAreDiscardedWithNoQuestion()
    {
        // Engine choice: nobody is asked unless an interrupt waits. A watcher that
        // is not in play waits for nothing, so the game is the one without it.
        string Play(Dictionary<string, string> rows)
        {
            var (world, runner) = Board(rows);
            world.CreateCard(First, world.AreaOf(DeckType.EncounterDeck));
            Card[] allies = [Ally(world, 1), Ally(world, 1)];
            var events = new List<GameEvent>();
            Assert.Null(Start(world, runner, events));
            Assert.All(allies, ally => Assert.Equal(DeckType.DiscardPile, ally.Area.Type));
            return string.Join("\n", events.Select(item => System.Text.Json.JsonSerializer.Serialize(item, item.GetType())))
                + world.Digest().Canonical();
        }

        Assert.Equal(
            Play(new() { [ArcReactor] = DiscardAllies }),
            Play(new() { [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = DiscardAllies }));
    }
}

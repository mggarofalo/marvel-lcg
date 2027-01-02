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
/// Synthetic contracts for the Temporary cards the round's ending discards while
/// an interrupt waits for a discard from play. See <see cref="WouldBeDiscardedBoard"/>.
/// </summary>
public sealed class WouldBeDiscardedTemporaryTests : CoreCardTestBase
{
    private const string Temporary = "33005";

    private static void EndTheRound(World world) =>
        world.Agenda.Add(new PhaseStep(new PhaseTransitionOperation(PhaseTransitionKind.EndVillainPhase), 3, 6));

    private static ContinuousEffect UntilTheRoundEnds() => new(
        EffectSource.LastingEffect, "attack", Amount: 1, Lasts: Duration.UntilEndOf(TimingPoints.EndOfRound));

    private static Prompt? Work(World world, Marvel.Cards.Run.AbilityRunner runner, List<GameEvent> events) =>
        Sequence.Work(world, world.Facts, runner, events);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Rule("rr:temporary.1")]
    [Rule("rr:villain-phase.step.6.a")]
    public void ATemporaryCardsDiscardWaitsOnlyWhenWatchedAndTheRoundThenEnds(bool watched)
    {
        // rr:temporary.1: "Forced Interrupt: When the round ends, discard this card
        // from play." rr:discard makes that the condition the interrupt answers, and
        // step 6a expires what lasted until the end of the round either way.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove) });
        if (watched) InPlay(world, First, 0);
        var temporary = InPlay(world, Temporary, 1);
        world.Effects.Register(UntilTheRoundEnds());
        EndTheRound(world);

        var events = new List<GameEvent>();
        Assert.Null(Work(world, runner, events));

        Assert.Equal(watched ? DeckType.RemovedArea : DeckType.DiscardPile, temporary.Area.Type);
        Assert.Equal(!watched, events.OfType<CardsMoved>().Any(moved => moved.Verb == "Discard" && Moves(moved, temporary)));
        Assert.All(events.OfType<CardsMoved>().Where(moved => moved.Verb == "Discard"), moved => Assert.Equal(3, moved.Round));
        Assert.Empty(world.Effects.Active());
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:temporary.1")]
    [Rule("rr:interrupt.3")]
    public void TheRoundsEffectsLastUntilEveryTemporaryCardHasBeenAnswered()
    {
        // rr:interrupt.3: the forced interrupt resolves before the round ends, so
        // nothing bound to the round expires while a Temporary card's discard is
        // still being answered. A Temporary card that entered play meanwhile is
        // discarded by the same ending (the engine looks again; our choice).
        var (world, runner) = Board(new() { [Owned] = Watcher("Interrupt", ToHand) });
        InPlay(world, Owned, 1);
        var temporary = InPlay(world, Temporary, 1);
        world.Effects.Register(UntilTheRoundEnds());
        EndTheRound(world);

        var events = new List<GameEvent>();
        var first = Assert.IsType<Prompt>(Work(world, runner, events));
        Assert.Equal(Question.Opportunity, first.Asking);
        Assert.Equal([temporary.ObjectId], first.ContextCardIds);
        Assert.Single(world.Effects.Active());
        var late = InPlay(world, Temporary, 1);

        var second = Assert.IsType<Prompt>(Answer(world, runner, first, Decision.Take(Assert.Single(first.Affordances).Id), events));
        Assert.Equal(DeckType.HandsArea, temporary.Area.Type);
        Assert.Equal([late.ObjectId], second.ContextCardIds);
        Assert.Single(world.Effects.Active());
        Assert.Null(Answer(world, runner, second, Decision.Decline, events));

        Assert.Equal(DeckType.DiscardPile, late.Area.Type);
        Assert.Empty(world.Effects.Active());
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Rule("rr:discard.3")]
    public void APlayerOrdersTheirTemporaryCards(bool reversed)
    {
        // rr:discard.3: "in any order". Owner's choice: each player orders the cards
        // they control; the Temporary cards of one ending are one instruction's cards.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove) });
        InPlay(world, First, 0);
        Card[] cards = [InPlay(world, Temporary, 1), InPlay(world, Temporary, 1)];
        world.Effects.Register(UntilTheRoundEnds());
        EndTheRound(world);

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Work(world, runner, events));
        Assert.Equal("OrderDiscards", prompt.Trigger);
        Assert.Equal(1, prompt.Player);
        var order = Assert.Single(prompt.Affordances);
        int[] chosen = reversed ? [cards[1].ObjectId, cards[0].ObjectId] : [cards[0].ObjectId, cards[1].ObjectId];
        Assert.Single(world.Effects.Active());
        Assert.Null(Answer(world, runner, prompt, new Decision(order.Id, chosen), events));

        Assert.Equal(chosen, Departures(events, cards));
        Assert.All(cards, card => Assert.Equal(DeckType.RemovedArea, card.Area.Type));
        Assert.Empty(world.Effects.Active());
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:temporary.1")]
    public void AWatchedTemporaryCardRaisesWhenKangsDelayedEffectIsDueAtTheSameEnding()
    {
        // Kang's phase-end effect stays on the entry that cannot wait.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove) });
        InPlay(world, First, 0);
        var temporary = InPlay(world, Temporary, 1);
        var source = world.CreateGameArea();
        world.Join(PlayArea.Of(0), source, "prepared split", []);
        world.Join(PlayArea.Of(1), world.CreateGameArea(), "prepared split", []);
        world.Detach(PlayArea.Villains, "prepared split", []);
        var kang = world.CreateCard("11002", world.AreaOf(DeckType.VillainArea, PlayArea.Of(0)));
        world.Agenda.KangTransitions.CaptureJoin(world, kang, 3, PhaseTransitionKind.EndVillainPhase);
        EndTheRound(world);
        string before = world.Digest().Canonical();

        var raised = Assert.Throws<RulesNotImplementedException>(() => Work(world, runner, []));

        Assert.Contains("Temporary", raised.Message, StringComparison.Ordinal);
        Assert.Equal(DeckType.UpgradesArea, temporary.Area.Type);
        Assert.Equal(before, world.Digest().Canonical());
    }
}

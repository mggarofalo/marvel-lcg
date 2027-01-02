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
/// Synthetic contracts for discards from play that a game rule makes while an
/// interrupt waits for a discard. See <see cref="WouldBeDiscardedBoard"/>.
/// </summary>
public sealed class WouldBeDiscardedRulesTests : CoreCardTestBase
{
    private const string Restricted = "03009";
    private const string Vulnerable = "50083";
    private const string Temporary = "33005";

    private static (World World, Marvel.Cards.Run.AbilityRunner Runner) Watched()
    {
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove) });
        InPlay(world, First, 0);
        return (world, runner);
    }

    private static Prompt? Work(World world, Marvel.Cards.Run.AbilityRunner runner, List<GameEvent> events) =>
        Sequence.Work(world, world.Facts, runner, events);

    [Fact]
    [Rule("rr:ally-limit")]
    public void TheAllyLimitsDiscardWaitsAndTheLimitIsAskedAgain()
    {
        // rr:discard: a rule's discard from play is the same condition as an
        // effect's. The chosen ally's discard is answered, and a player still over
        // the limit is then asked again, as when nothing waits.
        var (world, runner) = Watched();
        Card[] allies = [.. Enumerable.Range(0, 5).Select(_ => Ally(world, 1))];
        world.Agenda.Add(new PhaseStep(new PlayerLimitOperation(PlayerLimitKind.ChooseAllyForLimit), 0, 0, Seat: 1, Plan: true));

        var events = new List<GameEvent>();
        var first = Assert.IsType<Prompt>(Work(world, runner, events));
        Assert.Equal(Steps.ChooseAllyForLimit, first.Trigger);
        var second = Assert.IsType<Prompt>(Answer(world, runner, first, Decision.Take(allies[4].ObjectId), events));
        Assert.Equal(Steps.ChooseAllyForLimit, second.Trigger);
        Assert.Equal(DeckType.RemovedArea, allies[4].Area.Type);
        Assert.Equal(4, second.Affordances.Count);
        Assert.Null(Answer(world, runner, second, Decision.Take(allies[0].ObjectId), events));

        Assert.Equal(DeckType.RemovedArea, allies[0].Area.Type);
        Assert.All(allies[1..4], ally => Assert.Equal(DeckType.AlliesArea, ally.Area.Type));
        Assert.DoesNotContain(events, item => item is CardsMoved { Verb: "Discard" });
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:restricted")]
    public void TheRestrictedLimitsDiscardWaitsAndTheLimitIsAskedAgain()
    {
        var (world, runner) = Watched();
        Card[] held = [.. Enumerable.Range(0, 4).Select(_ => InPlay(world, Restricted, 1))];
        world.Agenda.Add(new PhaseStep(
            new PlayerLimitOperation(PlayerLimitKind.ChooseRestrictedCard, [.. held.Select(card => card.ObjectId)]),
            0, 0, Seat: 1, Plan: true));

        var events = new List<GameEvent>();
        var first = Assert.IsType<Prompt>(Work(world, runner, events));
        Assert.Equal(Steps.ChooseRestrictedCard, first.Trigger);
        var second = Assert.IsType<Prompt>(Answer(world, runner, first, Decision.Take(held[3].ObjectId), events));
        Assert.Equal(Steps.ChooseRestrictedCard, second.Trigger);
        Assert.Equal(DeckType.RemovedArea, held[3].Area.Type);
        Assert.Null(Answer(world, runner, second, Decision.Take(held[0].ObjectId), events));

        Assert.Equal(DeckType.RemovedArea, held[0].Area.Type);
        Assert.All(held[1..3], card => Assert.Equal(DeckType.UpgradesArea, card.Area.Type));
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Rule("rr:delayed-effect.1")]
    public void ADelayedDiscardWaitsOnlyWhenWatched(bool watched)
    {
        // rr:delayed-effect.1: the effect resolves at its timing point. Its discard
        // is from play, so an interrupt answers it first.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove) });
        if (watched) InPlay(world, First, 0);
        var ally = Ally(world, 1);
        world.Effects.Register(new ContinuousEffect(EffectSource.DelayedEffect, DelayedEffects.DiscardFromPlay,
            Card: ally.ObjectId, Affects: ally.ObjectId, Lasts: Duration.NextTime("WhenRoundEnds")));

        var events = new List<GameEvent>();
        DelayedEffects.Occur(world, "WhenRoundEnds", events);
        Assert.Equal(watched ? DeckType.AlliesArea : DeckType.DiscardPile, ally.Area.Type);
        Assert.Null(Work(world, runner, events));

        Assert.Equal(watched ? DeckType.RemovedArea : DeckType.DiscardPile, ally.Area.Type);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:vulnerable.1")]
    public void AVulnerableCharactersDiscardWaitsForItsWindow()
    {
        // rr:vulnerable.1 discards the character when it becomes stunned. The
        // status is given first; the discard is then answered.
        var (world, runner) = Watched();
        var minion = KangTemporalFixture.Engaged(world, Vulnerable, 1);

        var events = new List<GameEvent>();
        Assert.NotNull(Reveal.Afflict(world, world.Facts, minion, Statuses.Stunned, "test", events));
        Assert.Equal(DeckType.EngagedEnemiesArea, minion.Area.Type);
        Assert.Null(Work(world, runner, events));

        Assert.Equal(DeckType.RemovedArea, minion.Area.Type);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:temporary.1")]
    public void AWatchedTemporaryCardAtTheEndOfTheRoundRaises()
    {
        // This entry ends the round in one call, with no agenda to wait on, and
        // goes on from the board the discard leaves. The agenda's phase-ending
        // step waits (WouldBeDiscardedTemporaryTests).
        var (world, _) = Watched();
        var temporary = InPlay(world, Temporary, 1);
        string before = world.Digest().Canonical();

        Assert.Throws<RulesNotImplementedException>(() => PhaseEnd.EndVillainPhase(world, world.Facts, []));

        Assert.Equal(DeckType.UpgradesArea, temporary.Area.Type);
        Assert.Equal(before, world.Digest().Canonical());
    }

    [Fact]
    [Rule("rr:restricted")]
    public void TheRestrictedLimitIsNotAskedAgainOnceAnInterruptHasBroughtItWithinTheLimit()
    {
        // The interrupt to the chosen card's discard removes the other Restricted
        // cards too, so the question queued behind the discard finds the player
        // within the limit and asks nothing.
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt",
                """{"seq":[{"moveCard":{"card":"trigger.subject","to":"removedFromGame"}},{"moveCard":{"cards":{"select":{"kind":"upgrade"}},"to":"removedFromGame"}}]}"""),
        });
        InPlay(world, First, 0);
        Card[] held = [.. Enumerable.Range(0, 4).Select(_ => InPlay(world, Restricted, 1))];
        world.Agenda.Add(new PhaseStep(
            new PlayerLimitOperation(PlayerLimitKind.ChooseRestrictedCard, [.. held.Select(card => card.ObjectId)]),
            0, 0, Seat: 1, Plan: true));

        var events = new List<GameEvent>();
        var first = Assert.IsType<Prompt>(Work(world, runner, events));
        Assert.Null(Answer(world, runner, first, Decision.Take(held[3].ObjectId), events));

        Assert.Equal(DeckType.RemovedArea, held[3].Area.Type);
        Assert.All(held, card => Assert.Equal(DeckType.RemovedArea, card.Area.Type));
        Assert.False(world.Agenda.IsBusy);
    }
}

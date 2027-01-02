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
/// Synthetic contracts for a villain stage or a main scheme stage that leaves
/// play while an interrupt waits for the discard of a card attached to it. See
/// <see cref="WouldBeDiscardedBoard"/>; the board's villain is Rhino I (01094).
/// </summary>
public sealed class WouldBeDiscardedStageTests : CoreCardTestBase
{
    private const string RhinoTwo = "01095";
    private const string Klaw = "01113";
    private const string KlawTwo = "01114";
    private const string SideScheme = "01107";
    private const string OtherSideScheme = "01108";
    private const string CompletingScheme = "01116b";
    private const string NextScheme = "01117a,01117b";

    private static (World World, Marvel.Cards.Run.AbilityRunner Runner, Card Villain) Watched(bool watched = true)
    {
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove) });
        if (watched) InPlay(world, First, 0);
        return (world, runner, world.TheCardIn(DeckType.VillainArea)!);
    }

    private static Card On(World world, Card host) =>
        world.CreateCard(ArcReactor, world.AreaOf(DeckType.UpgradesArea, host.Area.PlayArea, host.ObjectId, 1));

    // The plan step damage step 8 leaves when a step-7 ability suspended the defeat.
    private static void FinalizeDefeat(World world, Card villain) => world.Agenda.Add(new PhaseStep(
        new DefeatCompletionOperation(DefeatCompletionKind.FinalizeCharacterDefeat, "test", villain.Incarnation),
        0, 8, Subject: villain.ObjectId, Plan: true));

    private static Prompt? Work(World world, Marvel.Cards.Run.AbilityRunner runner, List<GameEvent> events) =>
        Sequence.Work(world, world.Facts, runner, events);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Rule("rr:villain-defeat.4.2")]
    [Rule("rr:leaves-play.2")]
    public void AStageOfAnotherTitleIsRevealedAfterTheDefeatedStagesAttachmentIsAnswered(bool watched)
    {
        // rr:villain-defeat.4.2: attachments "do not carry over" to a stage of a
        // different title, so they are discarded (rr:leaves-play.2), and an
        // interrupt to that discard resolves before the stage leaves.
        var (world, runner, rhino) = Watched(watched);
        var next = world.CreateCard(Klaw, world.AreaOf(DeckType.VillainDeck));
        var attached = On(world, rhino);
        FinalizeDefeat(world, rhino);

        var events = new List<GameEvent>();
        Assert.Null(Work(world, runner, events));

        Assert.Equal(watched ? DeckType.RemovedArea : DeckType.DiscardPile, attached.Area.Type);
        Assert.Equal(!watched, events.OfType<CardsMoved>().Any(moved => moved.Verb == "Discard" && Moves(moved, attached)));
        Assert.Equal(DeckType.RemovedArea, rhino.Area.Type);
        Assert.Equal(DeckType.VillainArea, next.Area.Type);
        Assert.Equal([attached.ObjectId, rhino.ObjectId, next.ObjectId], Departures(events, attached, rhino, next));
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:leaves-play.2")]
    public void TheDefeatIsFinalizedBeforeTheAgendaGoesOnToItsNextStep()
    {
        // The defeat is applied again inside the occurrence it was waiting in, so
        // a step already queued behind it still follows the stage's leaving.
        var (world, runner, rhino) = Watched();
        world.CreateCard(Klaw, world.AreaOf(DeckType.VillainDeck));
        On(world, rhino);
        var ally = Ally(world, 1);
        ally.Exhaust();
        FinalizeDefeat(world, rhino);
        world.Agenda.Add(new PhaseStep(new PhaseTransitionOperation(PhaseTransitionKind.ReadyCards), 0, 3));

        var events = new List<GameEvent>();
        Sequence.Finish(world, world.Facts, runner, events);

        int left = events.FindIndex(item => item is CardsMoved moved && Moves(moved, rhino));
        int readied = events.FindIndex(item => item is FieldSet { Field: "is_exhaust" } set && set.Card == ally.ObjectId);
        Assert.True(left >= 0 && readied > left, $"the stage left at {left} and the ally readied at {readied}");
    }

    [Fact]
    [Rule("rr:leaves-play.2")]
    public void AWaitingDefeatMovesNothingAndReportsThatItWaits()
    {
        // The caller is told the defeat is suspended, as when a step-7 ability
        // suspends it, and the board is the one the discards will be answered on.
        var (world, runner, rhino) = Watched();
        var attached = On(world, rhino);
        string before = world.Digest().Canonical();

        var events = new List<GameEvent>();
        Assert.True(Defeat.FinalizeCharacter(world, world.Facts, rhino, "test", events));

        Assert.Empty(events);
        Assert.Equal(before, world.Digest().Canonical());
        Assert.Null(Work(world, runner, events));
        Assert.Equal(DeckType.RemovedArea, attached.Area.Type);
        Assert.Equal(DeckType.RemovedArea, rhino.Area.Type);
        Assert.Equal(Outcome.PlayersWin, world.Result);
    }

    [Fact]
    [Rule("rr:villain-defeat.3.2")]
    public void AStageOfTheSameTitleInheritsAWatchedAttachmentWithoutAWindow()
    {
        // rr:villain-defeat.3.2: attachments "carry over to the new stage", so no
        // discard is attempted and nothing waits.
        var (world, _, rhino) = Watched();
        var next = world.CreateCard(RhinoTwo, world.AreaOf(DeckType.VillainDeck));
        var attached = On(world, rhino);

        Assert.False(Defeat.FinalizeCharacter(world, world.Facts, rhino, "test", []));

        Assert.Equal(next.ObjectId, attached.Area.Host);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:discard.3")]
    public void APlayerOrdersTheAttachmentsOfADefeatedStage()
    {
        // Owner's choice (rr:discard.3 names nobody): each player orders the cards
        // they control. A leaving stage's attachments are one instruction's cards.
        var (world, runner, rhino) = Watched();
        Card[] attached = [On(world, rhino), On(world, rhino)];
        FinalizeDefeat(world, rhino);

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Work(world, runner, events));
        Assert.Equal("OrderDiscards", prompt.Trigger);
        Assert.Equal(1, prompt.Player);
        Assert.Equal(DeckType.VillainArea, rhino.Area.Type);
        int[] chosen = [attached[1].ObjectId, attached[0].ObjectId];
        Assert.Null(Answer(world, runner, prompt, new Decision(Assert.Single(prompt.Affordances).Id, chosen), events));

        Assert.Equal([.. chosen, rhino.ObjectId], Departures(events, [.. attached, rhino]));
        Assert.Equal(Outcome.PlayersWin, world.Result);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Rule("rr:leaves-play.2")]
    public void ASeparateVillainsDefeatWaitsForItsAttachmentsAndItsSideSchemes(bool staged)
    {
        // pack:mc03:new-rules: a defeated villain with no further stage is removed
        // with its side scheme; a further stage of another title inherits nothing
        // (rr:villain-defeat.4.2). Each attachment so discarded is answered first.
        var (world, runner, rhino) = Watched();
        var scheme = world.CreateCard(SideScheme, world.AreaOf(DeckType.SideSchemesArea));
        Card? next = staged ? world.CreateCard(KlawTwo, world.AreaOf(DeckType.VillainDeck)) : null;
        var group = new EncounterDeckGroup(rhino, scheme, world.CreateArea(DeckType.EncounterDeck),
            world.CreateArea(DeckType.EncounterDiscardPile), [], next is null ? [rhino] : [rhino, next]);
        var other = new EncounterDeckGroup(world.CreateCard(Klaw, world.AreaOf(DeckType.VillainArea)),
            world.CreateCard(OtherSideScheme, world.AreaOf(DeckType.SideSchemesArea)),
            world.CreateArea(DeckType.EncounterDeck), world.CreateArea(DeckType.EncounterDiscardPile), []);
        world.BindEncounterTopology(new EncounterTopology(world, [group, other], other.Villain));
        Card onVillain = On(world, rhino), onScheme = On(world, scheme);
        FinalizeDefeat(world, rhino);

        var events = new List<GameEvent>();
        Assert.Null(Work(world, runner, events));

        Assert.Equal(DeckType.RemovedArea, onVillain.Area.Type);
        Assert.Equal(DeckType.RemovedArea, rhino.Area.Type);
        Assert.DoesNotContain(events, item => item is CardsMoved { Verb: "Discard" });
        if (next is null)
        {
            Assert.Equal([onVillain.ObjectId, onScheme.ObjectId, rhino.ObjectId, scheme.ObjectId],
                Departures(events, onVillain, onScheme, rhino, scheme));
        }
        else
        {
            Assert.Equal(scheme.ObjectId, onScheme.Area.Host);
            Assert.Equal(DeckType.VillainArea, next.Area.Type);
        }
        Assert.Equal(Outcome.Unfinished, world.Result);
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Rule("rr:main-scheme-main-scheme-deck.3")]
    [Rule("rr:leaves-play.2")]
    public void ACompletedMainSchemeAdvancesAfterItsAttachmentIsAnswered(bool watched)
    {
        // The completed stage leaves play as the deck advances, and its
        // attachment's discard (rr:leaves-play.2) is answered before it does.
        var (world, runner, _) = Watched(watched);
        World.MoveToTop(world.TheCardIn(DeckType.MainSchemesArea)!, world.AreaOf(DeckType.RemovedArea));
        var scheme = world.CreateCard(CompletingScheme, world.AreaOf(DeckType.MainSchemesArea));
        var next = world.CreateCard(NextScheme, world.AreaOf(DeckType.MainSchemesDeck));
        var attached = On(world, scheme);

        var events = new List<GameEvent>();
        Threat.Place(world, world.Facts, runner, scheme, 100, "test", events);
        Sequence.Finish(world, world.Facts, runner, events);

        Assert.Equal(watched ? DeckType.RemovedArea : DeckType.DiscardPile, attached.Area.Type);
        Assert.Equal(DeckType.RemovedArea, scheme.Area.Type);
        Assert.Equal(DeckType.MainSchemesArea, next.Area.Type);
        Assert.Single(events.OfType<FieldSet>(), change => change.Field == "is_completed");
        if (watched) return;
        // An advance that does not wait schedules no step, so the next dynamically
        // numbered occurrence still takes the first id (the engine counts down from -1).
        world.Agenda.NowEventPlayed(0, attached.ObjectId, 1);
        Assert.Equal(-1, world.Agenda.Begin(world, world.Facts).Id);
        Assert.Equal([attached.ObjectId, scheme.ObjectId], Departures(events, attached, scheme));
    }

    [Fact]
    [Rule("rr:leaves-play.2")]
    public void ACardEffectThatAdvancesTheMainSchemeRaisesWhenItsAttachmentIsWatched()
    {
        // A card effect's advance resolves inside its ability, which does not yet
        // suspend for the attachments' discards. It raises before anything moves.
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = Action("""{"advanceMainScheme":"next"}"""),
        });
        InPlay(world, First, 0);
        World.MoveToTop(world.TheCardIn(DeckType.MainSchemesArea)!, world.AreaOf(DeckType.RemovedArea));
        var scheme = world.CreateCard(CompletingScheme, world.AreaOf(DeckType.MainSchemesArea));
        world.CreateCard(NextScheme, world.AreaOf(DeckType.MainSchemesDeck));
        var attached = On(world, scheme);

        var raised = Assert.Throws<RulesNotImplementedException>(() => Start(world, runner, []));

        Assert.Contains("would leave play", raised.Message, StringComparison.Ordinal);

        Assert.Equal(scheme.ObjectId, attached.Area.Host);
        Assert.Equal(DeckType.MainSchemesArea, scheme.Area.Type);
    }
}

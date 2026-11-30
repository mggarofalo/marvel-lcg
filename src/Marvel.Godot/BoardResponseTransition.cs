using Marvel.Protocol;
using Godot;
using Marvel.Rules.Play;
using Marvel.View;

namespace Marvel.Godot;

/// <summary>Reserves prior table slots while receipt-driven consequences settle before the next decision.</summary>
internal sealed class BoardResponseTransition(Main main) : IDisposable
{
    private readonly PendingResponsePresentation<EngineResponse> pending = new();
    private bool subscribed;
    private readonly Dictionary<Control, bool> spentPromptCopy = [];
    internal bool Pending => pending.Pending;

    internal bool TryBegin(EngineResponse response, EngineResponse? previous,
        BoardResponsePresentation.Options options, Action apply)
    {
        if (!Eligible(response, previous, options)) return false;
        EventBatchPresentation batch = EventCuePlanner.Plan(response.Events, response.World!, previous!.World!.Outcome);
        EventPresentation[] cues = BoardResponsePresentation.Cues(batch, options.Receipt);
        if (cues.Length == 0) return false;
        if (!subscribed)
        {
            main.eventController.PlaybackSettled += Settled;
            subscribed = true;
        }
        main.decisions.ClearDecision(preserveLocalContinuity: true);
        main.decisions.BindMulliganTargets(main.boardRender);
        pending.Begin(response, () =>
        {
            Leave();
            apply();
        });
        Publish();
        main.boardController.HideCardInspector();
        main.eventController.RecordTimeline(response, EventActivityBeats.From(AcceptedActivityOccurrence.From(cues, options.Receipt)), false);
        main.eventController.FitTimeline();
        IReadOnlyList<EventPresentation> playback = EventPlaybackPlan.From(
            AcceptedActivityOccurrence.From(cues, options.Receipt), options.Receipt, previous.World);
        main.eventController.PresentAttack(AttackActivityPresentation.DuringTransition(
            previous.World.ActiveAttack, response.World!.ActiveAttack, playback));
        main.PresentEvents(playback);
        main.ApplyProgress(main.lifecycle.Progress!);
        PresentNextDecision(main.boardRender);
        return true;
    }

    internal void PresentNextDecision(BoardRenderResult? board)
    {
        HideSpentPromptCopy();
        if (pending.Staged is not { Prompt: { } prompt, World: { } world } response) return;
        int generation = pending.Generation;
        string heading = PromptPresentation.From(prompt, world).Heading;
        board?.PresentAcceptedDecision(heading, _ => OpenNextDecision(response, generation));
    }

    private void HideSpentPromptCopy()
    {
        if (!pending.Pending || main.boardAreas.FindChild("CausalSituation", true, false) is not Control situation) return;
        foreach (Control copy in situation.GetChildren().OfType<Control>())
        {
            if (copy.Name == "SpatialOperationalNotice") continue;
            spentPromptCopy.TryAdd(copy, copy.Visible);
            copy.Hide();
        }
    }

    private void RestorePromptCopy()
    {
        foreach (var (copy, visible) in spentPromptCopy)
            if (InteractionControl.IsUsable(copy)) copy.Visible = visible;
        spentPromptCopy.Clear();
    }

    private void OpenNextDecision(EngineResponse response, int generation)
    {
        if (!CanOpenNextDecision(response, generation)) return;
        // This control belongs to the accepted prompt. Old card gestures are never forwarded.
        main.eventController.CompleteEventPresentation();
        if (!pending.Complete(generation) || main.decisions.composer?.Prompt != response.Prompt) return;
        if (main.decisions.AbilityWindowOpen || main.decisions.AcknowledgementPending) return;
        Control source = main.boardAreas.FindChild("CompleteChoiceSheet", true, false) as Control ?? main.decisions;
        main.decisions.ShowCompleteChoices(source);
    }

    private bool CanOpenNextDecision(EngineResponse response, int generation) =>
        generation == pending.Generation && ReferenceEquals(pending.Staged, response)
        && main.CurrentGame is { } current && current.Revision == response.Revision && current.GameId == response.GameId;

    private bool Eligible(EngineResponse response, EngineResponse? previous, BoardResponsePresentation.Options options) =>
        main.eventMotion.ButtonPressed && options.Operation == EngineProtocol.Resolve
        && !options.ResetEvents && !options.PreserveEvents && response.Error is null
        && previous?.World is not null && previous.GameId == response.GameId
        && response.Revision > previous.Revision;

    private void Settled()
    {
        int generation = pending.Generation;
        Callable.From(() =>
        {
            // Clearing playback during teardown also settles; a freed table commits nothing.
            if (GodotObject.IsInstanceValid(main) && main.IsInsideTree()) pending.Complete(generation);
        }).CallDeferred();
    }

    /// <summary>Commits the staged response now, ending its playback, so the table shows the current authority.</summary>
    internal void Settle()
    {
        int generation = pending.Generation;
        main.SkipEventPresentation();
        pending.Complete(generation);
    }

    internal void Cancel()
    {
        pending.Cancel();
        Leave();
    }

    /// <summary>Removes everything the staged state put on the prior table, then mirrors the state.</summary>
    private void Leave()
    {
        RestorePromptCopy();
        main.boardRender?.ClearAcceptedDecision();
        Publish();
    }

    // Native acceptance scripts observe the staged state through these metadata keys.
    private void Publish()
    {
        main.SetMeta("response_staged", pending.Pending);
        if (pending.Staged is { } staged) main.SetMeta("staged_revision", staged.Revision);
    }

    public void Dispose()
    {
        Cancel();
        if (subscribed) main.eventController.PlaybackSettled -= Settled;
    }
}

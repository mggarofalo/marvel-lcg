using Godot;
using Marvel.Decisions;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.View;

namespace Marvel.Godot;

/// <summary>Renders one current prompt and composes its typed decision.</summary>
public sealed partial class DecisionPanel : VBoxContainer
{
    private InterfaceScale interfaceScale = ClientTheme.ConfiguredScale();
    private InterfaceScale requestedScale = ClientTheme.ConfiguredScale();
    internal ControlMetrics ControlMetrics => VisualSystem.Controls(interfaceScale);
    internal InterfaceScale ReadingScale => requestedScale;
    internal DecisionComposer? composer;
    private CardPaymentWorkspace? paymentModal;
    internal readonly AbilityWindowController AbilityWindows;
    internal readonly LocalDecisionController LocalDecision;
    internal bool AbilityWindowOpen => AbilityWindows.IsOpen;
    internal bool AcknowledgementPending => AbilityWindows.Paused;
    private readonly CompleteDecisionSheetController choices;
    internal readonly DecisionCardChoices CardChoices;
    internal readonly BoardChoiceContinuity BoardChoices;
    internal long CurrentRevision => lifecycle.Revision;
    internal BoardRenderResult? CurrentBoard => mulliganBoard;
    internal bool CompleteChoicesOpen => choices.IsOpen || LocalDecision.IsOpen;
    internal void ShowCompleteChoices(Control source)
    { if (LocalDecision.Active) LocalDecision.Resume(source); else choices.Open(source); }
    internal void CompleteChoicesClosed() => choices.Closed();
    internal void PresentOperationalNotice(Marvel.Client.GameProgressPresentation progress) =>
        PresentProgress(progress);
    internal void SetCompleteChoicesVisibility(bool open) => mulliganBoard?.SetCompleteChoicesOpen(open);
    internal bool PaymentModalOpen => paymentModal is not null;
    internal CardPaymentWorkspace? PaymentModal => paymentModal;
    internal void OpenPayment(PromptPresentation prompt)
    {
        choices.Close();
        paymentModal = new CardPaymentWorkspace(this, prompt);
    }
    internal void PreviewPaymentCard(int? id)
    { if (LocalDecision.IsOpen) LocalDecision.Preview(id); else paymentModal?.Preview(id); }
    internal Node LayoutHost => paymentModal?.Content ?? LocalDecision.Content ?? AbilityWindows.Content ?? (Node)this;
    internal Control FocusHost => paymentModal?.Content ?? LocalDecision.Content ?? AbilityWindows.Content ?? (Control)this;
    internal void RouteDecisionSurfaceInput(InputEvent input)
    {
        LocalDecision.Input(input);
        paymentModal?.Input(input);
        choices.Input(input);
        AbilityWindows.Input(input);
    }
    internal void ClearDecision(bool preserveLocalContinuity = false)
    {
        choices.Close();
        if (!preserveLocalContinuity) LocalDecision.Continuity.Clear();
        LocalDecision.Dispose();
        composer = null;
        world = null;
        Rebuild();
    }
    private VBoxContainer? content;
    private Container? commit;
    /// <summary>Whether the rendered prompt is locked against another answer, from its sole submission owner.</summary>
    internal bool Submitting => lifecycle.Submitting;
    internal bool mulliganChoiceSheetOpen;
    private bool compactMulliganChrome;
    private BoardRenderResult? mulliganBoard;
    private readonly CardPreviewOwnership cardPreview = new();
    internal CardPreviewOwnership CardPreview => cardPreview;
    private readonly DecisionPanelLifecycle lifecycle;
    internal WorldDescriptor? world;
    public DecisionPanel()
    {
        lifecycle = new DecisionPanelLifecycle(this);
        LocalDecision = new LocalDecisionController(this);
        AbilityWindows = new AbilityWindowController(this);
        TreeExiting += AbilityWindows.Dispose;
        TreeExiting += LocalDecision.ExitTree;
        choices = new CompleteDecisionSheetController(this);
        CardChoices = new DecisionCardChoices(this);
        BoardChoices = new BoardChoiceContinuity(this);
        cardPreview.Changed += id =>
        { if (LocalDecision.IsOpen) LocalDecision.Preview(id); else CardHovered?.Invoke(id); };
    }
    /// <summary>Raised with one answer built from the current prompt.</summary>
    public event Action<Decision>? Submitted;
    /// <summary>Raised when an affordance or target points at a board object.</summary>
    public event Action<IReadOnlyList<int>>? AnchorFocused;
    /// <summary>Raised with the visible card whose action or target is under the pointer.</summary>
    public event Action<int?>? CardHovered;
    /// <summary>Raised whenever the visible draft's count-only progress changes.</summary>
    public event Action<DecisionProgressPresentation?>? ProgressChanged;
    /// <summary>Raised when a player opens one action's target and payment editor.</summary>
    public event Action? DraftStarted;
    /// <summary>Raised when prompt-authorized card cues need to reflect the current draft.</summary>
    internal event Action<DecisionComposer?, PromptPresentation?>? DraftChanged;
    /// <summary>Applies the current presentation-only desktop scale.</summary>
    public void SetInterfaceScale(InterfaceScale scale)
    {
        requestedScale = scale;
        ClientThemeInstallation.Apply(this, scale);
        // The table's physical cards keep their own bounded geometry. The
        // expanded editor uses the player's requested reading scale.
        InterfaceScale effectiveScale = EffectiveScale(
            scale, compactMulliganChrome, MulliganPrompt.IsOpening(composer?.Prompt));
        if (interfaceScale == effectiveScale)
        {
            if (composer is not null)
            {
                Rebuild();
            }
            return;
        }

        interfaceScale = effectiveScale;
        if (composer is not null)
        {
            Rebuild();
        }
    }
    /// <summary>Discards the old draft and renders the response's current prompt.</summary>
    public void Render(Prompt? prompt, WorldDescriptor currentWorld, long revision)
    {
        interfaceScale = EffectiveScale(
            requestedScale, compactMulliganChrome, MulliganPrompt.IsOpening(prompt));
        choices.Close();
        LocalDecision.Refresh(prompt, revision);
        lifecycle.Render(prompt, currentWorld, revision);
        choices.OpenCardChoiceAfterRender();
    }

    internal static InterfaceScale EffectiveScale(
        InterfaceScale requested, bool compactTableChrome, bool opening) =>
        requested;

    internal void SetCompactMulliganChrome(bool value)
    {
        if (compactMulliganChrome == value)
        {
            return;
        }

        compactMulliganChrome = value;
        SetInterfaceScale(requestedScale);
    }
    /// <summary>Reopens a prompt only after the client proved its request was not sent.</summary>
    public void AllowRetry(long revision) => lifecycle.AllowRetry(revision);

    /// <summary>Reopens the prompt after an authoritative table synchronization.</summary>
    internal void AuthoritativeSynchronization(long revision) =>
        lifecycle.AuthoritativeSynchronization(revision);
    /// <summary>Holds every answer while an operation is outstanding or an accepted response is staged.</summary>
    public void SetSubmitting(bool value) => lifecycle.Hold(value);
    internal void NotifyAnchorFocused(IReadOnlyList<int> ids) =>
        AnchorFocused?.Invoke(ids);

    internal int GetRenderGeneration() => lifecycle.RenderGeneration;

    internal void NotifySubmitted(Decision decision, int generation) =>
        lifecycle.NotifySubmitted(decision, generation);

    internal void SelectAffordance(int id, int generation) => lifecycle.SelectAffordance(id, generation);

    internal void BindMulliganTargets(BoardRenderResult? board)
    {
        mulliganBoard = board;
        MulliganBinding.Bind(this, board);
        BoardInteractionBinder.Bind(this, board);
        bool modal = BoardInteractionsSuppressed;
        board?.PresentInteraction(modal ? null : composer,
            modal || composer is null || world is null ? null : PromptPresentation.From(composer.Prompt, world));
    }

    internal TableDraftBinding BindTableDraft(DecisionComposer draft, int generation) =>
        lifecycle.Bind(draft, generation);

    internal void RefreshMulliganTargets(DecisionComposer draft, int target)
    {
        mulliganBoard?.SetMulliganTargets(draft.Targets);
        NotifyAnchorFocused([target]);
        Rebuild();
    }

    internal bool IsCurrentDraft(DecisionComposer expected, int generation) =>
        ReferenceEquals(composer, expected)
        && lifecycle.CanMutate(generation, lifecycle.Revision);

    internal void RaiseSubmitted(Decision decision) => Submitted?.Invoke(decision);

    internal void RaiseDraftStarted() => DraftStarted?.Invoke();

    internal void Rebuild(bool focusFirst = false)
    {
        Action<BoardRenderResult>? restoreChoice = BoardChoices.Capture();
        BoardActionChoiceSurface.Close();
        CardContextMenu.Close();
        int generation = lifecycle.NextRenderGeneration();
        string? focusName = DecisionFocus.CurrentKey(this);
        int? paymentScroll = paymentModal?.ScrollPosition(composer);
        ClearPanel();
        if (!RenderPrompt())
        {
            DraftChanged?.Invoke(null, null);
            ProgressChanged?.Invoke(null);
            DecisionPanelSurface.RenderNoDecision(this);
            return;
        }
        if (mulliganBoard is { } board) restoreChoice?.Invoke(board);
        RestoreDecisionFocus(focusName, focusFirst, generation, paymentScroll);
    }

    private void RestoreDecisionFocus(string? name, bool first, int generation, int? scroll) =>
        Callable.From(() => lifecycle.RestoreFocus(name, first || PaymentModalOpen, generation, scroll)).CallDeferred();

    private bool BoardInteractionsSuppressed => AcknowledgementPending || Submitting;

    private bool RenderPrompt()
    {
        if (composer is null || world is null)
        {
            return false;
        }
        PresentAutomaticTarget(composer);
        PromptPresentation prompt = PromptPresentation.From(composer.Prompt, world);
        MulliganBinding.Bind(this, mulliganBoard);
        LocalDecision.Open(prompt);
        BoardInteractionBinder.Bind(this, mulliganBoard);
        bool completeWindow = AbilityWindows.Open(prompt);
        mulliganBoard?.SetCompleteChoicesOpen(CompleteChoicesOpen || AbilityWindowOpen);
        PublishDraft(prompt);
        if (completeWindow)
        {
            ProgressChanged?.Invoke(composer.Progress());
            return true;
        }
        DecisionPanelPromptRenderer.RenderEditor(this, composer, prompt);
        ProgressChanged?.Invoke(composer.Progress());
        return true;
    }

    private void PublishDraft(PromptPresentation prompt)
    {
        bool modal = BoardInteractionsSuppressed;
        DraftChanged?.Invoke(modal ? null : composer, modal ? null : prompt);
    }

    private void PresentAutomaticTarget(DecisionComposer draft)
    {
        SetMeta("automatic_target_selection", draft.UsesAutomaticTargetSelection);
        SetMeta("automatic_target_id", draft.UsesAutomaticTargetSelection && draft.Targets.Count == 1
            ? draft.Targets[0] : -1);
    }

    private void ClearPanel()
    {
        LocalDecision.ClearFrame();
        cardPreview.Clear();
        AbilityWindows.ClearFrame();
        paymentModal?.Dispose();
        paymentModal = null;

        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }
        ThemeTypeVariation = GodotThemeVariations.TightStack;
    }

    internal void InstallLayout(VBoxContainer body, Container commitBar)
    {
        content = body;
        commit = commitBar;
    }

    internal void AddContent(Control control) =>
        (content ?? throw new InvalidOperationException("decision content is unavailable"))
            .AddChild(control);

    internal void AddCommit(Control control) =>
        DecisionPanelPromptRenderer.AddCommit(this, commit, control);

    internal void BindAnchors(Control control, params int[] ids)
    {
        DecisionAnchorBinding.Bind(this, control, ids);
    }

    private void PresentProgress(Marvel.Client.GameProgressPresentation progress)
    { choices.PresentProgress(progress); LocalDecision.PresentProgress(progress); }

    internal static string NodeKey(string value) => new(
        value.Select(character => char.IsLetterOrDigit(character) ? character : '_').ToArray());

    internal static Label Text(string text, string variation, bool wrap = false) =>
        DecisionControlStyle.Text(text, variation, wrap);

    internal void StyleButton(
        Button button,
        InteractiveVisualState state,
        bool compact = false)
        => DecisionControlStyle.Button(button, state, ControlMetrics, compact);

}

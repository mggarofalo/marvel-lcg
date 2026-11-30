using Godot;
using Marvel.View;

namespace Marvel.Godot;

/// <summary>Owns modal inspector focus, dismissal, and stable-source restoration.</summary>
internal sealed class CardInspectorFocus
{
    private readonly Main main;
    private readonly CardInspectorState state;
    internal Control? PreviewSource { get; set; }
    private CardInspectorReturn? returnTo;

    internal CardInspectorFocus(Main main, CardInspectorState state)
    {
        this.main = main;
        this.state = state;
    }

    internal void FocusDetail(int token)
    {
        if (!InteractionControl.IsUsable(main)
            || !state.FocusStands(token)
            || !InteractionControl.IsUsable(main.cardInspector)
            || main.cardInspectorContent.GetChildCount() != 1
            || main.cardInspectorContent.GetChild(0) is not Control detail
            || !InteractionControl.IsUsable(detail) || !main.cardInspector.IsAncestorOf(detail))
        {
            return;
        }

        detail.GrabFocus();
    }

    internal void RememberSource(int? targetId, Control? source)
    {
        string? paymentControl = source?.HasMeta("payment_inspection") == true
            ? source.Name.ToString() : null;
        returnTo = new CardInspectorReturn(
            targetId,
            source is not CardControl && paymentControl is null ? source : null,
            paymentControl,
            paymentControl is null ? null : main.decisions.composer);
    }

    /// <summary>Binds the frame's pointer and the inspector's own controls to its state.</summary>
    internal void BindFrame()
    {
        main.cardInspectorFrame.MouseEntered += () =>
        {
            state.Hover(inside: true);
            main.cardInspectorFrame.FocusMode = Control.FocusModeEnum.Click;
            main.cardInspectorScroll.FocusMode = Control.FocusModeEnum.Click;
        };
        main.cardInspectorFrame.MouseExited += () =>
        {
            state.Hover(inside: false);
            ScheduleHide();
        };
        main.cardInspectorClose.Pressed += () => Hide();
        BindFocus(main.cardInspectorFrame);
        BindFocus(main.cardInspectorClose);
        BindFocus(main.cardInspectorScroll);
    }

    internal void Input(InputEvent input)
    {
        if (CompleteBackdropDismissal(input))
        {
            return;
        }
        if (CycleModalFocus(input) || DismissWithKeyboard(input))
        {
            return;
        }
        if (OutsideClick(input) && state.PressBackdrop())
        {
            main.GetViewport().SetInputAsHandled();
        }
    }

    internal void ObservePreviewPointer(InputEvent input)
    {
        if (state.Mode != CardInspectorMode.Preview
            || input is not InputEventMouseMotion motion) return;
        bool inside = main.cardInspectorFrame.GetGlobalRect().HasPoint(motion.Position);
        if (inside == state.Hovered) return;
        state.Hover(inside);
        if (!inside) ScheduleHide();
    }

    private bool CompleteBackdropDismissal(InputEvent input)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }
            || state.ReleaseBackdrop() is not { } token) return false;
        main.GetViewport().SetInputAsHandled();
        int framesRemaining = 2;
        void HideAfterInputFrame()
        {
            framesRemaining--;
            if (framesRemaining > 0) return;
            main.GetTree().ProcessFrame -= HideAfterInputFrame;
            if (state.DismissalStands(token)) Hide();
        }
        main.GetTree().ProcessFrame += HideAfterInputFrame;
        return true;
    }

    private bool CycleModalFocus(InputEvent input)
    {
        if (!state.Pinned
            || input is not InputEventKey { Keycode: Key.Tab, Pressed: true } tab) return false;
        CycleFocus(tab.ShiftPressed);
        main.GetViewport().SetInputAsHandled();
        return true;
    }

    private bool DismissWithKeyboard(InputEvent input)
    {
        if (state.Mode == CardInspectorMode.Hidden || !input.IsActionPressed("ui_cancel")) return false;
        Hide();
        main.GetViewport().SetInputAsHandled();
        return true;
    }

    internal void ScheduleHide()
    {
        int token = state.SchedulePreviewHide();
        main.GetTree().CreateTimer(0.3).Timeout += () =>
        {
            if (InteractionControl.IsUsable(main) && InteractionControl.IsUsable(main.cardInspector)
                && state.TryExpirePreview(token, held: HasFocus() || SourceHasPointer()))
            {
                main.cardInspectorFrame.FocusMode = Control.FocusModeEnum.None;
                main.cardInspectorScroll.FocusMode = Control.FocusModeEnum.None;
                main.cardInspector.Visible = false;
            }
        };
    }

    private bool SourceHasPointer()
    {
        if (!InteractionControl.IsUsable(PreviewSource)) return false;
        Control? hovered = main.GetViewport().GuiGetHoveredControl();
        return InteractionControl.IsUsable(hovered)
            && (hovered == PreviewSource || PreviewSource!.IsAncestorOf(hovered));
    }

    private void BindFocus(Control control)
    {
        control.FocusEntered += state.HoldPreview;
        control.FocusExited += ScheduleHide;
    }

    internal bool HasFocus()
    {
        Control? focused = main.GetViewport()?.GuiGetFocusOwner();
        return InteractionControl.IsUsable(focused)
            && (focused == main.cardInspectorFrame || main.cardInspectorFrame.IsAncestorOf(focused));
    }

    internal void Hide(bool restoreFocus = true)
    {
        CardInspectorReturn? restore = state.Pinned && restoreFocus ? returnTo : null;
        int token = state.Hide();
        main.cardInspectorFrame.FocusMode = Control.FocusModeEnum.None;
        main.cardInspectorScroll.FocusMode = Control.FocusModeEnum.None;
        if (main.cardInspector.HasMeta("inspected_card_anchor"))
            main.cardInspector.RemoveMeta("inspected_card_anchor");
        returnTo = null;
        main.cardInspector.Visible = false;
        if (restore is not null) ScheduleRestoration(restore, token);
    }

    private void ScheduleRestoration(CardInspectorReturn restore, int token)
    {
        if (restore.Reference is { } reference)
            Callable.From(() => RestoreReference(reference, token)).CallDeferred();
        else if (restore.TargetId is { } targetId)
            Callable.From(() => RestoreSource(targetId, restore.PaymentControl, restore.PaymentDraft, token)).CallDeferred();
    }

    private void RestoreReference(Control reference, int token)
    {
        if (state.RestorationStands(token)
            && InteractionControl.IsUsable(reference) && reference.IsVisibleInTree())
            CardFocusPreview.Restore(reference);
    }

    internal static InterfaceScale FittedScale(
        BoardCardPresentation card,
        InterfaceScale requested,
        float viewportHeight)
    {
        int baseHeight = VisualSystem.CardFrame(card.Kind).Family == CardFrameFamily.Scheme ? 400 : 560;
        int available = (int)MathF.Floor(Math.Max(1, viewportHeight - 48) * 100 / baseHeight / 10) * 10;
        return (InterfaceScale)Math.Clamp(Math.Min((int)requested, available), 50, 150);
    }

    internal static bool IsInsideCard(Node? node)
    {
        for (Node? current = node; current is not null; current = current.GetParent())
        {
            if (current is CardControl)
            {
                return true;
            }
        }
        return false;
    }

    internal static void IgnoreMouseRecursively(Node node, bool interactiveRules = true)
    {
        if (interactiveRules && node is RichTextLabel rules)
        {
            rules.MouseFilter = Control.MouseFilterEnum.Stop;
            return;
        }
        if (node is Control control)
        {
            control.MouseFilter = Control.MouseFilterEnum.Ignore;
        }
        foreach (Node child in node.GetChildren())
        {
            IgnoreMouseRecursively(child, interactiveRules);
        }
    }

    internal static void RestoreMouseRecursively(Node node)
    {
        if (node is RichTextLabel rules)
        {
            rules.MouseFilter = Control.MouseFilterEnum.Stop;
            return;
        }
        if (node is Control control)
        {
            control.MouseFilter = Control.MouseFilterEnum.Pass;
        }
        foreach (Node child in node.GetChildren())
        {
            RestoreMouseRecursively(child);
        }
    }

    private bool OutsideClick(InputEvent input) => state.Mode != CardInspectorMode.Hidden
        && input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click
        && !main.cardInspectorFrame.GetGlobalRect().HasPoint(click.Position);

    private void CycleFocus(bool reverse)
    {
        var candidates = new List<Control>();
        if (main.cardInspectorContent.GetChildCount() > 0
            && main.cardInspectorContent.GetChild(0) is Control detail)
        {
            candidates.Add(detail);
        }
        candidates.AddRange(main.cardInspectorFrame
            .FindChildren("*", "Button", true, false)
            .OfType<Button>()
            .Where(button => button.Visible && !button.Disabled));
        if (candidates.Count == 0) return;
        Control? focused = main.GetViewport().GuiGetFocusOwner();
        int current = candidates.IndexOf(focused!);
        int offset = reverse ? -1 : 1;
        int next = current < 0
            ? 0
            : (current + offset + candidates.Count) % candidates.Count;
        candidates[next].GrabFocus();
    }

    private void RestoreSource(int targetId, string? paymentControl,
        Marvel.Decisions.DecisionComposer? paymentDraft, int token)
    {
        if (InteractionControl.IsUsable(main)
            && state.RestorationStands(token)
            && (paymentControl is null || ReferenceEquals(main.decisions.composer, paymentDraft))
            && (paymentControl is not null
                ? main.decisions.FocusHost.FindChild(paymentControl, true, false) as Control
                : main.boardRender?.ControlFor(targetId)) is Control source
            && InteractionControl.IsUsable(source))
        {
            CardFocusPreview.Restore(source);
            InteractionControl.ResetDisabledScrollAncestors(source);
        }
    }

}

namespace Marvel.Godot;

/// <summary>
/// Owns what the card inspector shows and every operation still pending against it.
/// Each pending operation (preview hide, detail focus, backdrop dismissal and
/// source restoration) holds its own token, so cancelling one never cancels another.
/// </summary>
internal sealed class CardInspectorState
{
    private readonly Pending previewHide = new();
    private readonly Pending detailFocus = new();
    private readonly Pending backdropDismissal = new();
    private readonly Pending restoration = new();
    private bool backdropPressed;

    internal CardInspectorMode Mode { get; private set; }

    /// <summary>The inspected card while the inspector is shown; null when hidden.</summary>
    internal int? CardId { get; private set; }

    /// <summary>Whether the pointer is over the inspector frame; reset when it hides.</summary>
    internal bool Hovered { get; private set; }

    internal bool Pinned => Mode == CardInspectorMode.Pinned;

    internal bool Shows(int? cardId) => Mode != CardInspectorMode.Hidden && CardId == cardId;

    /// <summary>
    /// Shows a card and returns the token its deferred detail focus must still hold.
    /// Re-showing the pinned card keeps a dismissal in progress, because the player
    /// dismissed that inspection; any other inspection supersedes it. Our choice.
    /// </summary>
    internal int Show(int? cardId, bool pinned)
    {
        bool sameInspection = pinned && CardId == cardId;
        Mode = pinned ? CardInspectorMode.Pinned : CardInspectorMode.Preview;
        CardId = cardId;
        previewHide.Cancel();
        if (!sameInspection)
        {
            backdropPressed = false;
            backdropDismissal.Cancel();
        }
        if (pinned) restoration.Cancel();
        return detailFocus.Begin();
    }

    internal bool FocusStands(int token) => detailFocus.IsCurrent(token);

    /// <summary>Records the pointer over or off the frame; entering holds a preview open.</summary>
    internal void Hover(bool inside)
    {
        Hovered = inside;
        if (inside) previewHide.Cancel();
    }

    /// <summary>Focus entering the inspector holds a preview open.</summary>
    internal void HoldPreview() => previewHide.Cancel();

    internal int SchedulePreviewHide() => previewHide.Begin();

    /// <summary>
    /// Hides a preview whose scheduled hide is still current, unless the pointer is
    /// over the frame or <paramref name="held"/> reports focus or pointer on its source.
    /// </summary>
    internal bool TryExpirePreview(int token, bool held)
    {
        if (!previewHide.IsCurrent(token) || Mode != CardInspectorMode.Preview || Hovered || held)
            return false;
        Mode = CardInspectorMode.Hidden;
        CardId = null;
        return true;
    }

    /// <summary>A press outside a pinned inspector begins its dismissal.</summary>
    internal bool PressBackdrop()
    {
        if (!Pinned) return false;
        backdropPressed = true;
        return true;
    }

    /// <summary>
    /// Completes a backdrop press and returns the token the deferred hide must still
    /// hold, or null when no press began the gesture.
    /// </summary>
    internal int? ReleaseBackdrop()
    {
        if (!backdropPressed) return null;
        backdropPressed = false;
        return backdropDismissal.Begin();
    }

    internal bool DismissalStands(int token) => backdropDismissal.IsCurrent(token);

    /// <summary>Hides the inspector, cancels every pending operation and returns the restoration token.</summary>
    internal int Hide()
    {
        Mode = CardInspectorMode.Hidden;
        CardId = null;
        Hovered = false;
        backdropPressed = false;
        previewHide.Cancel();
        detailFocus.Cancel();
        backdropDismissal.Cancel();
        return restoration.Begin();
    }

    internal bool RestorationStands(int token) => restoration.IsCurrent(token);

    /// <summary>One pending operation; beginning or cancelling it makes earlier tokens stale.</summary>
    private sealed class Pending
    {
        private int current;

        internal int Begin() => current = checked(current + 1);

        internal void Cancel() => current = checked(current + 1);

        internal bool IsCurrent(int token) => token == current;
    }
}

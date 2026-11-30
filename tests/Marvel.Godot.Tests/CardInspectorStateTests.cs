using Xunit;

namespace Marvel.Godot.Tests;

/// <summary>Managed checks for the card inspector's modes and pending-operation tokens; no native UI claims.</summary>
public sealed class CardInspectorStateTests
{
    [Fact]
    public void AnInspectorStartsHiddenAndShowsNothing()
    {
        var state = new CardInspectorState();
        Assert.Equal(CardInspectorMode.Hidden, state.Mode);
        Assert.Null(state.CardId);
        Assert.False(state.Pinned);
        Assert.False(state.Shows(null));
    }

    [Fact]
    public void ShowingACardNamesItsModeAndCard()
    {
        var state = new CardInspectorState();
        state.Show(7, pinned: false);
        Assert.Equal(CardInspectorMode.Preview, state.Mode);
        Assert.True(state.Shows(7));
        Assert.False(state.Shows(8));
        Assert.False(state.Pinned);
        state.Show(8, pinned: true);
        Assert.Equal(CardInspectorMode.Pinned, state.Mode);
        Assert.True(state.Pinned);
        Assert.Equal(8, state.CardId);
    }

    [Fact]
    public void HidingClearsTheCardThePointerAndEveryPendingOperation()
    {
        var state = new CardInspectorState();
        int focus = state.Show(7, pinned: true);
        state.Hover(inside: true);
        Assert.True(state.PressBackdrop());
        int dismissal = state.ReleaseBackdrop()!.Value;
        state.Hide();
        Assert.Equal(CardInspectorMode.Hidden, state.Mode);
        Assert.Null(state.CardId);
        Assert.False(state.Hovered);
        Assert.False(state.FocusStands(focus));
        Assert.False(state.DismissalStands(dismissal));
    }

    [Fact]
    public void HidingAbandonsABackdropPress()
    {
        var state = new CardInspectorState();
        state.Show(7, pinned: true);
        Assert.True(state.PressBackdrop());
        state.Hide();
        Assert.Null(state.ReleaseBackdrop());
    }

    [Fact]
    public void AScheduledPreviewHideExpiresOnlyAnUnheldUnhoveredCurrentPreview()
    {
        var state = new CardInspectorState();
        state.Show(7, pinned: false);
        int token = state.SchedulePreviewHide();
        Assert.False(state.TryExpirePreview(token, held: true));
        Assert.True(state.Shows(7));
        Assert.True(state.TryExpirePreview(token, held: false));
        Assert.Equal(CardInspectorMode.Hidden, state.Mode);
        Assert.Null(state.CardId);
    }

    [Fact]
    public void HoverFocusOrAnotherShowCancelsAScheduledPreviewHide()
    {
        var state = new CardInspectorState();
        state.Show(7, pinned: false);
        int hovered = state.SchedulePreviewHide();
        state.Hover(inside: true);
        state.Hover(inside: false);
        Assert.False(state.TryExpirePreview(hovered, held: false));
        int focused = state.SchedulePreviewHide();
        state.HoldPreview();
        Assert.False(state.TryExpirePreview(focused, held: false));
        int reshown = state.SchedulePreviewHide();
        state.Show(8, pinned: false);
        Assert.False(state.TryExpirePreview(reshown, held: false));
        Assert.True(state.Shows(8));
    }

    [Fact]
    public void APointerLeavingTheFrameLeavesAScheduledHideStanding()
    {
        var state = new CardInspectorState();
        state.Show(7, pinned: false);
        int token = state.SchedulePreviewHide();
        state.Hover(inside: false);
        Assert.True(state.TryExpirePreview(token, held: false));
    }

    [Fact]
    public void APointerOverTheFrameKeepsAPreviewOpen()
    {
        var state = new CardInspectorState();
        state.Show(7, pinned: false);
        state.Hover(inside: true);
        int token = state.SchedulePreviewHide();
        Assert.True(state.Hovered);
        Assert.False(state.TryExpirePreview(token, held: false));
    }

    [Fact]
    public void APinnedInspectorIsNotExpiredByAPreviewHide()
    {
        var state = new CardInspectorState();
        state.Show(7, pinned: false);
        int token = state.SchedulePreviewHide();
        state.Show(7, pinned: true);
        Assert.False(state.TryExpirePreview(token, held: false));
        int stale = state.SchedulePreviewHide();
        Assert.False(state.TryExpirePreview(stale, held: false));
        Assert.True(state.Pinned);
    }

    [Fact]
    public void EachPendingOperationHasItsOwnCancelToken()
    {
        var state = new CardInspectorState();
        int focus = state.Show(7, pinned: true);
        state.SchedulePreviewHide();
        state.Hover(inside: true);
        state.HoldPreview();
        Assert.True(state.FocusStands(focus));
        Assert.True(state.PressBackdrop());
        int dismissal = state.ReleaseBackdrop()!.Value;
        state.SchedulePreviewHide();
        Assert.True(state.DismissalStands(dismissal));
        Assert.True(state.FocusStands(focus));
    }

    [Fact]
    public void ALaterShowSupersedesDeferredDetailFocus()
    {
        var state = new CardInspectorState();
        int first = state.Show(7, pinned: true);
        int second = state.Show(8, pinned: true);
        Assert.False(state.FocusStands(first));
        Assert.True(state.FocusStands(second));
    }

    [Fact]
    public void OnlyAPinnedInspectorBeginsABackdropDismissal()
    {
        var state = new CardInspectorState();
        Assert.False(state.PressBackdrop());
        state.Show(7, pinned: false);
        Assert.False(state.PressBackdrop());
        Assert.Null(state.ReleaseBackdrop());
        state.Show(7, pinned: true);
        Assert.True(state.PressBackdrop());
        Assert.NotNull(state.ReleaseBackdrop());
        Assert.Null(state.ReleaseBackdrop());
    }

    [Fact]
    public void PinningAnotherCardSupersedesABackdropDismissalInProgress()
    {
        var state = new CardInspectorState();
        state.Show(7, pinned: true);
        Assert.True(state.PressBackdrop());
        int released = state.ReleaseBackdrop()!.Value;
        state.Show(8, pinned: true);
        Assert.False(state.DismissalStands(released));
        Assert.True(state.PressBackdrop());
        state.Show(9, pinned: true);
        Assert.Null(state.ReleaseBackdrop());
    }

    [Fact]
    public void ReshowingTheDismissedPinnedCardKeepsItsDismissal()
    {
        var state = new CardInspectorState();
        state.Show(7, pinned: true);
        Assert.True(state.PressBackdrop());
        int released = state.ReleaseBackdrop()!.Value;
        state.Show(7, pinned: true);
        Assert.True(state.DismissalStands(released));
        Assert.True(state.PressBackdrop());
        state.Show(7, pinned: true);
        Assert.NotNull(state.ReleaseBackdrop());
    }

    [Fact]
    public void PreviewingTheDismissedCardSupersedesItsDismissal()
    {
        var state = new CardInspectorState();
        state.Show(7, pinned: true);
        Assert.True(state.PressBackdrop());
        int released = state.ReleaseBackdrop()!.Value;
        state.Show(7, pinned: false);
        Assert.False(state.DismissalStands(released));
    }

    [Fact]
    public void OnlyTheLatestHideRestoresFocusAndAPinnedShowCancelsIt()
    {
        var state = new CardInspectorState();
        state.Show(7, pinned: true);
        int first = state.Hide();
        int second = state.Hide();
        Assert.False(state.RestorationStands(first));
        Assert.True(state.RestorationStands(second));
        state.Show(8, pinned: false);
        Assert.True(state.RestorationStands(second));
        state.Show(8, pinned: true);
        Assert.False(state.RestorationStands(second));
    }
}

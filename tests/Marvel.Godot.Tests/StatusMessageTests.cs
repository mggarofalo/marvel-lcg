using Marvel.Client;
using Xunit;

namespace Marvel.Godot.Tests;

public sealed class StatusMessageTests
{
    private static readonly ClientStartupError Stale = new("stale_decision", "The prompt changed.");

    [Fact]
    public void AnAdverseTableStateReadsAsDanger()
    {
        StatusMessage rejected = StatusMessage.For(GameProgressPresentation.DecisionRejected(Stale), responseStaged: false);

        Assert.StartsWith("DECISION REJECTED", rejected.Text, StringComparison.Ordinal);
        Assert.Equal(StatusTone.Danger, rejected.Tone);
    }

    [Fact]
    public void AnOrdinaryTableStateReadsAsOrdinary()
    {
        StatusMessage resolving = StatusMessage.For(GameProgressPresentation.Resolving(), responseStaged: false);

        Assert.Equal(GameProgressPresentation.Resolving().Status, resolving.Text);
        Assert.Equal(StatusTone.Ordinary, resolving.Tone);
    }

    // The words and the tone always come from one message, so a notice after a rejection
    // never inherits the rejection's warning.
    [Fact]
    public void ANoticeCarriesItsOwnOrdinaryTone()
    {
        Assert.Equal(new StatusMessage("INVITATION COPIED", StatusTone.Ordinary), StatusMessage.Notice("INVITATION COPIED"));
        Assert.Equal(new StatusMessage("CLIPBOARD UNAVAILABLE", StatusTone.Danger), StatusMessage.Alert("CLIPBOARD UNAVAILABLE"));
        Assert.Equal(new StatusMessage(string.Empty, StatusTone.Ordinary), StatusMessage.None);
    }

    [Fact]
    public void AStagedResponseReadsAsResolvingWhileTheTableIsNotAdverse()
    {
        StatusMessage staged = StatusMessage.For(GameProgressPresentation.Resolving(), responseStaged: true);

        Assert.Equal(new StatusMessage("RESOLVING", StatusTone.Ordinary), staged);
    }

    // A presentation that failed during playback locks the table; playback never masks that failure.
    [Fact]
    public void AnAdverseTableStateIsNeverMaskedByAStagedResponse()
    {
        GameProgressPresentation unconfirmed = GameProgressPresentation.Unconfirmed(Stale);

        StatusMessage staged = StatusMessage.For(unconfirmed, responseStaged: true);

        Assert.Equal(new StatusMessage(unconfirmed.Status, StatusTone.Danger), staged);
    }

    [Fact]
    public void ANoticeOverAnAdverseTableKeepsTheWarningAndFollowsIt()
    {
        StatusMessage table = StatusMessage.For(GameProgressPresentation.Unconfirmed(Stale), responseStaged: false);

        StatusMessage shown = StatusMessage.Over(table, StatusMessage.Notice("INTERACTION REPORT COPIED"));

        Assert.Equal(new StatusMessage(table.Text + "  ·  INTERACTION REPORT COPIED", StatusTone.Danger), shown);
    }

    [Fact]
    public void ANoticeReplacesAnOrdinaryOrEmptyTableStatus()
    {
        StatusMessage notice = StatusMessage.Notice("INVITATION COPIED");
        StatusMessage ordinary = StatusMessage.For(GameProgressPresentation.Resolving(), responseStaged: false);

        Assert.Equal(notice, StatusMessage.Over(ordinary, notice));
        Assert.Equal(notice, StatusMessage.Over(StatusMessage.None, notice));
        Assert.Equal(notice, StatusMessage.Over(new StatusMessage(" ", StatusTone.Danger), notice));
    }
}

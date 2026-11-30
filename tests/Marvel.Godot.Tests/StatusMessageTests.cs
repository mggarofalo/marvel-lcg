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
    public void AStagedResponseReadsAsResolvingWhateverItsOutcome()
    {
        StatusMessage staged = StatusMessage.For(GameProgressPresentation.Unconfirmed(Stale), responseStaged: true);

        Assert.Equal(new StatusMessage("RESOLVING", StatusTone.Ordinary), staged);
    }
}

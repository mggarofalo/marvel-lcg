using Marvel.Client;
using Marvel.Protocol;
using Xunit;

namespace Marvel.Godot.Tests;

/// <summary>Managed checks for the campaign panel's request state; no native UI claims.</summary>
public sealed class CampaignRequestStateTests
{
    private static readonly EngineRequest Choice = new(EngineProtocol.Version, "choice", EngineProtocol.Campaign, "campaign")
        { Campaign = new("mode") };

    [Fact]
    public void AChoiceThatCannotBeRecordedIsNeitherSentNorRetainedForRecovery()
    {
        var state = new CampaignRequestState { Connection = Campaign() };
        Assert.True(state.TryBegin(CampaignActivity.RecordingChoice));
        Assert.Throws<IOException>(() => state.Record(state.Connection!, Choice, _ => throw new IOException("disk full")));
        Assert.Equal(CampaignActivity.RecordingChoice, state.Activity);
        Assert.False(state.AwaitingRecovery);
        Assert.Contains("not sent", CampaignWording.RequestFailure(state.Activity), StringComparison.Ordinal);
        state.End();
        Assert.True(state.CanBegin);
    }

    [Fact]
    public void ARecordedChoiceIsSavedBeforeItIsSent()
    {
        var state = new CampaignRequestState { Connection = Campaign() };
        CampaignConnection? saved = null;
        Assert.True(state.TryBegin(CampaignActivity.RecordingChoice));
        Assert.False(state.Record(state.Connection!, Choice, connection => saved = connection));
        Assert.Same(Choice, saved!.Pending);
        Assert.Same(saved, state.Connection);
        Assert.Equal(CampaignActivity.Sending, state.Activity);
        Assert.Contains("Recover this exact choice", CampaignWording.RequestFailure(state.Activity), StringComparison.Ordinal);
    }

    [Fact]
    public void ANewCampaignThatCannotBeRecordedLeavesThePreviousCampaignInCharge()
    {
        var previous = Campaign();
        var state = new CampaignRequestState { Connection = previous };
        Assert.True(state.TryBegin(CampaignActivity.RecordingChoice));
        Assert.Throws<IOException>(() => state.Record(Campaign() with { CampaignId = null }, Choice, _ => throw new IOException("disk full")));
        Assert.Same(previous, state.Connection);
        state.End();
        Assert.True(state.TryBegin(CampaignActivity.RecordingChoice));
        var created = Campaign() with { CampaignId = null };
        Assert.True(state.Record(created, Choice, _ => { }));
        Assert.Equal(created.LocalId, state.Connection!.LocalId);
        Assert.Same(Choice, state.Connection.Pending);
    }

    [Fact]
    public void ANewCampaignCannotBeRecordedWhileAChoiceAwaitsRecovery()
    {
        var state = new CampaignRequestState { Connection = Campaign() with { Pending = Choice } };
        Assert.True(state.TryBegin(CampaignActivity.RecordingChoice));
        Assert.Throws<InvalidOperationException>(() => state.Record(Campaign(), Choice, _ => { }));
        Assert.Same(Choice, state.Connection!.Pending);
    }

    [Fact]
    public void ANewCampaignOrImportReleasesTheCampaignOnScreenFirst()
    {
        var state = new CampaignRequestState { Connection = Campaign() };
        Assert.True(state.TryRelease());
        Assert.Null(state.Connection);
        Assert.True(state.TryBegin(CampaignActivity.RecordingChoice));
        Assert.Throws<IOException>(() => state.Record(Campaign() with { CampaignId = null }, Choice, _ => throw new IOException("disk full")));
        Assert.Null(state.Connection);
        Assert.False(state.CanRecover);
    }

    [Fact]
    public void CreateIsRefusedWhileAResumedChoiceAwaitsRecoveryOrARequestRuns()
    {
        var waiting = Campaign() with { Pending = Choice };
        var state = new CampaignRequestState { Connection = waiting };
        Assert.False(state.TryRelease());
        Assert.Same(waiting, state.Connection);
        var running = new CampaignRequestState { Connection = Campaign() };
        Assert.True(running.TryBegin(CampaignActivity.Connecting));
        Assert.False(running.TryRelease());
        Assert.NotNull(running.Connection);
    }

    [Fact]
    public void AChoiceAwaitingRecoveryCannotBeReplacedByANewCampaign()
    {
        var waiting = Campaign() with { Pending = Choice };
        var state = new CampaignRequestState { Connection = waiting };
        Assert.False(state.TryAdopt(Campaign()));
        Assert.Same(waiting, state.Connection);
        Assert.True(state.CanRecover);
        Assert.False(state.CanManage);
    }

    [Fact]
    public void ARunningRequestExcludesAnotherAndANewCampaign()
    {
        var state = new CampaignRequestState();
        Assert.True(state.TryBegin(CampaignActivity.Connecting));
        Assert.False(state.TryBegin(CampaignActivity.OpeningTable));
        Assert.False(state.TryAdopt(Campaign()));
        Assert.Null(state.Connection);
        state.End();
        var adopted = Campaign();
        Assert.True(state.TryAdopt(adopted));
        Assert.Same(adopted, state.Connection);
    }

    [Fact]
    public void ARefusedSaveCanBeDeletedButNotManaged()
    {
        var state = new CampaignRequestState { Connection = Campaign() with { Refused = true } };
        Assert.True(state.CanBegin);
        Assert.False(state.CanManage);
    }

    private static CampaignConnection Campaign() => new(Guid.NewGuid().ToString("N"), "", "Campaign", "id", "owner", null, null);
}

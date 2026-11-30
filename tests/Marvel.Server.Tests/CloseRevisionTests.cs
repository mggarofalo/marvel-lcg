using Marvel.Protocol;
using Marvel.Rules.Play;
using Xunit;

namespace Marvel.Server.Tests;

/// <summary>A close is composed for one table revision, like every other change to a table.</summary>
public sealed class CloseRevisionTests
{
    private static readonly DatasetGameFactory Factory =
        DatasetGameFactory.Load(Marvel.Tests.RepositoryPaths.Root);

    private static readonly GameSpecification TwoSeats =
        new("rhino", ["spider_man", "captain_marvel"], [], Seed: 7);

    [Fact]
    public void ACloseWithoutAnExpectedRevisionIsInvalidAndLeavesTheTableOpen()
    {
        var host = new EngineHost(Factory);
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", TwoSeats));

        EngineResponse closed = host.Exchange(
            EngineRequest.CloseGame("close", "table", opened.Capability!, opened.Revision) with { ExpectedRevision = null });

        Assert.Equal("invalid_request", closed.Error?.Code);
        Assert.Null(host.Exchange(EngineRequest.SyncGame("sync", "table", opened.Capability!)).Error);
    }

    [Fact]
    public void AnOwnerCloseComposedForAnEarlierRevisionIsStaleAndLeavesTheTableOpen()
    {
        var host = new EngineHost(Factory);
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", TwoSeats));
        EngineResponse kept = host.Exchange(EngineRequest.ResolveGame(
            "keep", "table", opened.Capability!,
            new Decision(Assert.Single(Assert.IsType<Marvel.Rules.Prompts.Prompt>(opened.Prompt).Affordances).Id, []),
            opened.Revision));
        Assert.Null(kept.Error);

        EngineResponse stale = host.Exchange(EngineRequest.CloseGame("close", "table", opened.Capability!, opened.Revision));

        Assert.Equal("stale_close", stale.Error?.Code);
        Assert.Equal(EngineFailureDisposition.Rejected, stale.Error?.Disposition);
        Assert.Null(host.Exchange(EngineRequest.SyncGame("sync", "table", opened.Capability!)).Error);
        Assert.Null(host.Exchange(EngineRequest.CloseGame("current", "table", opened.Capability!, kept.Revision)).Error);
        Assert.Equal("session_not_found",
            host.Exchange(EngineRequest.SyncGame("after", "table", opened.Capability!)).Error?.Code);
    }

    [Fact]
    public void ASeatLeavingWithAStaleRevisionKeepsItsAuthority()
    {
        var host = new EngineHost(Factory, visibility: new Marvel.View.RestrictedVisibilityPolicy(0));
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", TwoSeats));
        EngineResponse attached = host.Exchange(EngineRequest.AttachGame(
            "attach", "table", Assert.Single(opened.Invitations!).Invitation));

        EngineResponse future = host.Exchange(
            EngineRequest.CloseGame("leave", "table", attached.Capability!, attached.Revision + 1));
        EngineResponse owner = host.Exchange(EngineRequest.SyncGame("owner", "table", opened.Capability!));
        Assert.Null(host.Exchange(EngineRequest.ResolveGame(
            "advance", "table", opened.Capability!,
            new Decision(Assert.Single(Assert.IsType<Marvel.Rules.Prompts.Prompt>(owner.Prompt).Affordances).Id, []),
            owner.Revision)).Error);
        EngineResponse earlier = host.Exchange(
            EngineRequest.CloseGame("leave-earlier", "table", attached.Capability!, attached.Revision));

        Assert.Equal("stale_close", future.Error?.Code);
        Assert.Equal("stale_close", earlier.Error?.Code);
        Assert.Null(host.Exchange(EngineRequest.SyncGame("sync", "table", attached.Capability!)).Error);
    }

    [Fact]
    public void LeavingACampaignTableNeedsTheCurrentRevision()
    {
        var host = new CampaignHost(new SyntheticCampaignFactory(), new MemoryCampaignStore(), new MemorySessionStore());
        var created = host.Exchange(CampaignHostTests.Create());
        var opened = host.Exchange(CampaignHostTests.Command(created, "start", 0) with { Entry = EntryClaim.Create() });

        Assert.Equal("invalid_request", host.Exchange(
            EngineRequest.CloseGame("missing", opened.GameId, opened.Capability!, 0) with { ExpectedRevision = null }).Error?.Code);
        Assert.Equal("stale_close", host.Exchange(
            EngineRequest.CloseGame("stale", opened.GameId, opened.Capability!, opened.Revision + 1)).Error?.Code);
        Assert.Null(host.Exchange(
            EngineRequest.CloseGame("leave", opened.GameId, opened.Capability!, opened.Revision)).Error);
    }
}

using System.Collections.Concurrent;
using Marvel.Observability;
using Marvel.Protocol;
using Marvel.Tests;
using Marvel.View;
using Xunit;

namespace Marvel.Server.Tests;

public sealed class SeatAuthorityObservationTests : OperationalLoggingTestBase
{
    [Fact]
    public void ARevokedCapabilityIsNeverRecordedAsAnAuthorizedSeat()
    {
        var sink = new CollectingSink();
        var log = new OperationalLog(sink, "test");
        var host = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root),
            visibility: new RestrictedVisibilityPolicy(0), log: log);
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "revoked-seat",
            new GameSpecification("rhino", ["spider_man", "captain_marvel"], [], 91)));
        EngineResponse attached = host.Exchange(EngineRequest.AttachGame(
            "attach", "revoked-seat", Assert.Single(opened.Invitations!).Invitation));
        Assert.Null(host.Exchange(EngineRequest.CloseGame(
            "leave", "revoked-seat", attached.Capability!, attached.Revision)).Error);

        EngineResponse stale = host.Exchange(EngineRequest.SyncGame("after-leave", "revoked-seat", attached.Capability!));
        log.Flush(TimeSpan.FromSeconds(2));

        Assert.Equal("session_not_found", stale.Error?.Code);
        OperationalRecord record = Assert.Single(sink.Records, item =>
            item.EventId == OperationalEventIds.RequestCompleted && item.Operation == EngineProtocol.Sync);
        Assert.Null(record.AuthorizedSeat);
        Assert.Null(record.Revision);
    }

    [Fact]
    public void ARecoveredOpenIsAcceptedWithoutClaimingACommit()
    {
        var sink = new CollectingSink();
        var log = new OperationalLog(sink, "test");
        var host = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root), log: log);
        EngineRequest open = EngineRequest.OpenGame("open", "recovered-open",
            new GameSpecification("rhino", ["spider_man"], [], 91));

        Assert.Null(host.Exchange(open).Error);
        Assert.Null(host.Exchange(open with { RequestId = "retry" }).Error);
        log.Flush(TimeSpan.FromSeconds(2));

        OperationalRecord[] opens = [.. sink.Records.Where(item =>
            item.EventId == OperationalEventIds.RequestCompleted && item.Operation == EngineProtocol.Open)];
        Assert.Equal(2, opens.Length);
        Assert.All(opens, item => Assert.Equal("accepted", item.Disposition));
        Assert.Equal([true, false], opens.Select(item => item.SaveCommitted));
    }

    [Fact]
    public void ActiveSessionGaugeIgnoresARecoveredOpen()
    {
        var exporter = new CollectingExporter();
        var log = new OperationalLog(new OperationalTelemetrySink(exporter), "test");
        var host = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root), log: log);
        EngineRequest open = EngineRequest.OpenGame("open", "gauge-open",
            new GameSpecification("rhino", ["spider_man"], [], 91));

        EngineResponse opened = host.Exchange(open);
        Assert.Null(host.Exchange(open with { RequestId = "retry" }).Error);
        log.Flush(TimeSpan.FromSeconds(2));
        Assert.Equal([1], exporter.ActiveSessions);

        Assert.Null(host.Exchange(EngineRequest.CloseGame("close", "gauge-open", opened.Capability!, opened.Revision)).Error);
        log.Flush(TimeSpan.FromSeconds(2));
        Assert.Equal([1, 0], exporter.ActiveSessions);
    }

    [Fact]
    public void ActiveSessionGaugeFallsWhenACampaignDeletionWithdrawsItsLiveGame()
    {
        var exporter = new CollectingExporter();
        var log = new OperationalLog(new OperationalTelemetrySink(exporter), "test");
        var host = new CampaignHost(new SyntheticCampaignFactory(), new MemoryCampaignStore(), new MemorySessionStore(), log: log);
        EngineResponse created = host.Exchange(CampaignHostTests.Create());
        EngineResponse started = host.Exchange(CampaignHostTests.Command(created, "start", 0) with { Entry = EntryClaim.Create() });
        Assert.Null(started.Error);
        Assert.Null(host.Exchange(EngineRequest.SyncGame("live", started.GameId, started.Capability!)).Error);

        EngineResponse deleted = host.Exchange(CampaignHostTests.Command(created, "delete", started.Campaign!.Revision));
        log.Flush(TimeSpan.FromSeconds(2));

        Assert.True(deleted.CampaignDeleted);
        Assert.Equal([1, 0], exporter.ActiveSessions);
        Assert.Empty(host.Games.authority.RemoveGames([started.GameId]));
    }

    [Fact]
    public void ActiveSessionGaugeRisesWhenACampaignImportPublishesItsGame()
    {
        var exporter = new CollectingExporter();
        var records = new CollectingSink();
        var log = new OperationalLog(new CompositeOperationalSink(records, new OperationalTelemetrySink(exporter)), "Marvel.Server");
        var host = new CampaignHost(new SyntheticCampaignFactory(), new MemoryCampaignStore(), new MemorySessionStore(), log: log);
        EngineResponse created = host.Exchange(CampaignHostTests.Create());
        EngineResponse started = host.Exchange(CampaignHostTests.Command(created, "start", 0) with { Entry = EntryClaim.Create() });
        EngineResponse exported = host.Exchange(CampaignHostTests.Command(created, "export", started.Campaign!.Revision));

        EngineResponse copied = host.Exchange(new EngineRequest(EngineProtocol.Version, "import", EngineProtocol.Campaign, "copy",
            Entry: EntryClaim.Create()) { Campaign = new("import") { Transfer = exported.CampaignTransfer } });
        log.Flush(TimeSpan.FromSeconds(2));

        Assert.Null(copied.Error);
        Assert.Null(host.Exchange(EngineRequest.SyncGame("copy", copied.CampaignGame!.GameId, copied.CampaignGame.Capability)).Error);
        Assert.Equal([1, 2], exporter.ActiveSessions);
        OperationalRecord imported = Assert.Single(records.Records, item => item.EventId == OperationalEventIds.SessionRestored);
        Assert.Equal("import", imported.Stage);
        Assert.Equal("import", OperationalJson.ReadVerified(OperationalJson.Serialize(imported)).Stage);
    }

    private sealed class CollectingExporter : ITelemetryExporter
    {
        private readonly ConcurrentQueue<TelemetryEnvelope> envelopes = new();

        public long[] ActiveSessions => [.. envelopes.SelectMany(envelope => envelope.Metrics)
            .Where(metric => metric.Name == "marvel.sessions.active").Select(metric => (long)metric.Value)];

        public void Export(TelemetryEnvelope envelope) => envelopes.Enqueue(envelope);
    }
}

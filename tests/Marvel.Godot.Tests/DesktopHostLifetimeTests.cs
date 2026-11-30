using System.Collections.Concurrent;
using Marvel.Desktop;
using Marvel.Observability;
using Marvel.Server;
using Marvel.Tests;
using Xunit;

namespace Marvel.Godot.Tests;

public sealed class DesktopHostLifetimeTests
{
    [Fact]
    public async Task FailedCampaignRestoreReleasesTheSaveLockSoTheNextConnectCanRecover()
    {
        string root = TemporaryRoot();
        string campaigns = Path.Combine(root, "Campaigns");
        new FileCampaignStore(campaigns).Dispose();
        // A revocation directory without its manifest fails restore after the writer lease is taken.
        string unreadable = Path.Combine(campaigns, ".deleted", new string('a', 32));
        Directory.CreateDirectory(unreadable);
        await using var lifetime = new DesktopHostLifetime(ClientComposition.ProcessLog);

        var failed = lifetime.Connect(RepositoryPaths.Root, root);
        Assert.False(failed.Succeeded);
        new FileCampaignStore(campaigns).Dispose();

        Directory.Delete(unreadable);
        var recovered = lifetime.Connect(RepositoryPaths.Root, root);
        Assert.True(recovered.Succeeded, recovered.Error?.Message);
        await using var client = recovered.Client!;
        Assert.True((await client.ReadSetupAsync(TestContext.Current.CancellationToken)).Succeeded);
    }

    [Fact]
    public async Task ConnectAfterShutdownReportsTheClosingHostRatherThanMissingContent()
    {
        var sink = new CollectingSink();
        var log = new OperationalLog(sink, "Marvel.Godot");
        await using var lifetime = new DesktopHostLifetime(log);
        await lifetime.ShutdownAsync();

        var refused = lifetime.Connect(RepositoryPaths.Root, TemporaryRoot());

        Assert.Equal(DesktopHostState.Closed, lifetime.State);
        Assert.Null(refused.Client);
        Assert.Equal("host_closing", refused.Error?.Code);
        Assert.Contains("closing", refused.Error!.Message, StringComparison.Ordinal);
        log.Flush(TimeSpan.FromSeconds(10));
        var record = Assert.Single(sink.Records);
        Assert.Equal(OperationalEventIds.ServerStartFailed, record.EventId);
        Assert.Equal("host_closing", record.ErrorCode);
    }

    [Fact]
    public async Task ShutdownDrainsAdmittedHostsThenReleasesTheirSaveStorageOnce()
    {
        string root = TemporaryRoot();
        var lifetime = new DesktopHostLifetime(ClientComposition.ProcessLog);
        var connected = lifetime.Connect(RepositoryPaths.Root, root);
        Assert.True(connected.Succeeded, connected.Error?.Message);
        Assert.Equal(DesktopHostState.Open, lifetime.State);
        Assert.Throws<IOException>(() => new FileCampaignStore(Path.Combine(root, "Campaigns")));

        Task shutdown = lifetime.ShutdownAsync();
        Assert.Same(shutdown, lifetime.ShutdownAsync());
        await shutdown;

        Assert.Equal(DesktopHostState.Closed, lifetime.State);
        new FileCampaignStore(Path.Combine(root, "Campaigns")).Dispose();
        await connected.Client!.DisposeAsync();
    }

    private static string TemporaryRoot() =>
        Path.Combine(Path.GetTempPath(), "marvel-host-lifetime", Guid.NewGuid().ToString("N"));

    private sealed class CollectingSink : IOperationalSink
    {
        private readonly ConcurrentQueue<OperationalRecord> records = new();
        public IReadOnlyList<OperationalRecord> Records => [.. records];
        public void Write(OperationalRecord record) => records.Enqueue(record);
    }
}

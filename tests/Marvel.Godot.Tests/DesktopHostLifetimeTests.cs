using Marvel.Desktop;
using Marvel.Server;
using Marvel.Tests;
using Xunit;

namespace Marvel.Godot.Tests;

public sealed class DesktopHostLifetimeTests
{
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
}

using Marvel.Client;
using Marvel.Protocol;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Server;
using Marvel.Tests;
using Marvel.Transport;
using Xunit;

namespace Marvel.Godot.Tests;

/// <summary>
/// A table frozen by an uncertain save keeps the client's authority, so the
/// same client reaches the saved table again once the server restarts.
/// </summary>
public sealed class LocalGameClientRecoveryRequiredTests : IDisposable
{
    private static readonly DatasetGameFactory Factory = DatasetGameFactory.Load(RepositoryPaths.Root);

    private static readonly GameSpecification Rhino = new("rhino", ["spider_man"], [], Seed: 7);

    private readonly string root = Path.Combine(Path.GetTempPath(), $"marvel-client-recovery-{Guid.NewGuid():N}");

    private bool failAfterRename;

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }

    [Fact]
    public async Task AnUncertainDecisionKeepsTheSessionUntilRestartShowsTheSavedRevision()
    {
        var host = new EngineHost(Factory, store: FaultingStore());
        var client = new LocalGameClient(new InProcessTransport(host));
        ClientEntryResult opened = await client.OpenSessionAsync("table", Rhino, TestContext.Current.CancellationToken);
        Assert.True(opened.Succeeded, opened.Error?.Message);
        long revision = opened.Response!.Revision;
        var keep = Assert.Single(Assert.IsType<Prompt>(opened.Response.Prompt).Affordances);
        failAfterRename = true;

        ClientResolutionResult resolved = await client.ResolveAsync(
            opened.Session!, new Decision(keep.Id, []), TestContext.Current.CancellationToken);

        Assert.Equal(ClientMutationDisposition.Uncertain, resolved.MutationDisposition);
        Assert.Equal(ClientSessionDisposition.Active, resolved.SessionDisposition);
        ClientSynchronizationResult frozen = await client.SynchronizeAsync(opened.Session!, TestContext.Current.CancellationToken);
        Assert.Equal(ClientSessionDisposition.Active, frozen.SessionDisposition);
        failAfterRename = false;
        var restarted = new LocalGameClient(new InProcessTransport(new EngineHost(Factory, store: new FileSessionStore(root))));
        ClientSynchronizationResult synced = await restarted.SynchronizeAsync(opened.Session!, TestContext.Current.CancellationToken);
        Assert.True(synced.Succeeded, synced.Error?.Message);
        Assert.Equal(revision + 1, synced.Response!.Revision);
    }

    [Fact]
    public async Task AnUncertainOpenKeepsItsEntryClaimThroughARetryAndRecoversAfterRestart()
    {
        var host = new EngineHost(Factory, store: FaultingStore());
        var client = new LocalGameClient(new InProcessTransport(host));
        failAfterRename = true;

        ClientEntryResult uncertain = await client.OpenSessionAsync("table", Rhino, TestContext.Current.CancellationToken);
        ClientEntryAttempt attempt = Assert.IsType<ClientEntryAttempt>(uncertain.PendingEntry);
        failAfterRename = false;
        ClientEntryResult retried = await client.RetryEntryAsync(attempt, TestContext.Current.CancellationToken);

        Assert.False(retried.Succeeded);
        Assert.Same(attempt, retried.PendingEntry);
        var restarted = new LocalGameClient(new InProcessTransport(new EngineHost(Factory, store: new FileSessionStore(root))));
        ClientEntryResult recovered = await restarted.RetryEntryAsync(attempt, TestContext.Current.CancellationToken);
        Assert.True(recovered.Succeeded, recovered.Error?.Message);
        Assert.Single(new FileSessionStore(root).Load());
    }

    private FileSessionStore FaultingStore() => new(root, (temporary, manifest) =>
    {
        DurableFiles.MoveDurably(temporary, manifest, overwrite: true);
        if (failAfterRename) throw new IOException("simulated directory flush failure");
    });
}

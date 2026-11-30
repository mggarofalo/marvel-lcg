using Marvel.Client;
using Marvel.Protocol;
using Xunit;

namespace Marvel.Godot.Tests;

/// <summary>Managed checks for opening a campaign table over the client lifecycle; no native UI claims.</summary>
public sealed class CampaignTableInstallTests : LocalGameClientTestBase
{
    private static readonly ClientSession Attempt = new("attempt", "attempt-owner");

    [Fact]
    public async Task AFailedCampaignReadLeavesTheCurrentTableInstalled()
    {
        EngineResponse playing = Table("shared-table");
        ClientGameLifecycle lifecycle = Playing(playing);
        using var campaign = new LocalGameClient(new ScriptedTransport(new IOException("campaign service lost")));

        var (table, error) = await CampaignTableInstall.RunAsync(lifecycle, campaign, Attempt, lifecycle.Observe(), () => true);

        Assert.Null(table);
        Assert.NotNull(error);
        Assert.Same(playing, lifecycle.CurrentGame);
        Assert.True(lifecycle.CanSynchronize);
        Assert.False(lifecycle.EntryPending);
    }

    [Fact]
    public async Task ANewerEntryDuringTheCampaignReadWinsOverIt()
    {
        var lifecycle = new ClientGameLifecycle();
        var read = new HeldTransport();
        var opening = CampaignTableInstall.RunAsync(lifecycle, new LocalGameClient(read), Attempt, lifecycle.Observe(), () => true);
        long newer = lifecycle.BeginEntry();
        read.Complete(Table("attempt") with { RequestId = "local-sync" });

        var (table, error) = await opening;

        Assert.Null(table);
        Assert.NotNull(error);
        Assert.True(lifecycle.IsCurrentEntry(newer));
    }

    [Fact]
    public async Task ANewerEntrySinceTheCampaignRequestBeganWinsOverIt()
    {
        var lifecycle = new ClientGameLifecycle();
        ClientTableObservation requested = lifecycle.Observe();
        long newer = lifecycle.BeginEntry();
        var campaign = new LocalGameClient(new ScriptedTransport(Table("attempt") with { RequestId = "local-sync" }));

        var (table, _) = await CampaignTableInstall.RunAsync(lifecycle, campaign, Attempt, requested, () => true);

        Assert.Null(table);
        Assert.True(lifecycle.IsCurrentEntry(newer));
    }

    [Fact]
    public async Task AClosedTableInstallsNothing()
    {
        EngineResponse playing = Table("shared-table");
        ClientGameLifecycle lifecycle = Playing(playing);
        var campaign = new LocalGameClient(new ScriptedTransport(Table("attempt") with { RequestId = "local-sync" }));

        var (table, error) = await CampaignTableInstall.RunAsync(lifecycle, campaign, Attempt, lifecycle.Observe(), () => false);

        Assert.Null(table);
        Assert.Equal("The table was closed.", error);
        Assert.Same(playing, lifecycle.CurrentGame);
    }

    [Fact]
    public async Task AValidatedCampaignReadReplacesTheCurrentTable()
    {
        EngineResponse attempt = Table("attempt");
        ClientGameLifecycle lifecycle = Playing(Table("shared-table"));
        var campaign = new LocalGameClient(new ScriptedTransport(attempt with { RequestId = "local-sync" }));

        var (table, error) = await CampaignTableInstall.RunAsync(lifecycle, campaign,
            new ClientSession(attempt.GameId, "attempt-owner"), lifecycle.Observe(), () => true);

        Assert.Null(error);
        Assert.Same(table, lifecycle.CurrentGame);
        Assert.Equal(attempt.GameId, lifecycle.CurrentGame!.GameId);
        lifecycle.Detach();
    }

    private static ClientGameLifecycle Playing(EngineResponse table)
    {
        var lifecycle = new ClientGameLifecycle();
        Assert.True(lifecycle.Enter(lifecycle.BeginEntry(), new LocalGameClient(new ScriptedTransport()),
            new ClientEntryResult(new ClientSession(table.GameId, "authority"), table, [], null)));
        return lifecycle;
    }

    private static EngineResponse Table(string gameId) =>
        Host().Exchange(EngineRequest.OpenGame("source", gameId, Specification())) with { Capability = null, Invitations = null };

    private sealed class HeldTransport : IEngineTransport
    {
        private readonly TaskCompletionSource<EngineResponse> reply = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Complete(EngineResponse response) => reply.SetResult(response);

        public ValueTask<EngineResponse> ExchangeAsync(EngineRequest request, CancellationToken cancellationToken = default) => new(reply.Task);
    }
}

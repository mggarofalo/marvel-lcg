using Marvel.Client;
using Marvel.Protocol;
using Xunit;

namespace Marvel.Godot.Tests;

/// <summary>Managed checks for opening a campaign table over the client lifecycle; no native UI claims.</summary>
public sealed class CampaignTableInstallTests : LocalGameClientTestBase
{
    [Fact]
    public async Task AFailedCampaignReadLeavesTheCurrentTableInstalled()
    {
        EngineResponse playing = Host().Exchange(EngineRequest.OpenGame("source", "shared-table", Specification()))
            with { Capability = null, Invitations = null };
        var lifecycle = new ClientGameLifecycle();
        Assert.True(lifecycle.Enter(lifecycle.BeginEntry(), new LocalGameClient(new ScriptedTransport()),
            new ClientEntryResult(new ClientSession(playing.GameId, "authority"), playing, [], null)));
        using var campaign = new LocalGameClient(new ScriptedTransport(new IOException("campaign service lost")));

        var (table, error) = await CampaignTableInstall.RunAsync(lifecycle, campaign, new ClientSession("attempt", "attempt-owner"), () => true);

        Assert.Null(table);
        Assert.NotNull(error);
        Assert.Same(playing, lifecycle.CurrentGame);
        Assert.True(lifecycle.CanSynchronize);
        Assert.False(lifecycle.EntryPending);
    }

    [Fact]
    public async Task ANewerEntryDuringTheCampaignReadWinsOverIt()
    {
        EngineResponse attempt = Host().Exchange(EngineRequest.OpenGame("source", "attempt", Specification()))
            with { Capability = null, Invitations = null };
        var lifecycle = new ClientGameLifecycle();
        var read = new HeldTransport();
        var campaign = new LocalGameClient(read);
        var opening = CampaignTableInstall.RunAsync(lifecycle, campaign, new ClientSession(attempt.GameId, "attempt-owner"), () => true);
        long newer = lifecycle.BeginEntry();
        read.Complete(attempt with { RequestId = "local-sync" });

        var (table, error) = await opening;

        Assert.Null(table);
        Assert.NotNull(error);
        Assert.Null(lifecycle.CurrentGame);
        Assert.True(lifecycle.IsCurrentEntry(newer));
    }

    [Fact]
    public async Task ADecisionInFlightOnTheCurrentTableWinsOverTheCampaignRead()
    {
        EngineResponse playing = Host().Exchange(EngineRequest.OpenGame("source", "shared-table", Specification()))
            with { Capability = null, Invitations = null };
        var lifecycle = new ClientGameLifecycle();
        var resolving = new HeldTransport();
        Assert.True(lifecycle.Enter(lifecycle.BeginEntry(), new LocalGameClient(resolving),
            new ClientEntryResult(new ClientSession(playing.GameId, "authority"), playing, [], null)));
        var read = new HeldTransport();
        var opening = CampaignTableInstall.RunAsync(lifecycle, new LocalGameClient(read), new ClientSession("attempt", "attempt-owner"), () => true);
        _ = lifecycle.ResolveAsync(0, Marvel.Rules.Play.Decision.Decline, TestContext.Current.CancellationToken);
        read.Complete(playing with { GameId = "attempt", RequestId = "local-sync" });

        var (table, _) = await opening;

        Assert.Null(table);
        Assert.Same(playing, lifecycle.CurrentGame);
    }

    [Fact]
    public async Task AValidatedCampaignReadReplacesTheCurrentTable()
    {
        EngineResponse attempt = Host().Exchange(EngineRequest.OpenGame("source", "attempt", Specification()))
            with { Capability = null, Invitations = null };
        var lifecycle = new ClientGameLifecycle();
        var campaign = new LocalGameClient(new ScriptedTransport(attempt with { RequestId = "local-sync" }));

        var (table, error) = await CampaignTableInstall.RunAsync(lifecycle, campaign, new ClientSession(attempt.GameId, "attempt-owner"), () => true);

        Assert.Null(error);
        Assert.Same(table, lifecycle.CurrentGame);
        Assert.Equal(attempt.GameId, lifecycle.CurrentGame!.GameId);
        lifecycle.Detach();
    }

    private sealed class HeldTransport : IEngineTransport
    {
        private readonly TaskCompletionSource<EngineResponse> reply = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Complete(EngineResponse response) => reply.SetResult(response);

        public ValueTask<EngineResponse> ExchangeAsync(EngineRequest request, CancellationToken cancellationToken = default) => new(reply.Task);
    }
}

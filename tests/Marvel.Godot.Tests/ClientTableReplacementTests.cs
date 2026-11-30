using Marvel.Protocol;
using Marvel.Rules.Play;
using Xunit;

namespace Marvel.Godot.Tests;

/// <summary>Managed lifecycle checks for replacing an observed table; no native UI claims.</summary>
public sealed class ClientTableReplacementTests : LocalGameClientTestBase
{
    [Fact]
    public void AnUnchangedObservedTableIsReplaced()
    {
        EngineResponse playing = Table("shared-table");
        EngineResponse replacement = Table("attempt");
        ClientGameLifecycle lifecycle = Playing(playing, new ScriptedTransport());
        ClientTableObservation observed = lifecycle.Observe();
        Assert.True(lifecycle.TryReplace(observed, new LocalGameClient(new ScriptedTransport()), Entry(replacement)));
        Assert.Same(replacement, lifecycle.CurrentGame);
        Assert.False(lifecycle.EntryPending);
    }

    [Fact]
    public void ANewerEntryOrDetachKeepsTheNewerState()
    {
        var lifecycle = new ClientGameLifecycle();
        ClientTableObservation observed = lifecycle.Observe();
        long newer = lifecycle.BeginEntry();
        Assert.False(lifecycle.TryReplace(observed, new LocalGameClient(new ScriptedTransport()), Entry(Table("attempt"))));
        Assert.True(lifecycle.IsCurrentEntry(newer));
        Assert.Null(lifecycle.CurrentGame);

        observed = lifecycle.Observe();
        lifecycle.Detach();
        Assert.False(lifecycle.TryReplace(observed, new LocalGameClient(new ScriptedTransport()), Entry(Table("attempt"))));
        Assert.Null(lifecycle.CurrentGame);
    }

    [Fact]
    public async Task ADecisionAcceptedSinceTheObservationKeepsTheTable()
    {
        EngineResponse playing = Table("shared-table");
        EngineResponse accepted = playing with { RequestId = "local-resolve", Revision = 1 };
        ClientGameLifecycle lifecycle = Playing(playing, new ScriptedTransport(accepted));
        ClientTableObservation observed = lifecycle.Observe();
        Assert.NotNull(await lifecycle.ResolveAsync(0, Decision.Decline, TestContext.Current.CancellationToken));
        Assert.True(lifecycle.CanSynchronize);
        Assert.False(lifecycle.TryReplace(observed, new LocalGameClient(new ScriptedTransport()), Entry(Table("attempt"))));
        Assert.Equal(1, lifecycle.CurrentGame!.Revision);
    }

    [Fact]
    public void ATableRequestInFlightKeepsTheTable()
    {
        EngineResponse playing = Table("shared-table");
        ClientGameLifecycle lifecycle = Playing(playing, new HeldTransport());
        ClientTableObservation observed = lifecycle.Observe();
        _ = lifecycle.ResolveAsync(0, Decision.Decline, TestContext.Current.CancellationToken);
        Assert.False(lifecycle.TryReplace(observed, new LocalGameClient(new ScriptedTransport()), Entry(Table("attempt"))));
        Assert.Same(playing, lifecycle.CurrentGame);
    }

    private static ClientGameLifecycle Playing(EngineResponse table, IEngineTransport transport)
    {
        var lifecycle = new ClientGameLifecycle();
        Assert.True(lifecycle.Enter(lifecycle.BeginEntry(), new LocalGameClient(transport), Entry(table)));
        return lifecycle;
    }

    private static EngineResponse Table(string gameId) =>
        Host().Exchange(EngineRequest.OpenGame("source", gameId, Specification())) with { Capability = null, Invitations = null };

    private static ClientEntryResult Entry(EngineResponse table) => new(new ClientSession(table.GameId, "authority"), table, [], null);

    private sealed class HeldTransport : IEngineTransport
    {
        public ValueTask<EngineResponse> ExchangeAsync(EngineRequest request, CancellationToken cancellationToken = default) =>
            new(new TaskCompletionSource<EngineResponse>().Task);
    }
}

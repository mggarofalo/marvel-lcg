using Marvel.Client;
using Marvel.Observability;
using Marvel.Transport;

namespace Marvel.Desktop;

/// <summary>
/// Owns every application-owned embedded host for one desktop process: it admits connections
/// while open, drains admitted work while closing, and has released every durable store once closed.
/// </summary>
/// <remarks>
/// The three states and their order are our choice; the rulebook is silent on process lifetime.
/// Open is the only state that admits a connection, and a lifetime never reopens.
/// </remarks>
internal sealed class DesktopHostLifetime(OperationalLog log) : IAsyncDisposable
{
    private readonly object gate = new();
    private readonly HashSet<QueuedInProcessTransport> hosts = [];
    private readonly DesktopPersistentHosts persistent = new();
    private DesktopHostState state = DesktopHostState.Open;
    private Task closed = Task.CompletedTask;

    internal DesktopHostState State
    {
        get { lock (gate) return state; }
    }

    internal LocalClientConnection Connect(string dataRoot, string? saveDirectory = null)
    {
        lock (gate)
        {
            if (state != DesktopHostState.Open) return Refuse("host_closing",
                "The local game is closing. Start it again to continue.");
            QueuedInProcessTransport transport;
            try
            {
                transport = new QueuedInProcessTransport(persistent.Get(dataRoot, log, saveDirectory));
            }
            catch (DesktopStorageException)
            {
                return Refuse("save_storage_unavailable",
                    "The local save storage could not be opened. Close another game using these saves, or check folder access. No alternate save location was used.");
            }
            catch (Exception)
            {
                return Refuse("content_unavailable", "The local game could not load its committed game content.");
            }
            hosts.Add(transport);
            _ = ReleaseAfterShutdownAsync(transport);
            return new LocalClientConnection(new LocalGameClient(transport, log), Error: null);
        }
    }

    /// <summary>
    /// Stops admission, awaits every admitted exchange, then releases the durable stores. Every call
    /// returns the same completion.
    /// </summary>
    internal Task ShutdownAsync()
    {
        lock (gate)
        {
            if (state != DesktopHostState.Open) return closed;
            state = DesktopHostState.Closing;
            Task drained = Task.WhenAll(hosts.Select(host => host.DisposeAsync().AsTask()));
            closed = CloseAsync(drained);
            return closed;
        }
    }

    public ValueTask DisposeAsync() => new(ShutdownAsync());

    private async Task CloseAsync(Task drained)
    {
        await drained.ConfigureAwait(false);
        lock (gate)
        {
            state = DesktopHostState.Closed;
            persistent.Dispose();
        }
    }

    private LocalClientConnection Refuse(string code, string message)
    {
        log.Write(OperationalEventIds.ServerStartFailed, "rejected", operation: "embedded_start", errorCode: code);
        return new LocalClientConnection(Client: null, new ClientStartupError(code, message));
    }

    private async Task ReleaseAfterShutdownAsync(QueuedInProcessTransport transport)
    {
        await transport.ShutdownCompletion.ConfigureAwait(false);
        lock (gate) hosts.Remove(transport);
    }
}

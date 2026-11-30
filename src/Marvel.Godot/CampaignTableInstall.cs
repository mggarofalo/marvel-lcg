using Marvel.Client;
using Marvel.Protocol;

namespace Marvel.Godot;

/// <summary>
/// Reads a campaign attempt's table and installs it through the ordinary validated lifecycle.
/// Takes ownership of the connection: an installed table keeps it, every other ending disposes
/// it. When the table can be opened is a client product choice; the tabletop rules do not
/// define it.
/// </summary>
internal static class CampaignTableInstall
{
    /// <summary>The installed table's view, or why none was installed.</summary>
    /// <param name="alive">Whether the window that will show the table still exists.</param>
    internal static async Task<(EngineResponse? Table, string? Error)> RunAsync(
        ClientGameLifecycle lifecycle, LocalGameClient client, ClientSession game, Func<bool> alive)
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(alive);
        long ticket = lifecycle.BeginEntry();
        ClientSynchronizationResult synchronized;
        try { synchronized = await client.SynchronizeAsync(game); }
        catch { client.Dispose(); throw; }
        if (!alive()) { client.Dispose(); return (null, "The table was closed."); }
        if (synchronized.Response is not { } response || synchronized.Error is not null)
        {
            client.Dispose();
            lifecycle.FinishEntry(ticket);
            return (null, synchronized.Error?.Message ?? "The campaign table could not be loaded.");
        }
        if (!lifecycle.Enter(ticket, client, new ClientEntryResult(game, response, [], null)))
        {
            client.Dispose();
            return (null, "The table changed while this game was loading.");
        }
        return (response, null);
    }
}

using Marvel.Client;
using Marvel.Protocol;

namespace Marvel.Godot;

/// <summary>
/// Reads a campaign attempt's table and installs it in place of the table observed when the
/// campaign request began, only once the read succeeds and nothing newer has happened.
/// Takes ownership of the connection: an installed table keeps it, every other ending disposes
/// it. When the table can be opened is a client product choice; the tabletop rules do not
/// define it.
/// </summary>
internal static class CampaignTableInstall
{
    /// <summary>The installed table's view, or why none was installed.</summary>
    /// <param name="observed">The table displayed when the campaign request began.</param>
    /// <param name="alive">Whether the window that will show the table still exists.</param>
    internal static async Task<(EngineResponse? Table, string? Error)> RunAsync(ClientGameLifecycle lifecycle,
        LocalGameClient client, ClientSession game, ClientTableObservation observed, Func<bool> alive)
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(alive);
        ClientSynchronizationResult synchronized;
        try { synchronized = await client.SynchronizeAsync(game); }
        catch { client.Dispose(); throw; }
        string? refusal = !alive() ? "The table was closed."
            : synchronized.Response is null || synchronized.Error is not null
                ? synchronized.Error?.Message ?? "The campaign table could not be loaded."
            : !lifecycle.TryReplace(observed, client, new ClientEntryResult(game, synchronized.Response, [], null))
                ? "The table changed while this campaign game was loading."
            : null;
        if (refusal is null) return (synchronized.Response, null);
        client.Dispose();
        return (null, refusal);
    }
}

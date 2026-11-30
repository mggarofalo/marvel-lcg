using Marvel.Protocol;

using static Marvel.Server.EngineHostLifecycle;

namespace Marvel.Server;

/// <summary>Owns the answers for tables whose live state may disagree with their save.</summary>
/// <remarks>
/// Server choice, after the campaign host: a commit that may have reached disk
/// freezes the table it addressed instead of claiming a rollback, and only a
/// restart, which reads the generation the manifest names, makes it live again.
/// The rulebook is silent on storage. Every answer uses the commit-uncertain
/// disposition, so a client keeps its capability and any retained entry claim
/// and synchronizes again after the restart, when both work once more.
/// </remarks>
internal static class EngineHostRecovery
{
    internal const string Code = EngineErrorCodes.SessionRecoveryRequired;

    /// <summary>The refusal for a request to a frozen table or entry claim, if it addresses one.</summary>
    internal static EngineResponse? Refusal(this EngineHost host, EngineRequest request, HostedSession? addressed)
    {
        bool heldEntry = request.Operation is EngineProtocol.Open or EngineProtocol.Attach
            && EntryReceipts.Valid(request.Entry)
            && host.authority.Held.RequiresRecovery(request.Entry!);
        return heldEntry || addressed is { RequiresRecovery: true } ? Frozen(request) : null;
    }

    /// <summary>Freezes what an uncertain commit addressed and reports that it may have committed.</summary>
    internal static EngineResponse Uncertain(this EngineHost host, EngineRequest request, HostedSession? addressed)
    {
        if (addressed is not null) addressed.RequireRecovery();
        else if (EntryReceipts.Valid(request.Entry)) host.authority.Held.RequireRecovery(request.Entry!);
        return Failed(request, Code,
            "the change may have been saved; restart the server to establish which state is durable",
            EngineFailureDisposition.CommitUncertain);
    }

    /// <summary>The answer to every request while a table waits for a restart.</summary>
    internal static EngineResponse Frozen(EngineRequest request) => Failed(request, Code,
        "this table must be restored from its save; restart the server before continuing",
        EngineFailureDisposition.CommitUncertain);
}

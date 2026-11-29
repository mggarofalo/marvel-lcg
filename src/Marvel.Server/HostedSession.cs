using Marvel.Rules.Play;
using Marvel.Session;

namespace Marvel.Server;

/// <summary>A live game and the durable trace that reconstructs it.</summary>
/// <remarks>
/// The session owns its lifecycle. Each transition below is the only way to
/// change the game, save, history and checkpoint, and none is available once
/// the session requires recovery.
/// </remarks>
internal sealed class HostedSession(string gameId, Game game, SessionSave save)
{
    // A cache of the verified construction game for `Save`; see `ReplayCheckpoint`.
    private ReplayCheckpoint? checkpoint;

    public object Gate { get; } = new();

    public string GameId { get; } = gameId;

    public HostedSessionState State { get; private set; } = HostedSessionState.Live;

    public bool RequiresRecovery => State == HostedSessionState.RecoveryRequired;

    public Game Game { get; private set; } = game;

    public SessionSave Save { get; private set; } = save;

    /// <summary>The inspected history of <see cref="Save"/>, once a read has needed it.</summary>
    public IReadOnlyList<HistoryUnitInspection>? History { get; private set; }

    public long Revision => Save.Revision;

    /// <summary>Publishes a verified game and the save the store just committed for it.</summary>
    public void Publish(
        Game candidate,
        SessionSave proposed,
        IReadOnlyList<HistoryUnitInspection> history,
        ReplayCheckpoint? next = null)
    {
        RequireLive();
        History = history;
        Game = candidate;
        Save = proposed;
        checkpoint = next;
    }

    /// <summary>Publishes a committed save whose game and history are unchanged.</summary>
    public void Publish(SessionSave proposed)
    {
        RequireLive();
        Save = proposed;
    }

    /// <summary>Keeps the inspected history of the current save for later reads.</summary>
    public IReadOnlyList<HistoryUnitInspection> RememberHistory(
        Func<SessionSave, IReadOnlyList<HistoryUnitInspection>> inspect) =>
        History ??= inspect(Save);

    /// <summary>Removes the checkpoint so that only one decision constructs on it.</summary>
    public ReplayCheckpoint? TakeCheckpoint()
    {
        ReplayCheckpoint? taken = checkpoint;
        checkpoint = null;
        return taken;
    }

    /// <summary>Replaces a live game that a failed decision left unverified.</summary>
    public void Recover(Game verified)
    {
        RequireLive();
        Game = verified;
    }

    /// <summary>Stops every further read and change until a restart restores the session from disk.</summary>
    public void RequireRecovery()
    {
        State = HostedSessionState.RecoveryRequired;
        checkpoint = null;
    }

    private void RequireLive()
    {
        if (RequiresRecovery)
        {
            throw new InvalidOperationException("a session that requires recovery cannot change");
        }
    }
}

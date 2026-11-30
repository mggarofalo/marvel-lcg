using Marvel.Protocol;
using Marvel.Rules.Play;
using Marvel.View;

namespace Marvel.Client;

/// <summary>Copy and input policy for one current table state.</summary>
public sealed record GameProgressPresentation(
    GameProgressKind Kind,
    string Title,
    string Description,
    string Status,
    bool LocksDecisions,
    ClientStartupError? OperationalLock = null)
{
    /// <summary>Describes one complete authoritative response.</summary>
    public static GameProgressPresentation FromResponse(EngineResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(response.World);
        return response.World.Outcome switch
        {
            Outcome.Unfinished when response.Prompt is null => new(
                GameProgressKind.WaitingForOtherPlayer,
                "Waiting for another player.",
                string.Empty,
                "GAME IN PROGRESS  ·  WAITING FOR ANOTHER PLAYER",
                LocksDecisions: true),
            Outcome.Unfinished => new(
                GameProgressKind.AwaitingDecision,
                "Your move.",
                string.Empty,
                "READY FOR YOUR CHOICE",
                LocksDecisions: false),
            Outcome.PlayersWin => new(
                GameProgressKind.PlayersWin,
                "Victory.",
                "The players defeated the final villain stage.",
                "GAME COMPLETE  ·  PLAYERS WIN",
                LocksDecisions: true),
            Outcome.VillainWins => new(
                GameProgressKind.VillainWins,
                "Defeat.",
                "The villain completed the final main scheme.",
                "GAME COMPLETE  ·  VILLAIN WINS",
                LocksDecisions: true),
            Outcome.PlayersLose => new(
                GameProgressKind.PlayersLose,
                "Defeat.",
                OutcomeDescription.Result(response.World.Outcome, response.World.LossReason),
                "GAME COMPLETE  ·  PLAYERS LOSE",
                LocksDecisions: true),
            _ => throw new ArgumentOutOfRangeException(
                nameof(response), response.World.Outcome, "unknown game outcome"),
        };
    }

    /// <summary>Applies a read-only snapshot without clearing an operator lock.</summary>
    public static GameProgressPresentation FromSynchronization(
        EngineResponse response,
        GameProgressPresentation? prior) =>
        prior?.OperationalLock is { } blocked
            ? Recovered(response, blocked)
            : FromResponse(response);

    /// <summary>Explains replacement of a local draft after an explicit table refresh.</summary>
    public static GameProgressPresentation Refreshed(EngineResponse response, bool draftCleared)
    {
        GameProgressPresentation current = FromResponse(response);
        string explanation = draftCleared
            ? "Uncommitted choices were cleared. Compose again from the current offers. Accepted actions remain in play."
            : "Showing the latest received table.";
        if (response.World!.Outcome != Outcome.Unfinished)
            return current with { Description = Sentences(current.Description, explanation) };
        return current with
        {
            Kind = GameProgressKind.Recovered,
            Title = "Table refreshed.",
            Description = explanation,
        };
    }

    /// <summary>Shows that one mutation is in flight and cannot be repeated.</summary>
    public static GameProgressPresentation Resolving() => new(
        GameProgressKind.Resolving,
        "Resolving decision…",
        "The engine is committing the selected action.",
        "DECISION SENT  ·  WAITING FOR THE AUTHORITATIVE TABLE",
        LocksDecisions: true);

    /// <summary>Distinguishes undo verification from committing a new game action.</summary>
    public static GameProgressPresentation Undoing() => Resolving() with
    {
        Title = "Undoing action…",
        Description = "The engine is verifying the requested history boundary.",
        Status = "UNDO SENT  ·  VERIFYING HISTORY",
    };

    /// <summary>Locks decisions while the current authoritative table is requested.</summary>
    public static GameProgressPresentation Synchronizing() => new(
        GameProgressKind.Synchronizing,
        "Synchronizing table…",
        "The client is requesting the current authoritative table.",
        "SYNCHRONIZING  ·  WAITING FOR THE AUTHORITATIVE TABLE",
        LocksDecisions: true);

    /// <summary>Unlocks a preserved draft when the mutation was never sent.</summary>
    public static GameProgressPresentation DecisionNotSent(ClientStartupError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new(
            GameProgressKind.DecisionNotSent,
            "Decision not sent.",
            error.Message + " Your selection is preserved and is safe to retry.",
            $"NOT SENT  ·  RETRY SAFE  ·  {error.Code.ToUpperInvariant()}",
            LocksDecisions: false);
    }

    /// <summary>A proven not-sent undo leaves the displayed history boundary intact.</summary>
    public static GameProgressPresentation UndoNotSent(ClientStartupError error) => DecisionNotSent(error) with
    {
        Title = "Undo not sent.",
        Description = error.Message + " The history change was not sent. The current table remains in place. You may retry Undo.",
        Status = $"UNDO NOT SENT  ·  RETRY SAFE  ·  {error.Code.ToUpperInvariant()}",
    };

    /// <summary>Preserves the prior input policy after a read-only sync failure.</summary>
    public static GameProgressPresentation SynchronizationUnavailable(
        ClientStartupError error,
        bool locksDecisions,
        ClientStartupError? operationalLock = null)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (operationalLock is not null)
        {
            return Unavailable(operationalLock) with
            {
                Description = operationalLock.Message + " " + error.Message
                    + " The last authoritative table remains displayed.",
            };
        }

        if (error.Code == EngineErrorCodes.UnsupportedVersion || IsStorageFailure(error.Code))
        {
            return Unavailable(error);
        }

        return new(
            GameProgressKind.SynchronizationUnavailable,
            "Table not synchronized.",
            error.Message + " The last authoritative table remains displayed.",
            $"SYNC READ FAILED  ·  {error.Code.ToUpperInvariant()}",
            locksDecisions);
    }

    /// <summary>Locks a rejected decision until its current table can be read.</summary>
    public static GameProgressPresentation DecisionRejected(ClientStartupError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (IsStorageFailure(error.Code))
        {
            return Unavailable(error) with
            {
                Description = error.Message
                    + " Input remains locked while the last displayed table is preserved.",
            };
        }

        return new(
            GameProgressKind.DecisionRejected,
            "Decision rejected.",
            error.Message + " Synchronize the current table before taking another action.",
            $"DECISION REJECTED  ·  SYNCHRONIZATION REQUIRED  ·  {error.Code.ToUpperInvariant()}",
            LocksDecisions: true);
    }

    /// <summary>Preserves an authoritative recovered table while explaining its error.</summary>
    public static GameProgressPresentation Recovered(
        EngineResponse response,
        ClientStartupError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (IsStorageFailure(error.Code))
        {
            return Unavailable(error) with
            {
                Description = error.Message
                    + " The last authoritative table was recovered, but input remains locked.",
                OperationalLock = error,
            };
        }

        GameProgressPresentation current = FromResponse(response);
        return current.Kind switch
        {
            GameProgressKind.AwaitingDecision => new GameProgressPresentation(
                GameProgressKind.Recovered,
                "Table recovered.",
                error.Message,
                $"CURRENT DECISION RESTORED  ·  {error.Code.ToUpperInvariant()}",
                LocksDecisions: false),
            GameProgressKind.WaitingForOtherPlayer => current with
            {
                Description = Sentences(current.Description, "The table was recovered after: " + error.Message),
            },
            _ => current with
            {
                Description = Sentences(current.Description, "The final table was recovered after: " + error.Message),
            },
        };
    }

    /// <summary>Locks a table whose sent mutation could not be reconciled.</summary>
    public static GameProgressPresentation Unconfirmed(ClientStartupError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new(
            GameProgressKind.Unconfirmed,
            "Table unconfirmed.",
            error.Message + " Restart or reconnect before taking another action.",
            $"MUTATION NOT REPEATED  ·  {error.Code.ToUpperInvariant()}",
            LocksDecisions: true);
    }

    /// <summary>Shows a setup or product failure rather than a gameplay ending.</summary>
    public static GameProgressPresentation Unavailable(ClientStartupError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        // These are product-operational states chosen by this project. They
        // describe evidence in the wire response, never inferred game state.
        return error.Code switch
        {
            ClientErrorCodes.TransportUnavailable => new(
                GameProgressKind.ServiceUnavailable,
                "Game service unavailable.",
                error.Message,
                "SERVICE UNAVAILABLE  ·  RECONNECT WHEN THE SERVER IS READY",
                LocksDecisions: true),
            EngineErrorCodes.UnsupportedVersion => new(
                GameProgressKind.VersionMismatch,
                "Client and server versions do not match.",
                error.Message,
                "VERSION MISMATCH  ·  UPDATE THE CLIENT OR SERVER",
                LocksDecisions: true),
            EngineErrorCodes.SaveIncompatible => new(
                GameProgressKind.SessionUnavailable,
                "Saved game cannot be loaded.",
                error.Message,
                "SAVE INCOMPATIBLE  ·  START A NEW GAME",
                LocksDecisions: true),
            ClientErrorCodes.SessionUnavailable or EngineErrorCodes.SessionNotFound or ClientErrorCodes.InvitationUnavailable => new(
                GameProgressKind.SessionUnavailable,
                "Session or invitation unavailable.",
                error.Message,
                "SESSION UNAVAILABLE  ·  RETURN TO JOIN",
                LocksDecisions: true),
            _ when IsStorageFailure(error.Code) => new(
                    GameProgressKind.StorageFailure,
                "Server storage unavailable.",
                error.Message,
                "STORAGE FAILURE  ·  OPERATOR ACTION REQUIRED",
                    LocksDecisions: true,
                    OperationalLock: error),
            _ => new(
                GameProgressKind.Unavailable,
                "Game unavailable.",
                error.Message,
                $"PRODUCT ERROR  ·  {error.Code.ToUpperInvariant()}",
                LocksDecisions: true),
        };
    }

    // A current table needs no words, so an ordinary state's description is empty.
    private static string Sentences(string first, string second) =>
        first.Length == 0 ? second : first + " " + second;

    // Of the storage outcomes the service reports, only a failed save reaches a client;
    // an uncertain commit arrives as a disposition and presents as an unconfirmed table.
    private static bool IsStorageFailure(string code) => code == EngineErrorCodes.SaveFailed;

    internal static string Humanize(string value)
    {
        var result = new System.Text.StringBuilder(value.Length + 8);
        for (int index = 0; index < value.Length; index++)
        {
            char current = value[index];
            if (index > 0 && (current == '_'
                || char.IsUpper(current) && char.IsLower(value[index - 1])))
            {
                result.Append(' ');
            }

            if (current != '_')
            {
                result.Append(current);
            }
        }
        return result.ToString();
    }
}

using Marvel.Observability;
using Marvel.Protocol;
using Marvel.Content.Setup;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Session;
using Marvel.View;
using System.Diagnostics;
using System.Security.Cryptography;

using static Marvel.Server.EngineHostResolution;
using static Marvel.Server.EngineHostHistory;
using static Marvel.Server.EngineHostLifecycle;

namespace Marvel.Server;

/// <summary>Owns lifecycle operations for an engine host.</summary>
internal static class EngineHostLifecycle
{
    internal static EngineResponse Close(this EngineHost host, EngineRequest request, RequestExecution execution)
    {
        if (!ValidCloseRequest(request))
        {
            return Failed(
                request, "invalid_request",
                "close requires an expected revision and does not accept game or decision");
        }

        if (!host.authority.TrySession(request, out string capability, out var access))
        {
            return Failed(request, EngineErrorCodes.SessionNotFound, "the session capability is not valid");
        }

        if (request.ExpectedRevision != access.Session.Revision)
        {
            return StaleClose(request);
        }

        if (access.Owner)
        {
            SessionSave retired = access.Session.Save with
            {
                Compatibility = host.CompatibilityOf(access.Session.Save.Setup),
                Session = access.Session.Save.Session.Retire(),
            };
            List<StoredAuthority> authorities = host.authority.Seats(access.Session).Retire()
                .Stored(access.Session.Game.State.Players);
            execution.ObservePersistence(() =>
                host.store.Commit(new StoredSession(retired, authorities)));
            host.authority.Remove(access.Session);
            execution.MarkSessionRetired();
        }
        else
        {
            TableSeats seats = host.authority.Seats(access.Session)
                .Leave(SessionAuthorityRegistry.Verifier(capability));
            SessionSave stamped = host.Stamp(access.Session.Save);
            execution.ObservePersistence(() => host.store.Commit(
                new StoredSession(stamped, seats.Stored(access.Session.Game.State.Players))));
            access.Session.Publish(stamped);
            host.authority.Publish(access.Session, seats);
        }

        return AuthorizedSessionProjector.Succeeded(request);
    }

    /// <summary>Whether a close carries only its authority and the revision it was composed for.</summary>
    internal static bool ValidCloseRequest(EngineRequest request) => EngineOperations.Admits(request);

    internal static EngineResponse StaleClose(EngineRequest request) => Failed(
        request, "stale_close", "the close was composed for an earlier table revision");

    internal static void Restore(this EngineHost host)
    {
        foreach (SessionLoadResult candidate in host.store.LoadForRestore())
        {
            if (candidate.Session is not StoredSession stored)
            {
                LogUnreadable(host, candidate);
                continue;
            }

            if (stored.Save.Session.Lifecycle == SessionLifecycle.Active) RestoreCandidate(host, candidate, stored);
            else host.authority.Held.Retire(stored.Authorities);
        }
    }

    private static void LogUnreadable(EngineHost host, SessionLoadResult candidate)
    {
        if (candidate.Refused is { } refused)
            host.refused.Refuse(refused.GameId, refused.Authorities, refused.Category);
        host.log.Write(OperationalEventIds.SessionRestoreFailed, "rejected",
            gameId: candidate.StorageId, saveGeneration: candidate.Generation,
            stage: candidate.Refused is null ? "quarantine" : "refused",
            errorCode: candidate.ErrorCode ?? "restore_failed");
    }

    private static void RestoreCandidate(
        EngineHost host, SessionLoadResult candidate, StoredSession stored)
    {
        var attempt = new SessionRestoreAttempt(host, candidate.Generation, stored);
        attempt.Restore();
    }

    internal static SessionSave Stamp(this EngineHost host, SessionSave save) => save with
    {
        Compatibility = host.CompatibilityOf(save.Setup),
    };

    internal static ReplayOpenedGame ReplayOpen(this EngineHost host, SessionSetup setup)
    {
        OpenedGame opened = host.factory.Create(new GameSpecification(
            setup.Scenario, setup.Heroes, setup.ModularSets, setup.Seed, setup.PlayerDecks, setup.Campaign));
        return new ReplayOpenedGame(opened.Game, opened.SetupEvents);
    }

    internal static string NewStorageId() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

    internal static SessionSetup ToSessionSetup(GameSpecification setup) =>
        new(setup.Scenario, [.. setup.Heroes],
            setup.ModularSets is null ? null : [.. setup.ModularSets], setup.Seed,
            setup.PlayerDecks is null ? null : [.. setup.PlayerDecks], setup.Campaign);

    internal static SessionSave Append(
        SessionSave save,
        JournalStep step,
        bool startsUnit,
        bool completesUnit,
        JournalUnitRole role,
        int actor,
        int active,
        int round,
        string phase,
        Prompt? currentPrompt,
        IReadOnlyList<InformationExposure> exposures)
    {
        var units = save.Units.Take(save.Cursor).Select(unit => unit with
        {
            Decisions = [.. unit.Decisions],
        }).ToList();
        if (startsUnit)
        {
            units.Add(new JournalUnit(
                role,
                Status(completesUnit),
                actor,
                active,
                round,
                phase,
                [step],
                exposures));
        }
        else
        {
            if (units.Count == 0 || units[^1].IsComplete)
            {
                throw new ReplayDivergenceException(
                    "a dependent decision has no open history unit");
            }

            JournalUnit open = units[^1];
            units[^1] = open with
            {
                Status = Status(completesUnit),
                Decisions = [.. open.Decisions, step],
                Exposures = InformationFrontier.Merge(open.Exposures, exposures),
            };
        }

        if (currentPrompt is null)
        {
            units[^1] = units[^1] with { Role = JournalUnitRole.Terminal, Status = JournalUnitStatus.Complete };
        }

        return save with
        {
            Revision = save.Revision + 1,
            Cursor = units.Count,
            EditFrontier = exposures.Count > 0 ? units.Count : save.EditFrontier,
            CurrentPrompt = currentPrompt is null ? null : PromptRecord.From(currentPrompt),
            Units = units,
        };
    }

    private static JournalUnitStatus Status(bool complete) =>
        complete ? JournalUnitStatus.Complete : JournalUnitStatus.Open;

    // A save names the sources its own game uses, so that a source the game never touched
    // cannot refuse it later. The choice is the engine's.
    internal static SessionCompatibility CompatibilityOf(this EngineHost host, SessionSetup setup) =>
        host.factory is IDurableGameFactory durable ? durable.CompatibilityOf([setup]) : host.compatibility;

    internal static SessionCompatibility TestCompatibility() => new(
        Application: "test",
        ReplayContract: EngineBuildIdentity.ReplayContract,
        RngContract: "mt19937-iso-cxx",
        StateDigest: EngineBuildIdentity.StateDigest,
        Content:
        [
            new(ContentSourceIdentity.Shipped, new string('0', 64), new string('0', 64), new string('0', 64)),
        ]);

    internal static EngineResponse Failed(
        EngineRequest request, string code, string message) =>
        Failed(request, code, message,
            code is EngineErrorCodes.SessionNotFound or RefusedSaves.Code ? EngineFailureDisposition.SessionUnavailable
                : EngineFailureDisposition.Rejected);

    internal static EngineResponse Failed(
        EngineRequest request, string code, string message, EngineFailureDisposition disposition) =>
        new(
            EngineProtocol.Version,
            Bounded(request.RequestId, EngineProtocol.MaximumIdentifierLength),
            Bounded(request.GameId, EngineProtocol.MaximumIdentifierLength),
            Capability: null,
            Prompt: null,
            Events: [],
            World: null,
            Error: new EngineError(
                Bounded(code, EngineProtocol.MaximumIdentifierLength),
                Bounded(message, EngineProtocol.MaximumErrorLength),
                disposition));

    internal static string Bounded(string? value, int maximum) => value switch
    {
        null => string.Empty,
        { Length: var length } when length <= maximum => value,
        _ => value[..maximum],
    };

}

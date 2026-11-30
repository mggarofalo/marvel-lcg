using System.Text.Json;
using System.Text.Json.Serialization;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;

namespace Marvel.Session;

using static Marvel.Session.SessionReplay;

internal static class SessionReplayVerification
{

    internal static SessionReplay.ReplayResult Replay(
        SessionSave save,
        int unitCount,
        Func<SessionSetup, ReplayOpenedGame> open,
        bool requireExposures,
        ActiveHistory? history = null)
    {
        ReplayOpenedGame opened = open(save.Setup);
        Game game = opened.Game;
        RequireInitialReplay(save.Initial, opened, game);
        var derived = new List<IReadOnlyList<InformationExposure>>(unitCount);
        for (int unitIndex = 0; unitIndex < unitCount; unitIndex++)
        {
            derived.Add(ReplayUnit(
                save.Units[unitIndex], unitIndex, game, requireExposures, history));
        }

        RequireReplayFrontier(save, unitCount, requireExposures);
        return new SessionReplay.ReplayResult(game, derived);
    }

    internal static void RequireInitialReplay(
        InitialRecord initial,
        ReplayOpenedGame opened,
        Game game)
    {
        JournalReplay.RequireEvents(initial.Events, opened.SetupEvents, "initial events");
        JournalReplay.RequireRng(
            initial.RngWords,
            game.State.Random.Generator.WordsConsumed,
            "initial RNG");
        JournalReplay.RequireFingerprint(
            initial.StateDigest,
            game.State.Digest().Canonical(),
            "initial state");
    }

    internal static IReadOnlyList<InformationExposure> ReplayUnit(
        JournalUnit unit,
        int unitIndex,
        Game game,
        bool requireExposures,
        ActiveHistory? history)
    {
        RequireUnitPosition(unit, unitIndex, game);
        ReplayHistory? inspection = history is null ? null : new ReplayHistory();
        IReadOnlyList<InformationExposure> exposures = [];
        JournalUnitRole? derivedRole = null;
        for (int decisionIndex = 0; decisionIndex < unit.Decisions.Count; decisionIndex++)
        {
            _ = ReplayUnitDecision(
                unit,
                unitIndex,
                decisionIndex,
                game,
                inspection,
                ref derivedRole,
                ref exposures);
        }

        RequireUnitBoundary(unit, unitIndex, game, derivedRole);
        history?.Record(inspection!, unit, unitIndex);
        RequireReplayExposures(requireExposures, unit, unitIndex, exposures);
        return exposures;
    }

    internal static Prompt ReplayUnitDecision(
        JournalUnit unit,
        int unitIndex,
        int decisionIndex,
        Game game,
        ReplayHistory? inspection,
        ref JournalUnitRole? derivedRole,
        ref IReadOnlyList<InformationExposure> exposures)
    {
        RequireReplayContinuation(game, unitIndex, decisionIndex);
        JournalStep step = unit.Decisions[decisionIndex];
        Prompt prompt = game.Pending ?? throw new ReplayDivergenceException(
            $"unit {unitIndex} decision {decisionIndex} has no prompt");
        string context = $"unit {unitIndex} decision {decisionIndex}";
        JournalReplay.RequirePrompt(step.Prompt, prompt, $"{context} prompt");
        Decision decision = step.Decision.Resolve(prompt);
        ObserveReplayRoot(inspection, unit, step, decisionIndex, game, prompt, decision);
        ObserveReplayResources(inspection, step, decision, game);
        if (decisionIndex == 0)
            derivedRole = DeriveReplayRole(unit, step, unitIndex, game, prompt, decision);
        SessionReplay.ReplayDecision resolved = ResolveReplayDecision(
            step, decision, context, game, exposures);
        exposures = resolved.Exposures;
        ObserveReplayEvents(inspection, resolved.Events);
        return prompt;
    }

    internal static void ObserveReplayRoot(
        ReplayHistory? inspection,
        JournalUnit unit,
        JournalStep step,
        int decisionIndex,
        Game game,
        Prompt prompt,
        Decision decision)
    {
        if (decisionIndex == 0)
        {
            inspection?.ObserveRoot(step.Decision.Actor, game, prompt, decision);
        }
    }

    private static JournalUnitRole DeriveReplayRole(
        JournalUnit unit,
        JournalStep step,
        int unitIndex,
        Game game,
        Prompt prompt,
        Decision decision)
    {
        RequireRootMetadata(unit, step, unitIndex);
        return UnitRole(game, prompt, decision);
    }

    internal static void ObserveReplayResources(
        ReplayHistory? inspection,
        JournalStep step,
        Decision decision,
        Game game) =>
        inspection?.ObserveResources(step.Decision.Actor, decision, game);

    internal static void ObserveReplayEvents(
        ReplayHistory? inspection,
        IReadOnlyList<GameEvent> events) =>
        inspection?.ObserveEvents(events);

    internal static void RequireReplayExposures(
        bool requireExposures,
        JournalUnit unit,
        int unitIndex,
        IReadOnlyList<InformationExposure> exposures)
    {
        if (requireExposures)
        {
            RequireExposures(unit.Exposures, exposures, $"unit {unitIndex} exposure");
        }
    }

    internal static void RequireUnitPosition(JournalUnit unit, int unitIndex, Game game)
    {
        if (unit.Decisions is null or { Count: 0 }
            || unit.ActiveSeat != game.Active
            || unit.Round != game.Round
            || !string.Equals(unit.Phase, game.Phase.ToString(), StringComparison.Ordinal))
        {
            throw new ReplayDivergenceException(
                $"unit {unitIndex} engine position diverged");
        }
    }

    internal static void RequireReplayContinuation(Game game, int unitIndex, int decisionIndex)
    {
        if (decisionIndex > 0 && (game.Pending is null || game.IsRootPrompt))
        {
            throw new ReplayDivergenceException($"unit {unitIndex} crossed a root boundary");
        }
    }

    internal static void RequireRootMetadata(JournalUnit unit, JournalStep step, int unitIndex)
    {
        if (unit.InitiatingSeat != step.Decision.Actor)
        {
            throw new ReplayDivergenceException(
                $"unit {unitIndex} root metadata diverged");
        }
    }

    internal static SessionReplay.ReplayDecision ResolveReplayDecision(
        JournalStep step,
        Decision decision,
        string context,
        Game game,
        IReadOnlyList<InformationExposure> exposures)
    {
        long rngBefore = game.State.Random.Generator.WordsConsumed;
        var resolved = game.Resolve(decision);
        JournalReplay.RequireEvents(step.Events, resolved.Events, $"{context} events");
        JournalReplay.RequireRng(
            step.RngWords,
            game.State.Random.Generator.WordsConsumed,
            $"{context} RNG");
        JournalReplay.RequireFingerprint(
            step.StateFingerprint, Fingerprint(game), $"{context} state");
        if (!Equals(step.Result, Result(game)))
        {
            throw new ReplayDivergenceException($"{context} result diverged");
        }

        IReadOnlyList<InformationExposure> merged = InformationFrontier.Merge(
            exposures,
            InformationFrontier.Classify(
                game.State.Players,
                rngBefore,
                game.State.Random.Generator.WordsConsumed,
                resolved.Information,
                resolved.Events,
                game.Pending));
        return new SessionReplay.ReplayDecision(resolved.Events, merged);
    }

    internal static void RequireUnitBoundary(
        JournalUnit unit,
        int unitIndex,
        Game game,
        JournalUnitRole? derivedRole)
    {
        bool reachedBoundary = game.Pending is null || game.IsRootPrompt;
        if (unit.IsComplete != reachedBoundary)
        {
            throw new ReplayDivergenceException(
                $"unit {unitIndex} completion status diverged");
        }

        JournalUnitRole expectedRole = ReplayedRole(game, derivedRole, unitIndex);
        if (unit.Role != expectedRole)
        {
            throw new ReplayDivergenceException($"unit {unitIndex} role diverged");
        }
    }

    internal static JournalUnitRole ReplayedRole(Game game, JournalUnitRole? role, int unitIndex) =>
        game.Pending is null
            ? JournalUnitRole.Terminal
            : role ?? throw new ReplayDivergenceException(
                $"unit {unitIndex} has no root decision");

    internal static void RequireReplayFrontier(
        SessionSave save,
        int unitCount,
        bool requireExposures)
    {
        if (!requireExposures || unitCount != save.Units.Count)
        {
            return;
        }

        int frontier = save.Units
            .Select((unit, index) => unit.Exposures.Count > 0 ? index + 1 : 0)
            .DefaultIfEmpty(0)
            .Max();
        if (frontier != save.EditFrontier)
        {
            throw new ReplayDivergenceException("information frontier diverged");
        }
    }
}

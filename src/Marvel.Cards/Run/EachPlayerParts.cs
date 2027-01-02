using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Hands an each-player effect on from one player's finished part to the next.</summary>
internal static class EachPlayerParts
{
    /// <summary>End a resumed player's part that another player's part follows.</summary>
    internal static void Finish(
        AbilityResolutionExecution execution, AbilityResolutionState cast, Card source, EachPlayerFrame part)
    {
        // A power inside a part returns to the part's own text before the part ends, so neither
        // holds here; reaching this with one would mean an unfinished part is being handed on.
        if (cast.Suspended || cast.PowerExecution is not null)
            throw new RulesNotImplementedException(
                $"'{source.FaceId}' ends one player's part of an each-player effect while suspended or inside a power");
        execution.DiscardEvent(source, cast);
        ScheduleNext(cast, part);
        cast.CompleteResolution();
    }

    /// <summary>Schedule the next player's frame and leave the ability waiting for it.</summary>
    /// <remarks>
    /// <c>rr:each-player</c>: the players resolve the effect "one at a time", so the next
    /// player's frame is scheduled only when this player's part has finished. It starts from
    /// what the ability held when the loop began, plus every activation the ability has made so
    /// far (<see cref="AbilityActivationReceipts.Carry"/>). A keyword the card gained during
    /// this reveal is the card's, not one player's (<c>rr:keywords.1</c>), so it reaches the
    /// next part too.
    /// </remarks>
    internal static void ScheduleNext(AbilityResolutionState cast, EachPlayerFrame part)
    {
        var start = part.Start
            ?? throw new InvalidOperationException("an each-player part has no starting state");
        var next = start with
        {
            Memory = start.Memory with
            {
                SurgeGained = cast.GainedKeywords.Contains("surge"),
                Results = AbilityActivationReceipts.Carry(start.Memory.Results, cast.Results),
            },
        };
        EachPlayerEffects.ScheduleNext(cast.World, AbilityContinuations.Step(
            next, AbilityContinuationStage.ResolvePlayer, cast.World.Agenda.Current?.Round ?? 0),
            part.Remaining);
        cast.Suspend();
    }
}

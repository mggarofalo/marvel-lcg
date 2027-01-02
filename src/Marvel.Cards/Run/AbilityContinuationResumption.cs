using Marvel.Cards.Dsl;
using Marvel.Rules.State;
using Marvel.Rules.Play;
using static Marvel.Cards.Run.AbilityContinuationFrames;

namespace Marvel.Cards.Run;

/// <summary>Consumes continuation markers before resuming one authored node.</summary>
internal static class AbilityContinuationResumption
{
    /// <summary>
    /// Consumes the resumption reason before executing a node that may suspend again.
    /// </summary>
    internal static AbilityContinuationTransition Begin(
        AbilityProgram program, Card source, PhaseStep step)
    {
        var decoded = Decode(program, source, step, null);
        var state = decoded.State;
        if (state.Reason == AbilityResumeReason.PowerAftermath)
            return new ResumeComplete(state with { Reason = AbilityResumeReason.Choice });
        if (Resumed(decoded, state) is { } resumed) return resumed;
        if (state.Reason == AbilityResumeReason.CostProcedure)
            return new RestartAfterPaidCost(decoded.Ability, state with
            { Reason = AbilityResumeReason.Choice });
        long made = state.Memory.Results.GetValueOrDefault(AbilityActivationReceipts.LatestMade);
        if (state.Reason == AbilityResumeReason.DynamicActivations)
            return new RunResumedNode(
                decoded.Ability, decoded.Node, state with { Reason = AbilityResumeReason.Choice }, EffectApplied: made > 0);
        bool effectApplied = made > 0 || state.Reason == AbilityResumeReason.EffectProcedure;
        return new ContinueAfterResumedNode(
            decoded.Ability,
            state with
            {
                Reason = AbilityResumeReason.Choice,
                CompletedOutcome = state.Reason == AbilityResumeReason.Activations
                    ? AbilityCompletion.Amount(made,
                        state.Memory.Results.GetValueOrDefault(AbilityActivationReceipts.LatestRequested))
                    : state.CompletedOutcome,
            },
            effectApplied);
    }

    // Reasons that resume the suspended node itself.
    private static RunResumedNode? Resumed(DecodedAbilityContinuation decoded, AbilityContinuationState state)
    {
        var choice = state with { Reason = AbilityResumeReason.Choice };
        return state.Reason switch
        {
            AbilityResumeReason.StartAbility => new RunResumedNode(decoded.Ability, decoded.Ability.Effect, choice),
            AbilityResumeReason.BoostCount => new RunResumedNode(decoded.Ability, decoded.Node, choice with
            {
                BoostCounts = [],
                Memory = state.Memory with { Results = AbilityBoostCounting.Record(state.Memory.Results, state.BoostCounts) },
            }),
            AbilityResumeReason.DelayedEffect or AbilityResumeReason.DefenseBody or AbilityResumeReason.HostedDiscards =>
                new RunResumedNode(decoded.Ability, decoded.Node, choice),
            AbilityResumeReason.RepeatSpecial => new RunResumedNode(decoded.Ability, decoded.Node, choice, EffectApplied: true),
            _ => null,
        };
    }

}

using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityChoiceAnalysis;
using static Marvel.Cards.Run.AbilityPowerProjection;
using static Marvel.Cards.Run.AbilityPowerTrace;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityProjection;
using static Marvel.Cards.Run.AbilityRepeatedEffectAnalysis;
using static Marvel.Cards.Run.AbilityResolutionAdmission;
using static Marvel.Cards.Run.AbilityInitiation;
using static Marvel.Cards.Run.AbilityEffectStructure;
using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using static Marvel.Cards.Run.AbilityAdmissionMutation;
using static Marvel.Cards.Run.AbilityBindingReachability;
using static Marvel.Cards.Run.AbilityInitiationConstraints;
using static Marvel.Cards.Run.AbilityTargetAdmission;

namespace Marvel.Cards.Run;

/// <summary>How the steps of a sequence are admitted, each on what the steps before it may leave.</summary>
internal static class AbilitySequenceAdmission
{
    internal static bool CanInitiateSequence(AbilityEffect node, AbilityAdmissionScope cast)
    {
        var steps = OrderedEffects(node).ToList();
        var state = new SequenceAdmissionState(cast);
        for (int step = 0; step < steps.Count; step++)
        {
            var scope = state.ScopeFor(step);
            scope.SetContinuation(cast.HasContinuation || step < steps.Count - 1);
            if (!SequenceStepCanInitiate(steps, step, scope))
            {
                return false;
            }
            state.Advance(steps, step, scope);
        }
        return true;
    }

    private static bool SequenceStepCanInitiate(
        List<AbilityEffect> steps, int step, AbilityAdmissionScope scope)
    {
        if (step > 0)
        {
            PreflightDependentOutcomesAfterMutation(steps[step], scope);
        }
        // An independent sentence with no eligible choice does not prevent a
        // later effect from resolving. Target legality is still checked for
        // the complete ability, so an ineffective choice cannot admit itself.
        if (AbilityIndependentCardChoice.IsEmptyThreatChoice(steps[step], scope)
            || AbilityIndependentStatusChoice.IsEmpty(steps[step], scope)
            || AbilityIndependentEnemyChoice.IsEmpty(steps[step], scope))
            return true;
        return CanInitiate(steps[step], scope)
            && (step + 1 == steps.Count
                || AbilityChoiceStability.ChoicesHaveStableAreaContinuation(
                    steps[step], steps.Skip(step + 1).ToList(), scope));
    }

    /// <summary>The scope a step is admitted in once an earlier step of the same effect has resolved.</summary>
    /// <remarks>
    /// rr:then.1: "If the pre-"then" text of an effect fully resolves, the post-"then" text of the
    /// effect must also attempt to resolve", on the board the earlier text leaves. The later step
    /// is admitted as the second step of a sequence is.
    /// </remarks>
    internal static AbilityAdmissionScope ScopeAfter(
        AbilityEffect earlier, AbilityEffect later, AbilityAdmissionScope cast)
    {
        var state = new SequenceAdmissionState(cast);
        state.Advance([earlier, later], 0, state.ScopeFor(0));
        return state.ScopeFor(1);
    }

    private sealed class SequenceAdmissionState
    {
        private readonly AbilityAdmissionScope _cast;
        private readonly AbilityReachabilityContext _before;
        private ulong _priorFormChanges;
        private bool _priorBinding;
        private BindingCandidateState _priorCandidates;
        private readonly List<AbilityEffect> _priorSteps;

        internal SequenceAdmissionState(AbilityAdmissionScope cast)
        {
            _cast = cast;
            _before = cast.Reachability;
            _priorFormChanges = _before.PriorFormsMayChange;
            _priorBinding = _before.PriorBindingMayChange;
            _priorCandidates = new BindingCandidateState(
                _before.PriorBindingCandidates,
                _before.PriorBindingMayBeEmpty
                    || _before.PriorBindingCandidates.Count == 0 && cast.Chosen is null);
            _priorSteps = _before.PriorSteps.ToList();
        }

        internal AbilityAdmissionScope ScopeFor(int step) =>
            _cast.ForReachability(_before with
            {
                PriorStepMayMutate = _before.PriorStepMayMutate || step > 0,
                PriorSteps = _priorSteps.ToImmutableList(),
                PriorFormsMayChange = _priorFormChanges,
                PriorBindingMayChange = _priorBinding,
                PriorBindingCandidates = _priorCandidates.Cards.ToImmutableList(),
                PriorBindingMayBeEmpty = _priorCandidates.MayBeEmpty,
            });

        internal void Advance(
            List<AbilityEffect> steps, int step, AbilityAdmissionScope scope)
        {
            var effect = steps[step];
            _priorFormChanges = FormsMayDifferAfter(
                effect, scope, _priorFormChanges, _priorBinding);
            _priorBinding = BindingMayChangeAfter(effect, scope, _priorBinding);
            _priorCandidates = effect.OperationName() == "choose" && step + 1 < steps.Count
                ? ChoiceBindingCandidatesAfter(
                    effect, scope, _priorCandidates, steps.Skip(step + 1).ToList())
                : BindingCandidatesAfter(effect, scope, _priorCandidates);
            _priorSteps.Add(effect);
        }
    }
}

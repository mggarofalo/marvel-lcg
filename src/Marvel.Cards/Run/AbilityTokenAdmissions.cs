using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityAdmissionMutation;
using static Marvel.Cards.Run.AbilityBindingReachability;
using static Marvel.Cards.Run.AbilityCardActionTargetAdmission;
using static Marvel.Cards.Run.AbilityChoiceAnalysis;
using static Marvel.Cards.Run.AbilityEffectAdmission;
using static Marvel.Cards.Run.AbilityEffectStructure;
using static Marvel.Cards.Run.AbilityEffectTargetAdmission;
using static Marvel.Cards.Run.AbilityInitiation;
using static Marvel.Cards.Run.AbilityInitiationConstraints;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityPlayerSelectorRelations;
using static Marvel.Cards.Run.AbilityPowerProjection;
using static Marvel.Cards.Run.AbilityPowerSuspension;
using static Marvel.Cards.Run.AbilityPowerTargetAdmission;
using static Marvel.Cards.Run.AbilityPowerTrace;
using static Marvel.Cards.Run.AbilityProjection;
using static Marvel.Cards.Run.AbilityRepeatedEffectAnalysis;
using static Marvel.Cards.Run.AbilityResolutionAdmission;
using static Marvel.Cards.Run.AbilityTargetAdmission;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Admission answers for effects that place, remove, move or prevent damage, threat and counters.</summary>
internal static class AbilityTokenAdmissions
{
    internal static TargetLegality ThreatPrevention(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ThreatPreventionTargetLegality(node, cast);

    internal static TargetLegality CounterPlacement(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        AbilityCounterTargetAdmission.Of((AbilityCounterEffect.PlaceCounters)node, cast);

    internal static bool CanInitiateCounterPlacement(AbilityEffect node, AbilityAdmissionScope cast) =>
        CanInitiateCounters((AbilityCounterEffect.PlaceCounters)node, cast);

    internal static TargetLegality CounterRemoval(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        AbilityCounterTargetAdmission.Of((AbilityCounterEffect.RemoveCounters)node, cast);

    internal static TargetLegality CounterMovement(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        AbilityCounterTargetAdmission.Of((AbilityCounterEffect.MoveCounters)node, cast);

    internal static TargetLegality DamageAndThreat(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        DamageAndThreatTargetLegality(node, cast);
}

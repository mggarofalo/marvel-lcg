using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityTargetAdmission;

namespace Marvel.Cards.Run;

/// <summary>Admits an effect at its entry boundary.</summary>
internal static class AbilityEntryAdmission
{
    internal static AbilityAdmissionResult Admit(
        AbilityEffect effect, AbilityAdmissionContext context)
    {
        AbilityHitPointAssignment.ValidateShape(effect);
        var scope = new AbilityAdmissionScope(
            context.WithReachability(context.Reachability with { CheckingInitiation = true }));
        return new AbilityAdmissionResult(CanInitiate(effect, scope)
            && Initiates(TargetLegalityOf(effect, scope)));
    }

    internal static AbilityAdmissionResult AdmitStructure(
        AbilityEffect effect, AbilityAdmissionContext context)
    {
        AbilityHitPointAssignment.ValidateShape(effect);
        return new AbilityAdmissionResult(CanInitiate(effect, new AbilityAdmissionScope(context)));
    }

}

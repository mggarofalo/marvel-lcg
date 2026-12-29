using static Marvel.Cards.Run.AbilityPlayerSelectorRelations;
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

using static Marvel.Cards.Run.AbilityInitiationConstraints;

/// <summary>Validates declared attack and thwart targets and their scoped exceptions.</summary>
internal static class AbilityPowerTargetAdmission
{
    internal static bool CanTargetAttack(AbilityEffect node, AbilityAdmissionScope cast)
    {
        var power = EffectOf<AbilityEffect.Power>(node, cast);
        if (AbilityIndependentAttack.CanAffectBoost(power, cast.Context)) return true;
        if (power.TargetCount is not null) return AbilityCountedAttackSelection.CanInitiate(power, cast);
        if (power.Target is null) return CanInitiateTargetless(power, cast);
        return CanTargetDeclaredAttack(node, power.Target, cast);
    }

    private static bool CanTargetDeclaredAttack(
        AbilityEffect node, AbilityCardSelection target, AbilityAdmissionScope cast)
    {
        if (cast.Chosen is null && BindingCanChange(target)
            && cast.Reachability.PriorBindingCandidates.Count > 0)
            return EveryCandidateCan(cast, () => CanTargetAttack(node, cast));
        return Find(target, cast) is { } enemy
            && AbilityAttackTargets.IsLegal(cast.World, cast.Context.Program, Resolver(cast), cast.Source, enemy)
            && AttackEffectHasValidTargets(node, cast, enemy);
    }

    /// <summary>Whether a power names one card, on the board as it stands, that it may not target.</summary>
    /// <remarks>
    /// rr:attack-player-ability-type.4 and rr:guard.1 for an attack; rr:patrol.1, rr:crisis-icon.1
    /// and rr:thwart.1.1 for a thwart, less what that thwart ignores (rr:ignore). Only a target already named is judged: a counted or divided
    /// power narrows a pool instead, and one whose target a later choice names is left to its own
    /// admission. Asked before the power's body is traced, so an illegal target withholds the
    /// ability where tracing its body would have raised.
    /// </remarks>
    internal static bool DeclaredTargetIsIllegal(AbilityEffect.Power power, AbilityAdmissionScope cast)
    {
        if (power.Target is not { } named || power.TargetCount is not null) return false;
        if (cast.Chosen is null && BindingCanChange(named) || Find(named, cast) is not { } target) return false;
        return power.Kind switch
        {
            AbilityPowerKind.Attack => !AbilityIndependentAttack.CanAffectBoost(power, cast.Context)
                && !AbilityAttackTargets.IsLegal(cast.World, cast.Context.Program, Resolver(cast), cast.Source, target),
            AbilityPowerKind.Thwart => !power.AutomaticTarget && !MayThwart(power, target, cast),
            _ => false,
        };
    }

    private static bool MayThwart(AbilityEffect.Power power, Card target, AbilityAdmissionScope cast)
    {
        var ignored = IgnoredAgainst(power, cast, target);
        return BasicPowers.Thwartable(cast.World, cast.World.Facts, Resolver(cast), ignored).Any(scheme => scheme.ObjectId == target.ObjectId)
            || BasicThwartPowers.CanAutomaticallyThwart(cast.World, cast.World.Facts, Resolver(cast), target, ignored);
    }

    // An attack that names no enemy takes its enemies from its damage sentences. rr:target.2: it
    // "can only be initiated if it has at least one valid target", which is some sentence of it
    // having one (rr:target.3.4). rr:stun-stunned.5.1: a stunned character's attack is still made.
    private static bool CanInitiateTargetless(AbilityEffect.Power power, AbilityAdmissionScope cast) =>
        LabeledAbilities.WouldBeCancelled(cast.World, cast.World.Facts, Resolver(cast), cast.Source, [BasicPowers.AttackVerb])
        // The effect is read as the attack's, so each enemy a sentence would damage is judged as its target.
        || TargetLegalityOf(power.Effect, new AbilityAdmissionScope(cast.Context.WithPower(BasicPowers.AttackVerb))) == TargetLegality.Valid;

    private static bool AttackEffectHasValidTargets(
        AbilityEffect node, AbilityAdmissionScope cast, Card target)
    {
        // rr:stun-stunned.5.1: A stunned character can use an attack ability
        // even if it has no valid target for an attack.
        if (LabeledAbilities.WouldBeCancelled(
            cast.World, cast.World.Facts, Resolver(cast), cast.Source,
            [BasicPowers.AttackVerb]))
        {
            return true;
        }

        var prior = cast.CaptureChosen();
        try
        {
            // Power resolution binds its target before evaluating the effect.
            cast.Choose(target);
            return TargetLegalityOf(EffectBody(node), cast) != TargetLegality.Invalid;
        }
        finally
        {
            cast.RestoreChosen(prior);
        }
    }

    internal static bool CanTargetThwart(AbilityEffect node, AbilityAdmissionScope cast)
    {
        if (!ThwartPermissions.CanThwart(cast.World,
            LabeledAbilities.Performer(cast.World, cast.World.Facts, Resolver(cast), cast.Source)))
            return false;
        var power = EffectOf<AbilityEffect.Power>(node, cast);
        if (power.Target is null)
            return TargetLegalityOf(power.Effect, cast) == TargetLegality.Valid;
        var target = power.Target;
        if (cast.Chosen is null && BindingCanChange(target)
            && cast.Reachability.PriorBindingCandidates.Count > 0)
        {
            return EveryCandidateCan(cast, () => CanTargetThwart(node, cast));
        }
        if (Find(target, cast) is not { } scheme)
        {
            return false;
        }

        return CanTargetScheme(power, cast, scheme);
    }

    // rr:ignore: a thwart is judged against its target as though what it ignores were not there.
    // Its own tests are read with the target bound, as scheduling binds it before the effect runs.
    private static bool CanTargetScheme(
        AbilityEffect.Power power, AbilityAdmissionScope cast, Card scheme)
    {
        var ignored = IgnoredAgainst(power, cast, scheme);
        return power.AutomaticTarget
            ? BasicThwartPowers.CanAutomaticallyThwart(cast.World, cast.World.Facts, Resolver(cast), scheme, ignored)
            : BasicPowers.Thwartable(cast.World, cast.World.Facts, Resolver(cast), ignored)
                .Any(candidate => candidate.ObjectId == scheme.ObjectId);
    }

    private static ImmutableSortedSet<string> IgnoredAgainst(AbilityEffect.Power power, AbilityAdmissionScope cast, Card scheme)
    {
        if (power.Grants.IsEmpty) return AbilityIgnores.Performed(cast.World, Resolver(cast), cast.Source, Ignorable.None);
        var prior = cast.CaptureChosen();
        try
        {
            cast.Choose(scheme);
            return AbilityIgnores.Performed(cast.World, Resolver(cast), cast.Source, AbilityIgnores.Held(power, cast));
        }
        finally
        {
            cast.RestoreChosen(prior);
        }
    }
}

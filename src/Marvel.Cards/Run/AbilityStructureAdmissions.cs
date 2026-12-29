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

/// <summary>Admission answers for effects that compose, repeat or frame other effects.</summary>
internal static class AbilityStructureAdmissions
{
    internal static TargetLegality SimultaneousTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        CombineTargetLegality(OrderedEffects(node).Select(child => TargetLegalityOf(child, cast, bindingMayChange)));

    internal static TargetLegality DependentTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ((AbilityEffect.Dependent)node).OnFull
            ? ThenTargetLegality(node, cast, bindingMayChange)
            : OtherwiseTargetLegality(node, cast, bindingMayChange);

    internal static bool CanInitiateThenOrOtherwise(AbilityEffect node, AbilityAdmissionScope cast) =>
        ((AbilityEffect.Dependent)node).OnFull
            ? CanInitiateDependent(node, cast, AdmissionResolution.Full, "then")
            : CanInitiateDependent(node, cast, AdmissionResolution.None, "otherwise");

    internal static TargetLegality ForEachTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ForEachCount(node, cast) > 0
            ? TargetLegalityOf(EffectBody(node), cast, bindingMayChange)
            : ZeroCountIsKnown(node, cast, bindingMayChange) ? TargetLegality.Inert : TargetLegality.None;

    // A count of zero repeats nothing. That is known to stay so only when the count is bound
    // and no payment, earlier step or later binding can change what it reads.
    private static bool ZeroCountIsKnown(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange)
    {
        var count = ForEachOf(node, cast).Count;
        var reach = cast.Reachability;
        return !AbilityEffectAdmissionConstraints.HasUnboundPowerAmount(node, cast)
            && !((bindingMayChange || reach.PriorBindingMayChange) && BindingCanChange(count))
            && !((reach.PaymentMayMutate || reach.PriorStepMayMutate) && AmountMayChange(count, cast));
    }

    internal static TargetLegality ChooseCardTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ValidWhen(CanInitiateChooseCard(node, cast));

    internal static TargetLegality BodyTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        TargetLegalityOf(EffectBody(node), cast, bindingMayChange);

    internal static TargetLegality ActivatedEnemiesTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        CardsLegality(Every(ActivationOf(node, cast).Enemies, cast));

    internal static TargetLegality ConditionalTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange)
    {
        if (bindingMayChange && BindingCanChange(ConditionalOf(node, cast).Test))
        {
            return CombineTargetLegality(ConditionalBranches((AbilityEffect.Conditional)node)
                .Where(value => value is not null)
                .Select(value => TargetLegalityOf(value, cast, bindingMayChange)));
        }
        var test = ConditionalOf(node, cast).Test;
        bool unbound = bindingMayChange && BindingCanChange(test);
        // The answer the test gives once the cost is paid, where that is known before payment.
        bool? reached = unbound ? null : AbilityConditionalStability.AnswerWhenReached(test, cast);
        if (ConditionalBranch(node, (reached ?? Test(test, cast)) ? "then" : "else") is { } branch)
        {
            return TargetLegalityOf(branch, cast, bindingMayChange);
        }
        // No branch is taken. That is known to stay so only when no payment, earlier step or
        // later binding can change what the test reads.
        return reached is null ? TargetLegality.None : TargetLegality.Inert;
    }

    private static TargetLegality ThenTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange)
    {
        var body = EffectBody(node);
        if (body is AbilityEffect.ActivateEnemies { Dynamic: false } || ActiveChoices(body, cast).Any())
            return TargetLegalityOf(body, cast, bindingMayChange);
        // rr:then.1: the text after "then" resolves on the board the text before it leaves.
        return ResolutionOf(body, cast) == AdmissionResolution.Full
            ? OrderedTargetLegality([body, EffectFollowing(node)], cast.AfterBoostCancellation(body), bindingMayChange)
            : TargetLegalityOf(body, cast, bindingMayChange);
    }

    private static TargetLegality OtherwiseTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange)
    {
        var body = EffectBody(node);
        if (body is AbilityEffect.ActivateEnemies { Dynamic: false } activation)
        {
            return TargetLegalityOf(ActivationCandidates(activation, cast).Count == 0
                ? EffectFollowing(node) : body, cast, bindingMayChange);
        }
        if (ActiveChoices(body, cast).Any())
            return TargetLegalityOf(body, cast, bindingMayChange);
        return ResolutionOf(body, cast) == AdmissionResolution.None
            ? TargetLegalityOf(EffectFollowing(node), cast.AfterBoostCancellation(body), bindingMayChange)
            : TargetLegalityOf(body, cast, bindingMayChange);
    }

    // Each switch over a closed enum has no discard, so a new member is a CS8509
    // build error. CS8524 (an unnamed numeric value) is waived: no lowering makes one.
#pragma warning disable CS8524
    internal static TargetLegality PowerTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ((AbilityEffect.Power)node).Kind switch
        {
            AbilityPowerKind.Attack => ValidWhen(CanTargetAttack(node, cast)),
            AbilityPowerKind.Thwart => ValidWhen(CanTargetThwart(node, cast)),
            AbilityPowerKind.Defense => TargetLegalityOf(EffectBody(node), cast, bindingMayChange),
        };

    internal static bool CanInitiatePower(AbilityEffect node, AbilityAdmissionScope cast) =>
        ((AbilityEffect.Power)node).Kind switch
        {
            AbilityPowerKind.Attack => CanTargetAttack(node, cast) && !SuspendsInsidePower(EffectBody(node), cast),
            AbilityPowerKind.Thwart => CanTargetThwart(node, cast) && !SuspendsInsidePower(EffectBody(node), cast),
            AbilityPowerKind.Defense => Attack.CanUseDefenseAbility(cast.World, cast.Player,
                    LabeledAbilities.Performer(cast.World, cast.World.Facts, cast.Player, cast.Source))
                && CanInitiate(EffectBody(node), cast),
        };

    internal static bool CanInitiateThwartGroup(AbilityEffect node, AbilityAdmissionScope cast)
    {
        var group = (AbilityEffect.ThwartGroup)node;
        return group.Selection switch
        {
            AbilityThwartSelection.Distributed => AbilityThreatDistribution.HasTargets(group, cast),
            AbilityThwartSelection.Different => AbilityThwartGroupAdmission.PerformerCanThwart(cast)
                && AbilityThwartTargets.Among(Every(EffectOf<AbilityEffect.ThwartGroup>(node, cast).Schemes, cast), cast.World, cast.Player, cast.Source).Count > 0,
            AbilityThwartSelection.LegalPractice => AbilityThwartGroupAdmission.PerformerCanThwart(cast)
                && cast.World.Seats[cast.Player].Hand.Cards.Any(card => card.ObjectId != cast.Source.ObjectId)
                && AbilityThwartTargets.Among(Every(EffectOf<AbilityEffect.ThwartGroup>(node, cast).Schemes, cast), cast.World, cast.Player, cast.Source).Count > 0,
            AbilityThwartSelection.All => AbilityThwartGroupAdmission.PerformerCanThwart(cast)
                && !SuspendsInsidePower(group.Thwart.Effect, cast)
                && AbilityThwartTargets.Among(Every(EffectOf<AbilityEffect.ThwartGroup>(node, cast).Schemes, cast), cast.World, cast.Player, cast.Source).Count > 0,
        };
    }
#pragma warning restore CS8524

    private static bool SuspendsInsidePower(AbilityEffect effect, AbilityAdmissionScope cast) =>
        SuspendsPowerEffect(effect, cast)
            ? throw new RulesNotImplementedException(
                $"'{cast.Source.FaceId}' suspends inside a labelled power, which is not implemented")
            : false;
}

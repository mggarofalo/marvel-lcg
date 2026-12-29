using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityEffectStructure;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityInitiation;
using static Marvel.Cards.Run.AbilityPowerProjection;
using static Marvel.Cards.Run.AbilityPowerTrace;
using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

/// <summary>Admission constraints shared by repeated, lasting, and labelled effects.</summary>
internal static class AbilityEffectAdmissionConstraints
{
    internal static bool StableForEachTarget(
        AbilityCardSelection selection, AbilityCardQuery query) =>
        selection is AbilityCardSelection.Query named && named.Kind == query;

    internal static bool HasUnboundPowerAmount(
        AbilityEffect node, AbilityAdmissionScope cast) =>
        cast.PowerAmount < 0 && ContainsPowerAmount(ForEachOf(node, cast).Count);

    internal static bool ContainsMutableAmount(
        AbilityEffect node, AbilityAdmissionScope cast) =>
        (EffectAmount(node) is { } amount && AmountMayChange(amount, cast))
        || (node.OperationName() == "forEach" && AmountMayChange(ForEachOf(node, cast).Count, cast))
        || ContinuationChildren(node).Any(child => ContainsMutableAmount(child, cast));

    internal static long ForEachCount(AbilityEffect node, AbilityAdmissionScope cast) =>
        NonNegativeForEachCount(Amount(ForEachOf(node, cast).Count, cast));

    internal static long NonNegativeForEachCount(long count)
    {
        if (count < 0)
        {
            throw new AbilityException("'forEach' needs a non-negative 'count'");
        }
        return count;
    }

    internal static bool SkipForEachPreflight(
        AbilityEffect node, AbilityAdmissionScope cast)
    {
        if ((cast.Reachability.PaymentMayMutate || cast.Reachability.PriorStepMayMutate)
            && AmountMayChange(ForEachOf(node, cast).Count, cast))
        {
            throw new RulesNotImplementedException(
                $"'{cast.Source.FaceId}' reaches a for-each count after state may change");
        }
        return StableZeroForEach(node, cast);
    }

    internal static bool StableZeroForEach(
        AbilityEffect node, AbilityAdmissionScope cast)
    {
        if (node.OperationName() != "forEach")
        {
            return false;
        }

        // A labelled choice such as Legal Practice binds this sentinel only
        // when its power is scheduled. Its body remains reachable during
        // preflight, but the count cannot be validated or pruned yet.
        if (HasUnboundPowerAmount(node, cast))
        {
            return false;
        }

        long count = ForEachCount(node, cast);
        return !AmountMayChange(ForEachOf(node, cast).Count, cast) && count == 0;
    }

    internal static bool CurrentlyZeroForEach(
        AbilityEffect node, AbilityAdmissionScope cast)
    {
        if (node.OperationName() != "forEach" || HasUnboundPowerAmount(node, cast))
        {
            return false;
        }
        if ((cast.Reachability.PaymentMayMutate || cast.Reachability.PriorStepMayMutate)
            && AmountMayChange(ForEachOf(node, cast).Count, cast))
        {
            return false;
        }
        return ForEachCount(node, cast) == 0;
    }

    internal static bool LastingPeriodIsOpen(
        AbilityEffect node, AbilityAdmissionScope cast) =>
        (node is not AbilityEffect.GrantField { Field: PrintedText.Blanked }
            || PrintedText.CanBeginBlank(cast.World, cast.Source)) &&
        LastingPeriodIsOpen(node switch
        {
            AbilityEffect.GrantField { Lasts: { } lasts } => lasts,
            AbilityEffect.GrantTrait { Lasts: { } lasts } => lasts,
            _ => throw new InvalidOperationException("Expected a lasting grant"),
        }, cast);

    internal static bool LastingPeriodIsOpen(
        AbilityGrantPeriod period, AbilityAdmissionScope cast) =>
        period switch
        {
            AbilityGrantPeriod.Until { TimingPoint: TimingPoints.EndOfTurn } => cast.World.Agenda.PlayerTurnOpen,
            // rr:lasting-effects.6: "can only be initiated during that time
            // period": the attack, thwart or activation must be in progress.
            AbilityGrantPeriod.During or AbilityGrantPeriod.BasicPower => AbilityLastingDuration.Activity(cast.Context, period) is not null,
            _ => true,
        };

    internal static bool HasLabelledPower(AbilityEffect node) =>
        PowerNodes(node, BasicPowers.AttackVerb).Any()
        || PowerNodes(node, BasicPowers.ThwartVerb).Any()
        || PowerNodes(node, Attack.DefenseVerb).Any();

    internal static bool HasInitiationConstraint(AbilityEffect node) =>
        HasLabelledPower(node)
        || node.OperationName() == "grantUntil"
        || ResolutionChildren(node).Any(HasInitiationConstraint);
}

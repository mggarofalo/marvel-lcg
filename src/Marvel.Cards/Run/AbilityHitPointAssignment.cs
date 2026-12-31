using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityResolutionAdmission;
using static Marvel.Cards.Run.AbilityTargetAdmission;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityPowerHealthTrace;
using static Marvel.Cards.Run.AbilityPowerTrace;
using static Marvel.Cards.Run.AbilityPowerSelectionTrace;
using static Marvel.Cards.Run.AbilityProjectedStateQueries;

namespace Marvel.Cards.Run;

/// <summary>What <c>setHitPoints</c> answers on each board: the dial it names and the value it is set to.</summary>
/// <remarks>
/// The value is a written number or one printed characteristic of one bound card
/// (<see cref="AbilityHitPointLowering"/>). A written number is the same on every board. A printed
/// characteristic is read from the face the board holds for the card, through
/// <see cref="AbilityStatisticReading"/>, so a face no number can be read from raises there.
/// </remarks>
internal static class AbilityHitPointAssignment
{
    internal static AbilityStructuralOutcome Execute(
        AbilityEffect.SetHitPoints assignment, AbilityDamageAndThreatContext context) =>
        AbilityDamageAndThreatQueries.Find(assignment.Card, context) is { } dial
            && HitPointAssignment.Set(context.World, dial,
                AbilityDamageAndThreatQueries.Amount(assignment.Remaining, context), context.Trigger, context.Events)
                ? AbilityStructuralOutcome.Full : AbilityStructuralOutcome.None;

    internal static TargetLegality TargetLegalityOf(AbilityEffect node, AbilityAdmissionScope cast) =>
        Outcome(node, cast) == AdmissionResolution.None ? TargetLegality.Invalid : TargetLegality.Valid;

    internal static void ValidateShape(AbilityEffect effect, bool repeated = false)
    {
        if (repeated && effect is AbilityEffect.SetHitPoints)
            throw new RulesNotImplementedException("hit-point assignment inside repeated frames is not implemented");
        bool childRepeated = repeated || effect is AbilityEffect.EachPlayer or AbilityEffect.ForEach or AbilityEffect.EachTime;
        foreach (var child in AbilityEffectStructure.AllEffectChildren(effect)) ValidateShape(child, childRepeated);
    }

    internal static AdmissionResolution Outcome(AbilityEffect node, AbilityAdmissionScope cast)
    {
        var assignment = (AbilityEffect.SetHitPoints)node;
        var card = Find(assignment.Card, cast);
        return card is null ? AdmissionResolution.None : Outcome(
            cast.World, card, Amount(assignment.Remaining, cast),
            DamagePlacement.Health(cast.World, cast.World.Facts, card), card.Damage);
    }

    internal static AdmissionResolution Outcome(
        World world, Card card, long remaining, long maximum, long damage) =>
        HitPointAssignment.RequiredDamage(world, card, remaining, maximum) == damage
            ? AdmissionResolution.None : AdmissionResolution.Full;

    internal static AbilityPowerState ProjectPower(
        AbilityEffect node, AbilityAdmissionScope cast, AbilityPowerState state)
    {
        var assignment = (AbilityEffect.SetHitPoints)node;
        var card = PowerFind(assignment.Card, cast, state);
        if (card is null) return state;
        long damage = HitPointAssignment.RequiredDamage(
            cast.World, card, PowerRemaining(assignment.Remaining, cast, state), PowerHealth(state, card, cast));
        return SetPowerDamage(state, card, damage,
            cast.World.Seats[cast.World.FirstPlayer].IdentityCard, cast);
    }

    internal static AbilityProjectionResolution ProjectedOutcome(
        AbilityEffect node, AreaProjectionState state, AbilityAdmissionContext context)
    {
        var assignment = (AbilityEffect.SetHitPoints)node;
        var card = ProjectedFind(assignment.Card, state, context);
        return card is not null && Outcome(
            context.World, card, ProjectedRemaining(assignment.Remaining, state, context),
            state.HealthOf(context, card), state.DamageOf(card))
                == AdmissionResolution.Full ? AbilityProjectionResolution.Full : AbilityProjectionResolution.None;
    }

    internal static List<AreaProjectionState>? Trace(
        AbilityAreaProjection projection, AbilityEffect effect, List<AreaProjectionState> states)
    {
        if (effect is not AbilityEffect.SetHitPoints assignment) return null;
        foreach (var state in states)
        {
            var card = ProjectedFind(assignment.Card, state, projection.context);
            if (card is null) continue;
            state.Damage[card.ObjectId] = HitPointAssignment.RequiredDamage(
                projection.context.World, card, ProjectedRemaining(assignment.Remaining, state, projection.context),
                state.HealthOf(projection.context, card));
        }
        return states;
    }

    // rr:non-numerical-variable: a variable that is not defined is treated "as being equal to 0",
    // so a measure of no card is 0, which no dial is set to.
    private static long ProjectedRemaining(
        AbilityNumber remaining, AreaProjectionState state, AbilityAdmissionContext context)
    {
        if (remaining is not AbilityNumber.Measure measure) return AbilityRuntimeQueries.Amount(remaining, context);
        return ProjectedFind(measure.Of, state, context) is { } card
            ? AbilityStatisticReading.Projected(state, context, measure.Field, card) : 0;
    }

    // A power's board names a villain's later stage as its own card, and nothing flips a card
    // before this step, so the face a card shows is its live face. An identity is the exception:
    // a step may have changed its form. The board's maximum is still read from the live face, so
    // the value is not read from another; raising there is ours, until the maximum follows faces.
    private static long PowerRemaining(AbilityNumber remaining, AbilityAdmissionScope cast, AbilityPowerState state)
    {
        if (remaining is not AbilityNumber.Measure { Field: AbilityStatistic.Characteristic printed } measure)
            return Amount(remaining, cast);
        var card = PowerFind(measure.Of, cast, state);
        if (card is null) return 0;
        int seat = Enumerable.Range(0, cast.World.Seats.Count).FirstOrDefault(
            index => cast.World.Seats[index].IdentityCard == card, -1);
        if (seat >= 0 && (state.IdentityFaces.ContainsKey(seat) || SeatMayChange(state.FormsMayChange, seat)))
            throw new RulesNotImplementedException(
                "reading a printed value from an identity whose form a projected step may have changed is not implemented");
        return AbilityPrintedCharacteristics.Base(cast.World, card, printed.Field, card.FaceId);
    }
}

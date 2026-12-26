using Marvel.Cards.Dsl;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityTargetAdmission;

namespace Marvel.Cards.Run;

/// <summary>A counter placement affects its target only when it places counters.</summary>
internal static class AbilityCounterTargetAdmission
{
    internal static TargetLegality Of(AbilityCounterEffect.PlaceCounters effect, AbilityAdmissionScope scope)
    {
        // rr:target.3: a target is valid if any part of the ability can affect it.
        // Composite target admission retains any other independently effective sentence.
        if (!AbilityFutureDiscardAdmission.MayHavePositiveAmount(effect.Count, scope)
            && !AbilityFutureResultAdmission.MayBePositive(effect.Count, scope))
            return TargetLegality.Invalid;
        var areas = AbilitySelectionAreaReads.For(effect.Card);
        var probe = scope.ForReachability(scope.Reachability with { FilteringContinuationOption = true });
        if (effect.Card is AbilityCardSelection.InAreas or AbilityCardSelection.Last
            or AbilityCardSelection.Query { Kind: AbilityCardQuery.InvocationTop }
            && areas.Count > 0 && !AbilityRuntimeQueries.SingularAreaQueryIsStable(areas, probe.Context))
            return TargetLegality.None;
        return Find(effect.Card, scope) is not null
            ? TargetLegality.Valid : TargetLegality.Invalid;
    }

    /// <summary>A removal affects its card only when the card holds the counters it removes.</summary>
    /// <remarks>
    /// rr:target.3: a card with none of the named counters cannot be affected.
    /// Removing fewer counters than the effect names is our refusal rather than a
    /// partial removal, because execution removes the whole count or raises; the
    /// two read the same <see cref="AbilityCostSelection.CounterKeyForRemoval(Card, string, long)"/>.
    /// </remarks>
    internal static TargetLegality Of(AbilityCounterEffect.RemoveCounters effect, AbilityAdmissionScope scope) =>
        Find(effect.Card, scope) is { } card
            && AbilityCostSelection.CounterKeyForRemoval(card, effect.Counter, effect.Count) is not null
                ? TargetLegality.Valid : TargetLegality.Invalid;

    internal static TargetLegality Of(AbilityCounterEffect.MoveCounters effect, AbilityAdmissionScope scope) =>
        // rr:target.3: moving a counter onto the card it would leave changes nothing.
        CanMove(effect, scope) ? TargetLegality.Valid : TargetLegality.Invalid;

    /// <summary>Whether the placement has a card and places at least one counter.</summary>
    /// <remarks>Equivalent mutant: target admission (rr:target.3) already refuses a
    /// placement of no counters inside an option, so loosening this test survives.</remarks>
    internal static bool CanPlace(AbilityCounterEffect.PlaceCounters effect, AbilityAdmissionScope scope) =>
        Find(effect.Card, scope) is not null && Amount(effect.Count, scope) > 0;

    internal static bool CanMove(AbilityCounterEffect.MoveCounters effect, AbilityAdmissionScope scope) =>
        Find(effect.From, scope) is { } from && Find(effect.To, scope) is { } to
        && from.ObjectId != to.ObjectId && from.Tokens.GetValueOrDefault("c_" + effect.Counter) > 0;
}

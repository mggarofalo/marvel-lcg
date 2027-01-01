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
        if (!AbilityFutureReceiptAdmission.MayHavePositiveAmount(effect.Count, scope)
            && !AbilityFutureResultAdmission.MayBePositive(effect.Count, scope))
            return TargetLegality.Invalid;
        var areas = AbilitySelectionAreaReads.For(effect.Card);
        var probe = scope.ForReachability(scope.Reachability with { FilteringContinuationOption = true });
        if (effect.Card is AbilityCardSelection.Filtered { Filter.OutOfPlay: true } or AbilityCardSelection.Last
            or AbilityCardSelection.Query { Kind: AbilityCardQuery.InvocationTop }
            && areas.Count > 0 && !AbilityRuntimeQueries.SingularAreaQueryIsStable(areas, probe.Context))
            return TargetLegality.None;
        return Find(effect.Card, scope) is not null
            ? TargetLegality.Valid : TargetLegality.Invalid;
    }

    /// <summary>A removal affects its card while the card holds at least one of the named counters.</summary>
    /// <remarks>
    /// rr:target.3: "A target is valid for an ability or game function if any part of that
    /// ability can affect that target", so removing one of the counters is enough. As an
    /// effect the removal then takes as many as the card holds (rr:otherwise.1.2 treats
    /// "discard 2" with one card as resolving in part); a cost still needs the whole count
    /// (rr:cost-arrow-icon) and is paid elsewhere.
    /// </remarks>
    internal static TargetLegality Of(AbilityCounterEffect.RemoveCounters effect, AbilityAdmissionScope scope) =>
        Find(effect.Card, scope) is { } card && HoldsAny(card, effect.Counter)
            ? TargetLegality.Valid : TargetLegality.Invalid;

    /// <summary>Whether the card holds at least one counter of the named kind.</summary>
    internal static bool HoldsAny(Card card, string counter) =>
        AbilityCostSelection.CounterKeyForRemoval(card, counter, 1) is not null;

    internal static TargetLegality Of(AbilityCounterEffect.MoveCounters effect, AbilityAdmissionScope scope) =>
        // rr:target.3: moving a counter onto the card it would leave changes nothing.
        CanMove(effect, scope) ? TargetLegality.Valid : TargetLegality.Invalid;

    /// <summary>Whether the placement has a card and places at least one counter.</summary>
    /// <remarks>Equivalent mutant: target admission (rr:target.3) already refuses a
    /// placement of no counters inside an option, so loosening this test survives.</remarks>
    internal static bool CanPlace(AbilityCounterEffect.PlaceCounters effect, AbilityAdmissionScope scope) =>
        Find(effect.Card, scope) is not null && Amount(effect.Count, scope) > 0;

    /// <summary>How completely a counter instruction resolves, or null for any other instruction.</summary>
    /// <remarks>
    /// rr:then: "the text preceding the word "then" must be fully true or resolved before the
    /// remainder of the effect described after the word "then" can be resolved." A placement
    /// puts every counter it names on a card that is there. A removal or a move takes what the
    /// card holds (rr:and.1: "Resolve as much of each effect as possible"), so it resolves in
    /// full only from a card holding the whole count.
    /// </remarks>
    internal static AdmissionResolution? ResolutionOf(AbilityEffect node, AbilityAdmissionScope scope) => node switch
    {
        AbilityCounterEffect.PlaceCounters place => CanPlace(place, scope) ? AdmissionResolution.Full : AdmissionResolution.None,
        AbilityCounterEffect.RemoveCounters removal => Find(removal.Card, scope) is { } card
            && AbilityCostSelection.CounterKeyForRemoval(card, removal.Counter, 1) is { } key
                && Amount(removal.Count, scope) is > 0 and var asked
                ? AbilityResolutionAdmission.ResolutionOfAmount(card.Tokens.GetValueOrDefault(key), asked)
                : AdmissionResolution.None,
        AbilityCounterEffect.MoveCounters move => CanMove(move, scope)
            ? AbilityResolutionAdmission.ResolutionOfAmount(
                Find(move.From, scope)!.Tokens.GetValueOrDefault("c_" + move.Counter), move.Count)
            : AdmissionResolution.None,
        _ => null,
    };

    internal static bool CanMove(AbilityCounterEffect.MoveCounters effect, AbilityAdmissionScope scope) =>
        Find(effect.From, scope) is { } from && Find(effect.To, scope) is { } to
        && from.ObjectId != to.ObjectId && from.Tokens.GetValueOrDefault("c_" + effect.Counter) > 0;
}

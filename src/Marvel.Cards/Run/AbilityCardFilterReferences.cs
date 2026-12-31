using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The cards a filter's reference names, on the live board, on a projection and in a trace.</summary>
/// <remarks>
/// A relation's reference names none, one or several cards (<see cref="Every"/>).
/// <see cref="AbilityCardFilter.AttachedTo"/> and <see cref="AbilityCardFilter.CorrespondingTo"/> each
/// name one card: a binding, or the villain or main scheme a card's text means. A projection and a
/// trace hold their own answer for the villain, whose stage a step can replace, and for the card the
/// source is attached to; every other reference is the card the board names, where it is still in play.
/// </remarks>
internal static class AbilityCardFilterReferences
{
    internal static Card? Live(AbilityCardSelection reference, AbilityQueryContext context) =>
        new AbilitySelectorEvaluation(context).Find(reference);

    /// <summary>Every card the reference of a relation names on the live board.</summary>
    /// <remarks>
    /// <see cref="AbilityCardBinding.Revealed"/> names here every card the resolution has revealed,
    /// so "a different" card differs from each of them; that reading of the binding is ours.
    /// </remarks>
    internal static IReadOnlyList<Card> Every(AbilityCardSelection reference, AbilityQueryContext context) =>
        reference is AbilityCardSelection.Bound { Binding: AbilityCardBinding.Revealed }
            ? [.. (context.RevealedThisResolution ?? throw new RulesNotImplementedException(
                    $"'{context.Source.FaceId}' names the revealed cards outside an ability invocation"))
                .Select(id => context.World.Cards[id])]
            : new AbilitySelectorEvaluation(context).Every(reference);

    internal static Card? Projected(AbilityCardSelection reference, AreaProjectionState state, AbilityAdmissionContext context)
    {
        // pack:mc03:new-rules: "the villain" is the active villain, which the projection follows.
        if (reference is AbilityCardSelection.Query { Kind: AbilityCardQuery.Villain })
            return state.ActiveVillain >= 0 ? context.World.Cards[state.ActiveVillain] : null;
        if (reference is AbilityCardSelection.Bound { Binding: AbilityCardBinding.AttachedTo })
            return ProjectedHostOfSource(state, context);
        return AbilityProjectedStateQueries.ProjectedEvery(reference, state, context) is [var card] ? card : null;
    }

    /// <summary>Every card the reference of a relation names on a projected board.</summary>
    /// <remarks>
    /// A selection is asked of the projection. A binding names what it would name on the board the
    /// projected steps leave: the cards the board names, less those a projected step took out of
    /// play, unless the binding follows its card there (<see cref="FollowsOutOfPlay"/>). A
    /// projection does not hold what its steps reveal, so <c>revealed</c> is read only before any step.
    /// </remarks>
    internal static IReadOnlyList<Card> ProjectedEvery(AbilityCardSelection reference, AreaProjectionState state, AbilityAdmissionContext context) => reference switch
    {
        AbilityCardSelection.Query { Kind: AbilityCardQuery.Villain } or AbilityCardSelection.Bound { Binding: AbilityCardBinding.AttachedTo } =>
            Projected(reference, state, context) is { } card ? [card] : [],
        AbilityCardSelection.Bound { Binding: AbilityCardBinding.Revealed } => context.Reachability.PriorSteps.Count == 0
            ? Every(reference, context.Query)
            : throw new RulesNotImplementedException(
                $"'{context.Source.FaceId}' compares a card with the revealed cards after a step that may reveal one"),
        // rr:leaves-play.1: once a projected step puts the source into play again it is a new copy.
        AbilityCardSelection.Bound { Binding: AbilityCardBinding.This } => state.SourceReferenceCurrent ? Every(reference, context.Query) : [],
        _ when FollowsOutOfPlay(reference) => Every(reference, context.Query),
        _ => AbilityProjectedStateQueries.ProjectedEvery(reference, state, context),
    };

    /// <summary>Every card the reference of a relation names in a trace.</summary>
    /// <remarks>
    /// A selection is asked of the trace, card by card; any other reference names the board's cards,
    /// less those the trace discarded unless the binding follows its card out of play.
    /// </remarks>
    internal static IReadOnlyList<Card> TracedEvery(AbilityCardSelection reference, AbilitySelectorTraceContext trace) => reference switch
    {
        AbilityCardSelection.Filtered select => [.. AbilityCardFilterTraces.TraceCandidates(select.Filter, trace.Cast)
            .Where(card => !trace.Discarded.Contains(card.ObjectId) && AbilityCardFilterTraces.TraceMatches(select.Filter, card, trace))],
        AbilityCardSelection.Query { Kind: AbilityCardQuery.Villain } => Traced(reference, trace) is { } villain ? [villain] : [],
        AbilityCardSelection.Bound { Binding: AbilityCardBinding.Revealed } when trace.Cast.Reachability.PriorSteps.Count > 0 =>
            throw new RulesNotImplementedException(
                $"'{trace.Cast.Source.FaceId}' compares a card with the revealed cards after a step that may reveal one"),
        _ when FollowsOutOfPlay(reference) => Every(reference, trace.Cast.Context.Query),
        _ => TracedInPlay(reference, trace),
    };

    // The board's cards, each at the stage the trace has in play, less those the trace discarded.
    private static IReadOnlyList<Card> TracedInPlay(AbilityCardSelection reference, AbilitySelectorTraceContext trace)
    {
        var cast = trace.Cast;
        if (reference is AbilityCardSelection.Bound { Binding: AbilityCardBinding.AttachedTo } && trace.Discarded.Contains(cast.Source.ObjectId)) return [];
        return [.. Every(reference, cast.Context.Query)
            .Select(card => trace.EncounterStages is { } stages ? AbilityPowerEncounterProjection.Current(card, cast, stages) : card)
            .OfType<Card>().Where(card => !trace.Discarded.Contains(card.ObjectId))];
    }

    // Whether the binding goes on naming its card once the card has left play: `this`, while it is
    // the copy the ability began on, and the card a choice was answered with, which is followed out
    // of play so that what it was can be read (docs/card-dsl.md, "Choice bindings"). What a relation
    // compares is printed, so the card's place does not change the answer.
    private static bool FollowsOutOfPlay(AbilityCardSelection reference) =>
        reference is AbilityCardSelection.Bound { Binding: AbilityCardBinding.This or AbilityCardBinding.Chosen };

    // rr:leaves-play.1: a source that left play is a new copy, attached to nothing.
    private static Card? ProjectedHostOfSource(AreaProjectionState state, AbilityAdmissionContext context)
    {
        if (!state.SourceReferenceCurrent || state.Departed.Contains(context.Source.ObjectId)) return null;
        int host = state.Hosts.GetValueOrDefault(context.Source.ObjectId, context.Source.Area.Host);
        return host >= 0 ? context.World.Cards[host] : null;
    }

    /// <summary>The card the reference names in a trace, which carries no hosts and so reads the board's.</summary>
    internal static Card? Traced(AbilityCardSelection reference, AbilitySelectorTraceContext trace)
    {
        var cast = trace.Cast;
        if (reference is AbilityCardSelection.Query { Kind: AbilityCardQuery.Villain })
            return trace.CurrentVillain >= 0 ? cast.World.Cards[trace.CurrentVillain] : null;
        if (reference is AbilityCardSelection.Bound { Binding: AbilityCardBinding.This or AbilityCardBinding.AttachedTo }
            && trace.Discarded.Contains(cast.Source.ObjectId)) return null;
        var named = Live(reference, cast.Context.Query);
        if (named is not null && trace.EncounterStages is { } stages)
            named = AbilityPowerEncounterProjection.Current(named, cast, stages);
        return named is null || trace.Discarded.Contains(named.ObjectId) ? null : named;
    }
}

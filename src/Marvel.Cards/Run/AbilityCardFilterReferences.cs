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

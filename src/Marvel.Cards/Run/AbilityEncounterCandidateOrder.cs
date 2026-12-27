using Marvel.Rules.State;
using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>Applies projected villain-area chronology to candidates in board order.</summary>
internal static class AbilityEncounterCandidateOrder
{
    /// <summary>The candidates of a selection in the order a trace reads them.</summary>
    internal static IEnumerable<Card> Apply(IEnumerable<Card> candidates, AbilityCardSelection selector, World world, int[]? order) =>
        ReadInPairOrder(selector) ? AbilityCardFilterCorrespondence.InPairOrder(world, candidates) : Apply(candidates, world, order);

    // A selection over the pairs a scenario sets up is read pair by pair, whatever wraps it.
    private static bool ReadInPairOrder(AbilityCardSelection selector) => selector switch
    {
        AbilityCardSelection.Query query => query.Kind == AbilityCardQuery.OtherVillainSideSchemes,
        AbilityCardSelection.Ranked ranked => ranked.OnCorresponding || ReadInPairOrder(ranked.Cards),
        AbilityCardSelection.WithTrait filter => ReadInPairOrder(filter.Cards),
        AbilityCardSelection.WithStatus filter => ReadInPairOrder(filter.Cards),
        AbilityCardSelection.FaceDown filter => ReadInPairOrder(filter.Cards),
        AbilityCardSelection.Last filter => ReadInPairOrder(filter.Cards),
        AbilityCardSelection.InObjectIdOrder filter => ReadInPairOrder(filter.Cards),
        AbilityCardSelection.WithMatchingPlayerArea filter => ReadInPairOrder(filter.Cards),
        AbilityCardSelection.WithoutAnotherCopyAttached filter => ReadInPairOrder(filter.Cards),
        AbilityCardSelection.Discardable filter => ReadInPairOrder(filter.Cards),
        _ => false,
    };

    private static IEnumerable<Card> Apply(IEnumerable<Card> candidates, World world, int[]? order)
    {
        if (order is null) return candidates;
        var included = candidates.Select(card => card.ObjectId).ToHashSet();
        // Engine choice: a promoted stage is appended to its villain area, matching MoveCard.
        return world.Areas.SelectMany(area => area.Type == DeckType.VillainArea
                ? order.Where(id => StageArea(world, id) == area.Id).Select(id => world.Cards[id]) : area.Cards.Where(card => !order.Contains(card.ObjectId)))
            // Selector modifier reads may materialize empty areas; the ordering
            // is a snapshot of the candidate board, taken before those reads.
            .Where(card => included.Contains(card.ObjectId)).ToArray();
    }

    internal static IEnumerable<Card> ApplySelectorOrder(IEnumerable<Card> candidates,
        AbilityCardSelection selector, AbilitySelectorTraceContext trace)
    {
        if (AbilitySelectorTrace.UsesObjectIdOrder(selector))
            return candidates.OrderBy(card => card.ObjectId);
        // A union is read member by member, whatever projected villain-area chronology says
        // and whatever wraps it (AbilityCardUnions; the order is ours).
        return UnionRead(selector, trace) is { } union
            ? AbilityCardUnions.InMemberOrder(union, candidates, trace)
            : candidates;
    }

    private static AbilityCardSelection.Union? UnionRead(AbilityCardSelection? selector,
        AbilitySelectorTraceContext trace) => selector switch
    {
        AbilityCardSelection.Union union => union,
        AbilityCardSelection.WithTrait filter => UnionRead(filter.Cards, trace),
        AbilityCardSelection.WithStatus filter => UnionRead(filter.Cards, trace),
        AbilityCardSelection.FaceDown filter => UnionRead(filter.Cards, trace),
        AbilityCardSelection.Last filter => UnionRead(filter.Cards, trace),
        AbilityCardSelection.WithMatchingPlayerArea filter => UnionRead(filter.Cards, trace),
        AbilityCardSelection.WithoutAnotherCopyAttached filter => UnionRead(filter.Cards, trace),
        AbilityCardSelection.Discardable filter => UnionRead(filter.Cards, trace),
        AbilityCardSelection.Ranked filter => UnionRead(filter.Cards, trace),
        AbilityCardSelection.FirstAvailable fallback => UnionRead(fallback.Options.FirstOrDefault(
            option => AbilitySelectorTrace.MatchingCandidates(option, trace).Any()), trace),
        _ => null,
    };

    private static int StageArea(World world, int id)
    {
        var card = world.Cards[id];
        return world.EncounterTopology!.Groups.SingleOrDefault(group => group.Stages.Contains(card))
            ?.CurrentVillain?.Area.Id ?? card.Area.Id;
    }

}

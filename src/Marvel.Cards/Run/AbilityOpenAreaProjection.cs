using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>What a selection outside play selects on a projected board.</summary>
/// <remarks>
/// A projection records which cards left their area and, for a move it follows into a discard
/// pile or a hand, where the card went. An open area's cards are public (rr:discard-pile.2), so
/// a later step of the same ability reads the area as the earlier steps leave it: its live cards
/// less those that left, with those that arrived. Arrived cards follow the live ones; the order
/// is ours. A move into a deck is not followed: a deck is hidden (rr:deck).
/// </remarks>
internal static class AbilityOpenAreaProjection
{
    internal static List<Card> Cards(AbilityCardFilter filter, AreaProjectionState state, AbilityQueryContext context)
    {
        var arrived = state.Arrived
            .Where(pair => filter.Areas.Any(area => AbilityCardFilterAreas.AreaType(filter, area) == pair.Value.Type
                && (pair.Value.Player < 0 || pair.Value.Player == AbilityCardFilterAreas.Player(filter, area, context))))
            .OrderBy(pair => pair.Key)
            .Select(pair => context.World.Cards[pair.Key])
            .Where(card => AbilityCardFilterAreas.KeepsOutsidePlay(filter, card, context));
        return [.. AbilityCardFilterAreas.Open(filter, context)
            .Where(card => !state.Departed.Contains(card.ObjectId) && !state.Arrived.ContainsKey(card.ObjectId))
            .Concat(arrived)];
    }

    /// <summary>The cards a selection outside play selects once the ability's earlier steps have resolved.</summary>
    /// <remarks>
    /// Admission asks before any step resolves. Where no earlier step can change the areas read,
    /// the board answers; otherwise every card some projected board holds there is a candidate.
    /// </remarks>
    internal static IReadOnlyList<Card> AfterPriorSteps(AbilityCardFilter filter, AbilityAdmissionContext context)
    {
        AbilityCardFilterAreas.RequireBeneathUnchanged(filter, context);
        var prior = context.Reachability.PriorSteps;
        var areas = AbilityCardFilterAreas.OpenAreasRead(filter).ToHashSet();
        if (prior.Count == 0 || !AbilityRuntimeQueries.EffectsMayChangeAnyArea(prior, areas, context))
            return AbilityCardFilterAreas.Open(filter, context.Query);
        var states = new AbilityAreaProjection(prior, [], areas, context, 1)
            .TraceSequence(prior, [new AreaProjectionState(context)]);
        return [.. states.SelectMany(state => Cards(filter, state, context.Query)).DistinctBy(card => card.ObjectId)];
    }

    /// <summary>The discard pile a discarded card goes to: its owner's, or the encounter discard pile.</summary>
    /// <remarks>rr:discard: a discarded card is placed in its owner's discard pile.</remarks>
    internal static (DeckType Type, int Player) DiscardPileOf(Card card) =>
        card.Owner < 0 ? (DeckType.EncounterDiscardPile, -1) : (DeckType.DiscardPile, card.Owner);

    /// <summary>The open area a move puts a card into, or null when the projection does not follow it there.</summary>
    internal static (DeckType Type, int Player)? Destination(AbilityEffect.MoveCard move, Card card, AbilityAdmissionContext context) =>
        move.To switch
        {
            AbilityMoveDestination.OwnerDiscardPile => DiscardPileOf(card),
            AbilityMoveDestination.OwnerHand when card.Owner >= 0 => (DeckType.HandsArea, card.Owner),
            AbilityMoveDestination.YourHand => (DeckType.HandsArea, AbilityCardQueries.Resolver(context.Query)),
            // An open declared area. The projection knows an area by its kind alone, so a card
            // arriving in one declared pile is a candidate of every declared pile of that kind:
            // wider than the move and never narrower.
            AbilityMoveDestination.Declared when move.Position is null => (move.DeclaredArea!.Type, -1),
            _ => null,
        };
}

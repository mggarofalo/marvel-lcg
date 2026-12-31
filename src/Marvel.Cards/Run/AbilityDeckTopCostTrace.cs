using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>What discarding the top of the resolving player's deck as a cost leaves, as far as it is public.</summary>
/// <remarks>
/// Which card is discarded is hidden (rr:deck); how many cards each deck and pile holds is not.
/// So the trace follows counts alone. A deck that keeps a card puts that many unnamed cards in
/// its owner's discard pile. rr:player-deck.1: "If a player deck empties, the player shuffles
/// their discard pile to make a new deck. That player immediately deals themself one facedown
/// encounter card from the top of the encounter deck"; rr:player-deck.3 stops the discard there.
/// rr:encounter-deck.1: "If the encounter deck is empty, the encounter discard pile is
/// immediately shuffled to create a new encounter deck. When this occurs, place an acceleration
/// token". A pile made into a deck holds no card, whatever it held.
/// </remarks>
internal static class AbilityDeckTopCostTrace
{
    /// <summary>Traces the cost and returns the facts it changes that the trace does not follow.</summary>
    internal static AbilityFacts Trace(
        AbilityEffect.DiscardTop top, AbilityAdmissionContext context, AreaProjectionState state, AbilityUnnamedArrivals unnamed)
    {
        int player = AbilityCardQueries.Resolver(context.Query);
        var world = context.World;
        int held = world.Seats[player].Deck.Cards.Count;
        // A cost that cannot be paid leaves nothing to know.
        int taken = AbilityCostShape.Count(top.Count);
        if (held < taken) return AbilityFacts.Everything;
        var pile = world.AreaOf(DeckType.DiscardPile, PlayArea.Of(player), cardOwner: player);
        if (held > taken)
        {
            unnamed.Arrive((pile.Type, player), taken);
            return AbilityFacts.None;
        }
        Empty(pile, player, state, unnamed);
        return DealEncounterCard(world, player, state, unnamed);
    }

    // The dealt card waits facedown among its player's dealt encounter cards, unnamed. The
    // acceleration token a new encounter deck places is not followed.
    private static AbilityFacts DealEncounterCard(World world, int player, AreaProjectionState state, AbilityUnnamedArrivals unnamed)
    {
        var deck = EncounterRouting.Deck(world);
        var pile = EncounterRouting.Discard(world);
        // rr:encounter-deck: with no card to make a new deck from, the game ends.
        if (deck.Cards.Count == 0 || deck.Cards.Count == 1 && Held(pile, -1, state, unnamed) == 0) return AbilityFacts.Everything;
        unnamed.Arrive((DeckType.DealtEncounterCardsDeck, player), 1);
        if (deck.Cards.Count > 1) return AbilityFacts.None;
        Empty(pile, -1, state, unnamed);
        return AbilityFacts.Tokens;
    }

    private static long Held(Area pile, int player, AreaProjectionState state, AbilityUnnamedArrivals unnamed) =>
        pile.Cards.Count(card => !state.Departed.Contains(card.ObjectId))
        + state.Arrived.Values.Count(area => area == (pile.Type, player))
        + unnamed.In((pile.Type, player));

    private static void Empty(Area pile, int player, AreaProjectionState state, AbilityUnnamedArrivals unnamed)
    {
        foreach (var card in pile.Cards) state.Departed.Add(card.ObjectId);
        foreach (int arrived in state.Arrived.Where(pair => pair.Value == (pile.Type, player)).Select(pair => pair.Key).ToList())
        {
            state.Arrived.Remove(arrived);
            state.Departed.Add(arrived);
        }
        unnamed.Empty((pile.Type, player));
    }
}

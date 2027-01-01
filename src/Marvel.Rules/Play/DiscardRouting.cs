using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>Which pile a discarded card goes to.</summary>
internal static class DiscardRouting
{
    /// <summary>The pile a card is discarded to from where it lies.</summary>
    /// <param name="world">The board.</param>
    /// <param name="card">The card being discarded.</param>
    public static Area PileFor(World world, Card card)
    {
        if (card.Area.Type == DeckType.StatusArea) return world.AreaOf(DeckType.RemovedArea);
        // rr:ownership-and-control.7.2: "removed from the game if that player
        // is no longer in the game". Elimination removes their discard pile.
        // Cards still in that owner's area follow elimination step 4 before step 5 removes them.
        if (card.Owner >= 0 && world.Seats[card.Owner].Eliminated
            && world.GameAreaOf(PlayArea.Of(card.Owner)) is null)
            return world.AreaOf(DeckType.RemovedArea);
        if (InvocationDeck.ForCard(world, card) is { } invocation) return invocation.Discard;
        if (AuxiliaryDeck.UsesSideSchemeDiscard(world, card))
            return world.AreaOf(DeckType.SideSchemeDiscardPile);
        if (DeclaredAreaMoves.DiscardPileFor(world, card) is { } declared) return declared;
        if (card.Owner < 0) return world.EncounterTopology is { } topology
            ? topology.ForCard(card).Discard
            : world.AreaOf(DeckType.EncounterDiscardPile);
        return world.AreaOf(DeckType.DiscardPile,
            PlayArea.Of(card.Owner), cardOwner: card.Owner);
    }
}

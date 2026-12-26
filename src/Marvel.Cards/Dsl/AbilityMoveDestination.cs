namespace Marvel.Cards.Dsl;

/// <summary>The area a moved card goes to.</summary>
/// <remarks>
/// <c>rr:ownership-and-control</c>: "A card's owner is the player whose deck
/// contained the card at the start of setup." An owner's area is found from each
/// moved card; a "your" area is the resolving player's.
/// </remarks>
public enum AbilityMoveDestination
{
    /// <summary>The out-of-play removed-from-the-game area (<c>rr:removed-from-the-game</c>).</summary>
    RemovedFromGame,
    /// <summary>The resolving player's hand.</summary>
    YourHand,
    /// <summary>Each moved card's owner's hand.</summary>
    OwnerHand,
    /// <summary>Each moved card's owner's discard pile, without discarding it.</summary>
    OwnerDiscardPile,
    /// <summary>The resolving player's deck.</summary>
    YourDeck,
    /// <summary>Each moved card's owner's player deck.</summary>
    OwnerDeck,
    /// <summary>The scenario's encounter deck.</summary>
    EncounterDeck,
}

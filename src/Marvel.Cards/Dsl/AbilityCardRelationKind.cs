namespace Marvel.Cards.Dsl;

/// <summary>What a relation of the general card selector asks of a candidate against the cards its reference names.</summary>
/// <remarks>
/// The set is closed and ours; the characteristic each member compares is a rule's. A card's set
/// is the one it is printed in (rr:encounter-set, rr:identity-specific-card.2), and a card
/// printed in no set is in none: it shares a set with no card. A copy is rr:copy's: "any other
/// card that shares the same title and subtitle (if any)", read from what is printed. A relation
/// that keeps the cards sharing a characteristic keeps none when its reference names no card, and
/// one that leaves them out then keeps every card.
/// </remarks>
public enum AbilityCardRelationKind
{
    /// <summary>Keep a card printed in the set of at least one of the referenced cards.</summary>
    SameSet,

    /// <summary>Keep a card that is a copy of at least one of the referenced cards; a card is a copy of itself.</summary>
    SameCopy,

    /// <summary>Keep a card printed in the set of none of the referenced cards.</summary>
    NotSameSet,

    /// <summary>Keep a card that is a copy of none of the referenced cards.</summary>
    NotSameCopy,

    /// <summary>Keep a card in play that none of the referenced cards is attached to.</summary>
    /// <remarks>
    /// rr:attach-to: an attached card is "placed beneath and slightly overlapped by" the game
    /// element it is attached to. rr:tuck.1: tucked cards "are not considered attached", so a card
    /// stored beneath another never counts.
    /// </remarks>
    NotHosts,

    /// <summary>Keep a card in play that at least one of the referenced cards is attached to.</summary>
    /// <remarks>The same reading of rr:attach-to and rr:tuck.1 as <see cref="NotHosts"/>.</remarks>
    Hosts,
}

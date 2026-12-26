namespace Marvel.Cards.Dsl;

/// <summary>Where in a deck a moved card goes.</summary>
/// <remarks>
/// <c>rr:deck.1</c>: "The order of cards within a deck cannot be altered unless
/// a player is instructed to do so by a game step, game function, or card
/// ability." A move into a deck therefore says where the card goes.
/// </remarks>
public enum AbilityDeckPosition
{
    /// <summary>On top of the deck.</summary>
    Top,
    /// <summary>On the bottom of the deck.</summary>
    Bottom,
    /// <summary>Into the deck, which is then shuffled (<c>rr:shuffle</c>).</summary>
    Shuffled,
}

namespace Marvel.Cards.Binding;

/// <summary>What the slot a row writes a declared area in needs the place to be.</summary>
/// <remarks>
/// <c>rr:deck.1</c>: a deck has an order and a top; an open place has neither for a
/// card to name. The slot decides the use and the binding checks the declaration
/// against it. The two names are the engine's choice.
/// </remarks>
public enum AbilityAreaUse
{
    /// <summary>A deck: its top card is taken, or cards are shuffled into it.</summary>
    Deck,

    /// <summary>An open place, a pile or a discard pile: its cards are selected, or a card is put there.</summary>
    Open,
}

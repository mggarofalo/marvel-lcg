namespace Marvel.Rules.State;

/// <summary>What a declared area is: the closed set a declaration chooses from.</summary>
/// <remarks>
/// The two members are the engine's reading of the places rules inserts
/// define. <c>rr:deck.1</c> gives a deck its order; that a pile has no order a
/// card can name is the engine's choice, since no rule orders one.
/// </remarks>
public enum AreaKind
{
    /// <summary>Ordered and concealed: a card entering it is turned facedown, and the last card is the top.</summary>
    Deck,

    /// <summary>Open to every player: a card entering it is turned faceup.</summary>
    Pile,
}

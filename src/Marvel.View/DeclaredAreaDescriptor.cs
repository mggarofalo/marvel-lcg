namespace Marvel.View;

/// <summary>One declared place this game brings, whether or not a card has reached it yet.</summary>
/// <remarks>
/// The declaration is public: it is setup data every player can read. A client
/// titles the place from <see cref="Name"/> and can draw it while it is empty.
/// The <see cref="Kind"/> spellings are the engine's choice.
/// </remarks>
/// <param name="Id">The id setup data declares the place by.</param>
/// <param name="Name">The printed name, without a leading lowercase article.</param>
/// <param name="Article">The article written before the name in a sentence, or null when the name carries its own.</param>
/// <param name="Kind"><c>deck</c>, <c>pile</c> or <c>discardPile</c>.</param>
/// <param name="Owner">The seat whose play area holds it, or -1 for a shared place.</param>
/// <param name="Area">The runtime area's id once the game has made it, otherwise null.</param>
/// <param name="PairedWith">A deck's discard pile id, or a discard pile's deck id; null for an unpaired place.</param>
public sealed record DeclaredAreaDescriptor(
    string Id, string Name, string? Article, string Kind, int Owner, int? Area, string? PairedWith)
{
    /// <summary>A deck: ordered and concealed.</summary>
    public const string Deck = "deck";

    /// <summary>A pile: open to every player.</summary>
    public const string Pile = "pile";

    /// <summary>The open discard pile paired with a deck.</summary>
    public const string DiscardPile = "discardPile";
}

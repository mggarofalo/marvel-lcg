using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

/// <summary>A declared area a card row names with <c>{"area": id}</c>.</summary>
/// <remarks>
/// <c>rr:in-play-and-out-of-play.4</c>: "Card abilities only interact with, and can only
/// target, cards that are in play, unless the ability text specifically refers to an
/// out-of-play area or element." The id is the row's data, as a title is: the lowering
/// compares it with nothing. A book lowered beside the setup dataset's declarations
/// carries the declaration the id names; one lowered alone carries none, and cannot be
/// phrased or run. Which of a deck and its discard pile the id names is the
/// declaration's to say (<see cref="AreaDeclaration.TypeOf"/>).
/// </remarks>
/// <param name="Id">The id the row writes.</param>
/// <param name="Declaration">The declaration that holds the id, or null in a book lowered without one.</param>
public sealed record AbilityDeclaredArea(string Id, AreaDeclaration? Declaration)
{
    /// <summary>The declaration, which a book that reaches a game always carries.</summary>
    /// <exception cref="InvalidOperationException">The book was lowered without declarations.</exception>
    public AreaDeclaration Bound => Declaration
        ?? throw new InvalidOperationException($"declared area '{Id}' is not bound to a declaration");

    /// <summary>The kind of place the id names: a declared deck, pile or discard pile.</summary>
    public DeckType Type => Bound.TypeOf(Id);

    /// <summary>The place as a sentence names it: "the side-scheme deck".</summary>
    public string Phrase => Bound.NameInSentence(Id);
}

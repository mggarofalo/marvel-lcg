namespace Marvel.Rules.State;

/// <summary>
/// An out-of-play place that setup data declares by name, as the engine holds it.
/// </summary>
/// <remarks>
/// <para>
/// <c>rr:in-play-and-out-of-play.4</c>: "Card abilities only interact with, and
/// can only target, cards that are in play, unless the ability text specifically
/// refers to an out-of-play area or element." A declared area is such a place:
/// a rules insert defines it and a card reaches it only by naming it.
/// </para>
/// <para>
/// The id is data. The engine compares it with nothing but another id; what the
/// place does is decided by <see cref="Kind"/>, <see cref="Scope"/> and the
/// other facts here, each from a closed set. That a place is described by these
/// facts rather than by a type of its own is the engine's choice.
/// </para>
/// </remarks>
/// <param name="Id">The id setup data and the digest spell the place by.</param>
/// <param name="Name">The printed name, without a leading lowercase article.</param>
/// <param name="Kind">Whether the place is a deck or a pile.</param>
/// <param name="Scope">Whose the place is.</param>
public sealed record AreaDeclaration(string Id, string Name, AreaKind Kind, AreaScope Scope)
{
    /// <summary>The article written before <see cref="Name"/> in a sentence, or null when the name carries its own.</summary>
    public string? Article { get; init; }

    /// <summary>The discard pile paired with a deck, or null.</summary>
    public DeclaredDiscardPile? DiscardPile { get; init; }

    /// <summary>The kind of place the area with this id is.</summary>
    /// <param name="id">This declaration's id or its discard pile's.</param>
    public DeckType TypeOf(string id)
    {
        if (id == Id)
        {
            return Kind == AreaKind.Deck ? DeckType.DeclaredDeck : DeckType.DeclaredPile;
        }

        return DiscardPile is { } pile && id == pile.Id
            ? DeckType.DeclaredDiscardPile
            : throw new ArgumentException($"'{id}' is not an id of the declared area '{Id}'", nameof(id));
    }

    /// <summary>The place with this id as a sentence names it: its article, when it has one, then its printed name.</summary>
    /// <param name="id">This declaration's id or its discard pile's.</param>
    public string NameInSentence(string id)
    {
        var (name, article) = TypeOf(id) == DeckType.DeclaredDiscardPile
            ? (DiscardPile!.Name, DiscardPile.Article)
            : (Name, Article);
        return article is null ? name : article + " " + name;
    }

    /// <summary>The printed name of the place with this id, without its article.</summary>
    /// <param name="id">This declaration's id or its discard pile's.</param>
    public string NameOf(string id) =>
        TypeOf(id) == DeckType.DeclaredDiscardPile ? DiscardPile!.Name : Name;
}

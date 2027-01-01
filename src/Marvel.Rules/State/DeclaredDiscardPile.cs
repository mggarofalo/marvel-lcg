namespace Marvel.Rules.State;

/// <summary>The discard pile a declared deck is paired with.</summary>
/// <param name="Id">The id setup data and the digest spell the pile by.</param>
/// <param name="Name">The printed name, without a leading lowercase article.</param>
/// <param name="Receives">Which discarded cards the pile takes instead of their ordinary pile.</param>
/// <param name="Article">The article written before <paramref name="Name"/> in a sentence, or null when the name carries its own.</param>
public sealed record DeclaredDiscardPile(string Id, string Name, DiscardReceives Receives, string? Article = null);

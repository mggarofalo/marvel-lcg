using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Whether a card is a copy of another.</summary>
/// <remarks>
/// rr:copy: "A copy of a card is defined by title. A second copy of a card is any other card that
/// shares the same title and subtitle (if any), regardless of card's type, text, artwork, or any
/// other differing characteristics between the cards."
/// </remarks>
internal static class AbilityCardCopies
{
    /// <summary>Whether two cards are copies of one card: their printed titles and subtitles are equal.</summary>
    /// <remarks>It is reflexive: a card is a copy of itself, and "another copy" is said with <c>except</c>.</remarks>
    internal static bool IsCopy(ICardFacts facts, Card one, Card other) => IsCopy(facts, one.FaceId, other.FaceId);

    /// <summary>Whether two faces print the same title and subtitle.</summary>
    internal static bool IsCopy(ICardFacts facts, string face, string other) =>
        string.Equals(facts.Title(face), facts.Title(other), StringComparison.Ordinal)
        && string.Equals(facts.Subtitle(face), facts.Subtitle(other), StringComparison.Ordinal);
}

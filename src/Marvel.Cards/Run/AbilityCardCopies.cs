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
    internal static bool IsCopy(ICardFacts facts, Card one, Card other) =>
        string.Equals(facts.Title(one.FaceId), facts.Title(other.FaceId), StringComparison.Ordinal)
        && string.Equals(facts.Subtitle(one.FaceId), facts.Subtitle(other.FaceId), StringComparison.Ordinal);
}

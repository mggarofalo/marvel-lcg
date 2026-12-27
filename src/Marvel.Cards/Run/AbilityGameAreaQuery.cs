using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Scenario references that resolve within the game area of the card making them.</summary>
/// <remarks>
/// <para>
/// pack:mc11:game-areas: "Cards and components in one game area cannot affect
/// another game area". MARVEL-894 (Q2) reads "Kang" on the Kang scenario's
/// encounter cards as the Kang villain in that card's game area (ruling
/// 5ecfc71ddff64d39 keeps a Kang boost local), and (Q4) "each obligation in
/// play" as the obligations in that game area. Immortus's "while a minion is in
/// play" is read the same way (Q17), as a minion in his game area.
/// </para>
/// <para>
/// Every answer comes from <see cref="Places.CanAffect(World, Card, Card)"/> and nowhere else, so an
/// ordinary game, which has one game area holding every play area, reads the
/// whole table. While the table is split, a side scheme revealed by a player
/// enters that player's game area (MARVEL-894 Q15), and a card in no game area
/// reaches every area, as 2B does. More than one villain in reach raises rather
/// than choosing.
/// </para>
/// </remarks>
internal static class AbilityGameAreaQuery
{
    /// <summary>Every obligation in play in the source's game area, in object-id order.</summary>
    /// <remarks>
    /// rr:obligation.5 puts a revealed obligation in its player's play area, so an
    /// obligation is in play exactly while it is in a player's obligations area.
    /// </remarks>
    internal static IReadOnlyList<Card> Obligations(AbilityQueryContext cast)
    {
        var anchor = Anchor(cast);
        return [.. cast.World.Cards.Where(card => card.Area.Type == DeckType.ObligationsArea
            && Places.CanAffect(cast.World, anchor, card))];
    }

    /// <summary>Every minion in play in the source's game area, in object-id order.</summary>
    /// <remarks>
    /// rr:minion: "If a minion enters play, it engages the player who is
    /// revealing the card [...]", so a minion is in play exactly while it is in
    /// an engaged-enemies area.
    /// </remarks>
    internal static IReadOnlyList<Card> Minions(AbilityQueryContext cast)
    {
        var anchor = Anchor(cast);
        // rr:minion.3 activates the minions engaged with a player; nothing else is
        // engaged in admitted content, so the kind test mirrors the ordinary
        // minions query and is not otherwise observable today.
        return [.. cast.World.Cards.Where(card => card.Area.Type == DeckType.EngagedEnemiesArea
            && EffectiveCards.Kind(card, cast.World.Facts) == CardKind.Minion
            && Places.CanAffect(cast.World, anchor, card)).OrderBy(card => card.ObjectId)];
    }

    // The activating enemy's place stands for a faceup boost card's (CardReferences.Referrer).
    private static Card Anchor(AbilityQueryContext cast) => CardReferences.Referrer(cast.World, cast.Source);
}

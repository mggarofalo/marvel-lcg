namespace Marvel.Rules.State;

/// <summary>Which card a reference such as "the main scheme" or "the villain" means.</summary>
/// <remarks>
/// These answer the same question as <see cref="Places"/> — what a card's own
/// text reaches by where it is — for references that name one card rather
/// than a set.
/// </remarks>
public static class CardReferences
{
    /// <summary>The card whose place stands for a referring card's when the table is split.</summary>
    /// <remarks>
    /// A faceup boost card sits in the villain's play area, which a split table
    /// leaves in no game area. rr:boost-boost-icon: "each boost card on the enemy
    /// is turned face up", so the activating enemy's place stands for it. That
    /// anchoring is our reading; ruling 5ecfc71ddff64d39 treats a boost as
    /// belonging to the activation's game area.
    /// </remarks>
    /// <param name="world">The world.</param>
    /// <param name="source">The card whose text refers to a card.</param>
    public static Card Referrer(World world, Card source)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(source);
        return source.Area.Type == DeckType.BoostingArea && world.Activation is { } activation
            ? world.Cards[activation.Enemy] : source;
    }

    /// <summary>The one card of this type that a card's text refers to, or <c>null</c>.</summary>
    /// <remarks>
    /// <para>
    /// "The main scheme" names one card, and in an ordinary game there is one,
    /// so the first such card in play is the answer. While the table is split
    /// into game areas there is one per game area, and
    /// <c>pack:mc11:game-areas</c> settles which: "Cards and components in one
    /// game area cannot affect another game area". So the card in the
    /// referring card's own game area (<see cref="Referrer"/>) is the answer,
    /// and a card in another game area never is.
    /// </para>
    /// <para>
    /// A central card in no game area — Kang's 2B, "active for all players"
    /// (<c>pack:mc11:areas</c>) — is reachable from everywhere. Preferring the
    /// referring card's own game area to it is our choice: no rule ranks them.
    /// A referring card in no game area reaches every such card, and which of
    /// several it means no rule settles, so that raises.
    /// </para>
    /// </remarks>
    /// <param name="world">The world.</param>
    /// <param name="type">What kind of place to look in.</param>
    /// <param name="source">The card whose text refers to the card.</param>
    public static Card? TheCardIn(World world, DeckType type, Card source)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(source);
        var home = Places.GameAreaOf(world, Referrer(world, source));
        var first = world.Areas.Where(area => area.Type == type && area.Cards.Count > 0)
            .Select(area => area.Cards[0]).ToList();
        if (home is null)
        {
            return first.Count > 1
                ? throw new Play.RulesNotImplementedException(
                    $"'{source.FaceId}' refers to one card from outside every game area, and {first.Count} are in reach")
                : first.FirstOrDefault();
        }

        return first.FirstOrDefault(card => ReferenceEquals(Places.GameAreaOf(world, card), home))
            ?? first.FirstOrDefault(card => Places.GameAreaOf(world, card) is null);
    }
}

namespace Marvel.Rules.State;

/// <summary>Places cards at a specified end of an area's ordered contents.</summary>
public static class CardPlacement
{
    /// <summary>Moves a card to the bottom without shuffling or changing the other cards' order.</summary>
    public static void MoveToBottom(Card card, Area destination)
    {
        World.MoveToTop(card, destination);
        // Engine choice: bottom-first storage gives the landing index zero.
        destination.Replace(new[] { card }.Concat(destination.Cards.Where(other => other != card)).ToArray());
    }

    /// <summary>Puts a card on top of an area to arrange a board, not to play a game.</summary>
    /// <remarks>
    /// A scene or a test lays a board out directly, and may lay a card that was
    /// in play into a discard pile without any discard having happened. A game
    /// path never may: it uses <see cref="World.MoveToTop"/>, which refuses that
    /// move. That this entry exists, and that only scene arrangement calls it,
    /// is the engine's choice; no rule describes arranging a board.
    /// </remarks>
    /// <param name="card">The card.</param>
    /// <param name="destination">Where the scene puts it.</param>
    public static void Arrange(Card card, Area destination) => Place(card, destination);

    /// <summary>Whether this move takes a card in play into a discard pile.</summary>
    internal static bool IsDiscardFromPlay(Card card, Area destination) =>
        DeckTypes.IsInPlay(card.Area.Type) && DeckTypes.IsDiscardPile(destination.Type);

    /// <summary>Takes a card out of its area and puts it on top of another.</summary>
    /// <remarks>
    /// The move itself, without the rule about which moves a game may make.
    /// <see cref="World.MoveToTop"/> applies that rule first; the discard and
    /// scene arrangement are the two callers that reach a discard pile from play.
    /// </remarks>
    internal static void Place(Card card, Area destination)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(destination);
        destination.ValidateCanAcceptCards(card);

        // `rr:removed-from-the-game.2`: this is a terminal game state, not a
        // set-aside pile. Effects that may later retrieve a card use
        // AsideDeck instead.
        if (card.Area.Type == DeckType.RemovedArea)
        {
            throw new InvalidOperationException(
                $"card {card.ObjectId} was removed from the game and cannot reenter it");
        }

        card.Area.Remove(card);
        destination.Append(card);
    }
}

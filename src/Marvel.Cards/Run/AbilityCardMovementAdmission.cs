using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;

namespace Marvel.Cards.Run;

/// <summary>Which selected cards a <c>moveCard</c> can move, without predicting or committing the move.</summary>
internal static class AbilityCardMovementAdmission
{
    /// <summary>The selected cards the move can move now.</summary>
    internal static IEnumerable<Card> Movable(AbilityEffect.MoveCard move, AbilityAdmissionScope cast) =>
        Selected(move, cast).Where(card => CanMove(move, card, cast));

    /// <summary>The cards the move names: every selected card, or the one it selects.</summary>
    internal static IReadOnlyList<Card> Selected(AbilityEffect.MoveCard move, AbilityAdmissionScope cast) =>
        move.Each ? Every(move.Cards, cast) : Find(move.Cards, cast) is { } card ? [card] : [];

    /// <summary>Whether the move can move a card now, without reading a hidden one.</summary>
    /// <remarks>
    /// A deck top or a random hand card is known here only by how many there are. A
    /// hidden card that turns out unable to move is a move that cannot be made
    /// (<c>rr:move.2</c>) when it is taken.
    /// </remarks>
    private static bool MovesACard(AbilityEffect.MoveCard move, AbilityAdmissionScope cast) =>
        HasDestination(move, cast) && !StaysInPlace(move, cast) && (AbilityTakenCardsAdmission.ReadOnTake(move.Cards)
            ? AbilityTakenCardsAdmission.Available(move.Cards, cast, move.Each) > 0 : Movable(move, cast).Any());

    private static bool StaysInPlace(AbilityEffect.MoveCard move, AbilityAdmissionScope cast) =>
        StaysInPlace(move, () => cast.World.Seats[Seat(AbilityPlayer.You, cast)].Deck.Cards.Count);

    /// <summary>Whether the move would leave its card where it already is.</summary>
    /// <remarks>
    /// <c>rr:move.1</c>: "When an element moves, it cannot move to its same (current)
    /// placement." The top card of a one-card deck is already its bottom, and alone in
    /// it once shuffled. Admission and execution both ask this.
    /// </remarks>
    internal static bool StaysInPlace(AbilityEffect.MoveCard move, Func<int> yourDeckCount) =>
        move.Cards is AbilityCardSelection.TopOf { Deck: AbilityDeck.Yours }
        && move.To == AbilityMoveDestination.YourDeck
        && yourDeckCount() <= 1;

    /// <summary>Whether shuffling the destination can change it when no card joins it.</summary>
    /// <remarks>
    /// <c>rr:shuffle</c>: shuffling is "randomizing the contents of a deck", which a deck
    /// of fewer than two cards does not have to randomise, so <c>rr:target.3</c> finds
    /// nothing such a shuffle affects. An owner's deck is named only by the card that
    /// moves, so a shuffle into one is judged by that card alone, which is our choice.
    /// </remarks>
    private static bool ShuffleCanChange(AbilityEffect.MoveCard move, AbilityAdmissionScope cast) => move.To switch
    {
        AbilityMoveDestination.YourDeck => cast.World.Seats[Seat(AbilityPlayer.You, cast)].Deck.Cards.Count > 1,
        AbilityMoveDestination.EncounterDeck => EncounterRouting.Deck(cast.World).Cards.Count > 1,
        AbilityMoveDestination.Declared => AbilityDeclaredAreas.Cards(cast.World, move.DeclaredArea!).Count > 1,
        _ => true,
    };

    // rr:move.2: a move onto another card needs that card in play, as its execution does.
    private static bool HasDestination(AbilityEffect.MoveCard move, AbilityAdmissionScope cast) =>
        move.Host is not { } host || Find(host, cast) is { } card && DeckTypes.IsInPlay(card.Area.Type);

    /// <summary>Whether the move changes the game: a shuffle does even when it moves no card.</summary>
    internal static bool HasEffect(AbilityEffect.MoveCard move, AbilityAdmissionScope cast) =>
        MovesACard(move, cast) || move.Position == AbilityDeckPosition.Shuffled && ShuffleCanChange(move, cast);

    /// <summary>The move's targets: the cards it can move.</summary>
    /// <remarks>
    /// <c>rr:shuffle</c>: shuffling randomises the deck whether or not a card
    /// joined it, so a shuffled move that can change its deck needs no target and
    /// lends none to a sibling. One that can change nothing has no valid target.
    /// </remarks>
    internal static TargetLegality Target(AbilityEffect.MoveCard move, AbilityAdmissionScope cast) =>
        move.Position == AbilityDeckPosition.Shuffled
            ? HasEffect(move, cast) ? TargetLegality.None : TargetLegality.Invalid
            : MovesACard(move, cast) ? TargetLegality.Valid : TargetLegality.Invalid;

    /// <summary>Full when the move can move a selected card, otherwise none.</summary>
    internal static AdmissionResolution Resolution(AbilityEffect.MoveCard move, AbilityAdmissionScope cast) =>
        HasEffect(move, cast) ? AdmissionResolution.Full : AdmissionResolution.None;

    /// <summary>The area types the move can put a card into.</summary>
    internal static DeckType[] Destinations(AbilityEffect.MoveCard move) => move.To switch
    {
        AbilityMoveDestination.RemovedFromGame => [DeckType.RemovedArea],
        AbilityMoveDestination.YourHand or AbilityMoveDestination.OwnerHand => [DeckType.HandsArea],
        AbilityMoveDestination.OwnerDiscardPile => [DeckType.DiscardPile],
        AbilityMoveDestination.YourDeck => [DeckType.PlayerDeck],
        // rr:ownership-and-control.7.2: an eliminated owner's cards are removed from the game instead.
        AbilityMoveDestination.OwnerDeck => [DeckType.PlayerDeck, DeckType.RemovedArea],
        AbilityMoveDestination.EncounterDeck => [DeckType.EncounterDeck],
        AbilityMoveDestination.Beneath => [DeckType.BeneathCardsPile],
        AbilityMoveDestination.AttachedTo => [DeckType.UpgradesArea],
        // A deck may be empty beside its discard pile once a card leaves; the entry refills it.
        AbilityMoveDestination.Declared => move.DeclaredArea!.Bound.DiscardPile is null
            ? [move.DeclaredArea.Type] : [DeckType.DeclaredDeck, DeckType.DeclaredDiscardPile],
        _ => throw new InvalidOperationException("Unknown compiled move destination"),
    };

    // rr:move.2: "If there is no valid source or destination for a move, the move cannot be made."
    // An owner's area needs an owning player; a side scheme that cannot leave play cannot move;
    // a card cannot go beneath or onto itself.
    private static bool CanMove(AbilityEffect.MoveCard move, Card card, AbilityAdmissionScope cast) => move.To switch
    {
        AbilityMoveDestination.Beneath or AbilityMoveDestination.AttachedTo =>
            Find(move.Host!, cast) != card && SideSchemeDeparture.Allowed(cast.World, card),
        AbilityMoveDestination.RemovedFromGame => CanRemoveByEffect(move.Cards, cast, card),
        AbilityMoveDestination.OwnerHand or AbilityMoveDestination.OwnerDiscardPile or AbilityMoveDestination.OwnerDeck =>
            card.Owner >= 0 && SideSchemeDeparture.Allowed(cast.World, card),
        _ => SideSchemeDeparture.Allowed(cast.World, card),
    };
}

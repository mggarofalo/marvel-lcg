using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers <c>moveCard</c>: move selected cards to one area.</summary>
/// <remarks>
/// <c>rr:move</c>: "Some abilities allow players to move game elements, such as
/// cards". One word names every move between areas; what is moved is a selector
/// and where it goes is a destination, so a new pairing is data. Discarding and
/// putting into play are not moves here: the rules attach leave-play and
/// enter-play consequences to them, and they keep words of their own.
/// <c>card</c> moves the one card selected, as printed "it" does; <c>cards</c>
/// moves each card selected. A destination on another card names its host:
/// <c>beneath</c> stores the card facedown out of play under it
/// (<c>rr:in-play-and-out-of-play.10</c>: "Facedown cards attached to in-play cards
/// are out of play"), and <c>attachedTo</c> attaches it facedown. Both place
/// facedown because every printed placement onto a card so far says so; a faceup
/// one is our refusal until a card prints it. The spelling of the destinations
/// and positions is ours.
/// </remarks>
internal static class AbilityMoveLowering
{
    internal static AbilityEffect.MoveCard Lower(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "card", "cards", "to", "position");
        bool each = fields.ContainsKey("cards");
        if (each == fields.ContainsKey("card"))
            throw location.Error("a move names either the 'card' or the 'cards' it moves");
        var (to, host) = Destination(Required(fields, "to", location), location.Child("to"));
        bool deck = to is AbilityMoveDestination.YourDeck or AbilityMoveDestination.OwnerDeck
            or AbilityMoveDestination.EncounterDeck;
        AbilityDeckPosition? position = fields.TryGetValue("position", out var at)
            ? Position(at, location.Child("position")) : null;
        // rr:deck.1: a card ability that changes a deck says how; any other area has no order to name.
        if (deck && position is null)
            throw location.Error("a move into a deck needs a 'position'");
        if (!deck && position is not null)
            throw location.Child("position").Error("only a move into a deck takes a 'position'");
        // Our choice: the engine places a card on top of or under your deck only; any
        // other deck is shuffled into. Refusing here keeps an unperformable move out of a game.
        if (position is AbilityDeckPosition.Top or AbilityDeckPosition.Bottom && to != AbilityMoveDestination.YourDeck)
            throw location.Child("position").Error("only your deck takes a 'top' or 'bottom' position; another deck is 'shuffled'");
        var cards = Moved(fields, each, location);
        AbilityTakenCardsLowering.RefuseMove(cards, to, position, location.Child("to"));
        return new(cards, to, position, each) { Host = host };
    }

    private static AbilityCardSelection Moved(
        IReadOnlyDictionary<string, AbilityValue> fields, bool each, AbilityLocation location) =>
        each
            ? AbilityTakenCardsLowering.MovedCards(Required(fields, "cards", location), location.Child("cards"))
            : AbilityTakenCardsLowering.MovedCard(Required(fields, "card", location), location.Child("card"));

    /// <summary>Lowers a <c>moveCard</c> cost, which may only return its source to its owner's hand.</summary>
    internal static AbilityCost.ReturnSourceToHand Cost(AbilityValue value, AbilityLocation location)
    {
        var move = Lower(value, location);
        return move is { Cards: AbilityCardSelection.Bound { Binding: AbilityCardBinding.This }, To: AbilityMoveDestination.OwnerHand, Each: false }
            ? new() : throw location.Error("a moveCard cost may only return this card to its owner's hand");
    }

    // A destination on another card names that card: {"beneath": host} or {"attachedTo": host}.
    private static (AbilityMoveDestination To, AbilityCardSelection? Host) Destination(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.Map map) return (Area(value, location), null);
        var node = Operation(map, location);
        var child = location.Child(node.Kind);
        return node.Kind switch
        {
            "beneath" => (AbilityMoveDestination.Beneath, SelectCards(node.Argument, child)),
            "attachedTo" => (AbilityMoveDestination.AttachedTo, SelectCards(node.Argument, child)),
            var name => throw child.Error($"'{name}' is not a supported move destination"),
        };
    }

    private static AbilityMoveDestination Area(AbilityValue value, AbilityLocation location) =>
        Text(value, location) switch
        {
            "removedFromGame" => AbilityMoveDestination.RemovedFromGame,
            "yourHand" => AbilityMoveDestination.YourHand,
            "ownerHand" => AbilityMoveDestination.OwnerHand,
            "ownerDiscardPile" => AbilityMoveDestination.OwnerDiscardPile,
            "yourDeck" => AbilityMoveDestination.YourDeck,
            "ownerDeck" => AbilityMoveDestination.OwnerDeck,
            "encounterDeck" => AbilityMoveDestination.EncounterDeck,
            var name => throw location.Error($"'{name}' is not a supported move destination"),
        };

    private static AbilityDeckPosition Position(AbilityValue value, AbilityLocation location) =>
        Text(value, location) switch
        {
            "top" => AbilityDeckPosition.Top,
            "bottom" => AbilityDeckPosition.Bottom,
            "shuffled" => AbilityDeckPosition.Shuffled,
            var name => throw location.Error($"'{name}' is not a supported deck position"),
        };
}

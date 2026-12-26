using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers the deck top or random hand cards an action takes, and refuses a pairing no action performs.</summary>
/// <remarks>
/// A <c>topOf</c> or <c>atRandom</c> selection is taken unseen by the action that
/// names it, so where its cards come from is known when the book loads.
/// <c>moveCard</c>, <c>discard</c> and <c>reveal</c> take them through one take;
/// each refuses here the sources its own rules forbid, citing the rule or saying
/// the refusal is ours.
/// </remarks>
internal static class AbilityTakenCardsLowering
{
    /// <summary>The card a <c>reveal</c> names.</summary>
    internal static AbilityCardSelection Revealed(AbilityValue value, AbilityLocation location)
    {
        var cards = Taken(value, location);
        // rr:reveal.step.4: "If a player is instructed by card text to reveal an encounter card from
        // the encounter deck or any other game area, this same resolution procedure applies."
        // rr:player-deck: a player's deck "contains the player cards".
        if (cards is AbilityCardSelection.TopOf { Deck: AbilityDeck.Yours })
            throw location.Child("topOf").Error("a reveal takes the top of an encounter, villain or auxiliary deck");
        // A hand holds the cards its player drew, so it holds no encounter card to reveal: our reading.
        if (cards is AbilityCardSelection.AtRandom)
            throw location.Child("atRandom").Error("a reveal takes an encounter card, and a hand holds none");
        return cards ?? SelectCards(value, location);
    }

    /// <summary>The cards a <c>discard</c> takes, if it names a deck top or random hand cards.</summary>
    internal static AbilityCardSelection? Discarded(AbilityValue value, AbilityLocation location)
    {
        var cards = Taken(value, location);
        // rr:encounter-deck.2: a discard from the encounter deck goes on "until the discard condition
        // is met or the encounter deck is empty", so the deck resets after the card is in the discard
        // pile, as discardTop does. A take resets an encounter deck as its card leaves
        // (rr:encounter-deck.3), so a discard does not take one.
        if (cards is AbilityCardSelection.TopOf { Deck: AbilityDeck.Encounter or AbilityDeck.VillainDeckOf })
            throw location.Child("topOf").Error("a discard does not take an encounter deck's top, which resets after the discard");
        // pack:mc10:experimental-weapons-deck places a weapon in the encounter discard pile once it
        // has entered play; where one discarded from its own deck goes is not stated, so this is our refusal.
        if (cards is AbilityCardSelection.TopOf { Deck: AbilityDeck.Auxiliary })
            throw location.Child("topOf").Error("a discard does not take an auxiliary deck's top");
        return cards;
    }

    /// <summary>The cards a <c>moveCard</c> moves: one card, which may be a deck's top.</summary>
    internal static AbilityCardSelection MovedCard(AbilityValue value, AbilityLocation location) =>
        AbilityDeckTopLowering.TryLower(value, location) ?? SelectCards(value, location);

    /// <summary>The cards a <c>moveCard</c> moves: each card selected, which may be random hand cards.</summary>
    internal static AbilityCardSelection MovedCards(AbilityValue value, AbilityLocation location) =>
        AbilityRandomCardsLowering.TryLower(value, location) ?? SelectCards(value, location);

    /// <summary>Refuses a move of taken cards to a place their source forbids.</summary>
    internal static void RefuseMove(
        AbilityCardSelection cards, AbilityMoveDestination to, AbilityDeckPosition? position, AbilityLocation location)
    {
        // rr:ownership-and-control: "The scenario is considered to be the owner of the encounter
        // deck and each encounter card." rr:player-deck: a player's deck "contains the player cards
        // ... owned by the player". A villain's own deck and an auxiliary deck hold encounter cards.
        // A hand and a discard pile that belong to no owner are our choice. Beneath or
        // attached to a card is no player's area, so an encounter card may go there.
        if (cards is AbilityCardSelection.TopOf { Deck: AbilityDeck.Encounter or AbilityDeck.Auxiliary or AbilityDeck.VillainDeckOf }
            && to is not (AbilityMoveDestination.RemovedFromGame or AbilityMoveDestination.EncounterDeck
                or AbilityMoveDestination.Beneath or AbilityMoveDestination.AttachedTo))
            throw location.Error("an encounter card does not move into a player's hand, deck or discard pile");
        // Which deck a card from a villain's own deck is shuffled into is not stated, so a move
        // of one into the encounter deck is our refusal.
        if (cards is AbilityCardSelection.TopOf { Deck: AbilityDeck.VillainDeckOf } && to == AbilityMoveDestination.EncounterDeck)
            throw location.Error("a card from a villain's own deck moves only out of the game");
        // rr:move.1: "When an element moves, it cannot move to its same (current) placement."
        if (cards is AbilityCardSelection.TopOf { Deck: AbilityDeck.Yours }
            && to == AbilityMoveDestination.YourDeck && position == AbilityDeckPosition.Top)
            throw location.Error("the top card of your deck cannot move to the top of your deck");
        // A hand has no order, so rr:move.1 leaves a random card no other place in its own
        // hand; moving one from another player's hand into yours is refused as our choice.
        if (cards is AbilityCardSelection.AtRandom
            && to is AbilityMoveDestination.YourHand or AbilityMoveDestination.OwnerHand)
            throw location.Error("a random hand card does not move into a hand");
    }

    private static AbilityCardSelection? Taken(AbilityValue value, AbilityLocation location) =>
        (AbilityCardSelection?)AbilityDeckTopLowering.TryLower(value, location)
            ?? AbilityRandomCardsLowering.TryLower(value, location);
}

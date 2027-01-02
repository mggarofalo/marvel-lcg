using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers the deck top or random hand cards an action takes, and refuses a pairing no action performs.</summary>
/// <remarks>
/// A <c>topOf</c>, <c>atRandom</c> or out-of-play <c>select</c> selection is taken by
/// the action that names it and read by nothing before, so where its cards come from
/// is known when the book loads.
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
        if (cards is AbilityCardSelection.Filtered { Filter: var filter } && filter.Areas.Any(IsPlayerArea))
            throw location.Child("select").Error("a reveal takes an encounter card, and a player's hand, deck or discard pile holds none");
        RefuseSingleSearch(cards, location);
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
        // Where a card discarded from a declared deck goes is its discard pile's to say, and a deck
        // declared without one has nowhere stated. Taking one is not implemented, which is our refusal.
        if (cards is AbilityCardSelection.TopOf { Deck: AbilityDeck.Declared })
            throw location.Child("topOf").Error("a discard does not take a declared deck's top");
        // rr:discard.3 speaks of cards "discarded from a player's hand or from play", so a discard
        // names cards in the resolving player's hand as it names cards in play, and takes nothing.
        if (cards is AbilityCardSelection.Filtered { Filter.Areas: [AbilitySearchArea.YourHand] }) return null;
        // rr:discard: discarding moves a card "from a non-discard-pile play area to a discard pile",
        // so none is discarded from a discard pile. A discard from a deck by criteria is not
        // implemented, which is our refusal.
        if (cards is AbilityCardSelection.Filtered)
            throw location.Child("select").Error("a discard names cards in play or in your hand");
        return cards;
    }

    /// <summary>The cards a <c>moveCard</c> moves: one card, which may be a deck's top.</summary>
    internal static AbilityCardSelection MovedCard(AbilityValue value, AbilityLocation location)
    {
        var cards = (AbilityCardSelection?)AbilityDeckTopLowering.TryLower(value, location)
            ?? AbilityCardFilterLowering.TryLowerTaken(value, location);
        RefuseSingleSearch(cards, location);
        return cards ?? SelectCards(value, location);
    }

    // rr:search.1: "If a player finds multiple cards that satisfy the criteria of a search, the
    // player chooses among those options." Asking during a take is not implemented, and how many
    // cards a deck holds that match is unknown until it is searched, so a take of one card does
    // not search a deck. In an open area the check knows, and refuses when several match.
    private static void RefuseSingleSearch(AbilityCardSelection? cards, AbilityLocation location)
    {
        if (cards is AbilityCardSelection.Filtered { Filter.ReadsHiddenArea: true })
            throw location.Child("select").Error("a take of one card does not search a deck; the player would choose among what it finds (rr:search.1)");
    }

    /// <summary>The cards a <c>moveCard</c> moves: each card selected, which may be random hand cards or cards outside play.</summary>
    internal static AbilityCardSelection MovedCards(AbilityValue value, AbilityLocation location) =>
        (AbilityCardSelection?)AbilityRandomCardsLowering.TryLower(value, location)
            ?? AbilityCardFilterLowering.TryLowerTaken(value, location) ?? SelectCards(value, location);

    /// <summary>Refuses a move of taken cards to a place their source forbids.</summary>
    internal static void RefuseMove(
        AbilityCardSelection cards, AbilityMoveDestination to, AbilityDeckPosition? position, AbilityLocation location)
    {
        if (cards is AbilityCardSelection.Filtered { Filter: var filter }) RefuseMove(filter, to, position, location);
        // A declared area is the scenario's or one identity's, and which cards it holds is its
        // insert's to say, so a deck's top or a random hand card goes into one; that is ours.
        else if (to != AbilityMoveDestination.Declared) RefuseDeckMove(cards, to, position, location);
    }

    /// <summary>Refuses what a move out of a declared area, or within one, may not do.</summary>
    /// <remarks>
    /// rr:move.1: "When an element moves, it cannot move to its same (current) placement." A
    /// card on top of a declared deck may still be shuffled into it, as one may into your deck.
    /// A card in a declared area may be a player's or the scenario's, which is read when it
    /// moves: it goes to its owner's hand, deck or discard pile, and not into "your" hand or
    /// deck, since whose card it is is not known here. That refusal is ours.
    /// </remarks>
    internal static void RefuseDeclaredMove(
        AbilityCardSelection cards, AbilityMoveDestination to, AbilityDeclaredArea? area, AbilityLocation location)
    {
        var from = cards is AbilityCardSelection.Filtered { Filter.DeclaredArea: { } selected } ? selected : null;
        if (from is not null && from == area)
            throw location.Error("a selected card cannot move to the area it is selected from (rr:move.1)");
        bool declared = from is not null || cards is AbilityCardSelection.TopOf { Deck: AbilityDeck.Declared };
        if (declared && to is AbilityMoveDestination.YourHand or AbilityMoveDestination.YourDeck)
            throw location.Error("a card from a declared area does not move into your hand or deck; its owner's are named instead");
    }

    private static void RefuseDeckMove(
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

    // The same rules for a selection outside play. rr:ownership-and-control: the scenario owns every
    // encounter card, so one does not move into a player's hand, deck or discard pile. rr:move.1: a
    // card cannot move to its same placement, so a selection does not move into an area it reads;
    // into its own deck it may go to the bottom or be shuffled in, which a found card may not already be,
    // and onto the top is our refusal, since the found card may be the top one.
    private static void RefuseMove(
        AbilityCardFilter filter, AbilityMoveDestination to, AbilityDeckPosition? position, AbilityLocation location)
    {
        // A card beneath another, or in a declared area, may be a player's or the scenario's; which
        // is read when it moves.
        if (!filter.Areas.All(area => IsPlayerArea(area) || area is AbilitySearchArea.Beneath or AbilitySearchArea.Declared) && to is AbilityMoveDestination.YourHand or AbilityMoveDestination.OwnerHand
                or AbilityMoveDestination.YourDeck or AbilityMoveDestination.OwnerDeck or AbilityMoveDestination.OwnerDiscardPile)
            throw location.Error("an encounter card does not move into a player's hand, deck or discard pile");
        bool stays = to switch
        {
            AbilityMoveDestination.YourHand or AbilityMoveDestination.OwnerHand => filter.Areas.Contains(AbilitySearchArea.YourHand),
            AbilityMoveDestination.OwnerDiscardPile => filter.Areas.Contains(AbilitySearchArea.YourDiscardPile),
            AbilityMoveDestination.YourDeck or AbilityMoveDestination.OwnerDeck =>
                filter.Areas.Contains(AbilitySearchArea.YourDeck) && position == AbilityDeckPosition.Top,
            AbilityMoveDestination.EncounterDeck => filter.Areas.Contains(AbilitySearchArea.EncounterDeck)
                && position == AbilityDeckPosition.Top,
            _ => false,
        };
        if (stays) throw location.Error("a selected card cannot move to the area it is selected from (rr:move.1)");
    }

    private static bool IsPlayerArea(AbilitySearchArea area) =>
        area is AbilitySearchArea.YourHand or AbilitySearchArea.YourDeck or AbilitySearchArea.YourDiscardPile;

    private static AbilityCardSelection? Taken(AbilityValue value, AbilityLocation location) =>
        (AbilityCardSelection?)AbilityDeckTopLowering.TryLower(value, location)
            ?? (AbilityCardSelection?)AbilityRandomCardsLowering.TryLower(value, location)
            ?? AbilityCardFilterLowering.TryLowerTaken(value, location);
}

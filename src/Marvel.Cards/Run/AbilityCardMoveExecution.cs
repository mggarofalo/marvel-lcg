using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Executes <c>moveCard</c>: each selected card goes to one destination.</summary>
/// <remarks>
/// <c>rr:move.2</c>: "If there is no valid source or destination for a move, the
/// move cannot be made." A selection with no cards moves nothing. Lowering refuses
/// every destination and position this does not perform.
/// </remarks>
internal static class AbilityCardMoveExecution
{
    internal static AbilityDeckAndRevealResult Run(AbilityEffect.MoveCard move, AbilityDeckAndRevealContext context)
    {
        if (move.Host is not null) return AbilityHostedMoveExecution.Run(move, context);
        if (AbilityCardMovementAdmission.StaysInPlace(move, () => context.World.Seats[context.Player].Deck.Cards.Count))
            return new(true, false, null, ImmutableDictionary<string, long>.Empty);
        var cards = AbilityTakenCardsExecution.Take(
            move.Cards, move.Each, context.Expressions, context.Trigger, context.Events).ToArray();
        if (move.To != AbilityMoveDestination.OwnerDiscardPile
            && AbilityHostedDiscards.Of(Leaving(move, cards, context), context.World, context.Trigger) is { } hosted)
            return AbilityHostedDiscards.Waits(hosted);
        var waiting = move.To == AbilityMoveDestination.OwnerDiscardPile ? Waiting(move, cards, context) : null;
        bool applied = Move(move, cards.Where(card => waiting?.Any(pending => pending.Card == card.ObjectId) != true), context);
        if (applied) AbilityTakenCardsExecution.Settle(move.Cards, context.Expressions, context.Trigger, context.Events);
        return new(true, applied, null, ImmutableDictionary<string, long>.Empty) { Discards = waiting is null ? null : [.. waiting] };
    }

    // rr:discard: a move from play into a discard pile is a discard, and rr:interrupt.3.1
    // puts an observed "would" interrupt before it, so the resolver schedules these.
    private static IReadOnlyList<PendingDiscard>? Waiting(
        AbilityEffect.MoveCard move, Card[] cards, AbilityDeckAndRevealContext context)
    {
        foreach (var card in cards) Owner(card, move, context);
        return DiscardReplacement.MayStay(
            CardDiscarding.WatchedAmong(context.World, cards, context.Trigger, Verb(AbilityMoveDestination.OwnerDiscardPile, null)));
    }

    // A card the instruction may not remove from the game stays, and so do its attachments.
    private static IEnumerable<Card> Leaving(AbilityEffect.MoveCard move, Card[] cards, AbilityDeckAndRevealContext context) =>
        move.To != AbilityMoveDestination.RemovedFromGame ? cards
            : cards.Where(card => new AbilitySelectorEvaluation(context.Expressions.Bindings).CanRemove(move.Cards, card));

    internal static bool Move(AbilityEffect.MoveCard move, IEnumerable<Card> cards, AbilityDeckAndRevealContext context)
    {
        switch (move.To, move.Position)
        {
            case (AbilityMoveDestination.RemovedFromGame, null):
                return Each(cards, card => RemoveFromGame(move.Cards, card, context));
            case (AbilityMoveDestination.YourHand, null):
                return Each(cards, card => ToHand(card, context.World.Seats[context.Player].Hand, linked: true, context));
            case (AbilityMoveDestination.OwnerHand, null):
                return Each(cards, card => ToHand(card, context.World.Seats[Owner(card, move, context)].Hand, linked: false, context));
            case (AbilityMoveDestination.OwnerDiscardPile, null):
                return Each(cards, card => ToOwnerDiscard(card, move, context));
            case (AbilityMoveDestination.YourDeck, AbilityDeckPosition.Top or AbilityDeckPosition.Bottom):
                return Each(cards, card => AbilityCardMovementExecution.Relocate(context.World, card, context.World.Seats[context.Player].Deck,
                    context.Trigger, context.Events, Verb(move.To, move.Position), bottom: move.Position == AbilityDeckPosition.Bottom));
            case (AbilityMoveDestination.Declared, null):
                return Each(cards, card => DeclaredAreaMoves.Enter(context.World, card, move.DeclaredArea!.Id,
                    context.Trigger, Verb(move.To, null), context.Events));
            case (AbilityMoveDestination.Declared, AbilityDeckPosition.Shuffled):
                return ShuffleIntoDeclared(cards, move.DeclaredArea!, context);
            case (_, AbilityDeckPosition.Shuffled):
                return AbilityShuffleIntoExecution.Run([.. cards], move.To, context);
            default:
                throw new InvalidOperationException(
                    $"'{context.Source.FaceId}' moves cards to {move.To} at {move.Position?.ToString() ?? "no position"}, which lowering refuses");
        }
    }

    /// <summary>The event verb of a move to <paramref name="to"/>; the spelling is ours.</summary>
    internal static string Verb(AbilityMoveDestination to, AbilityDeckPosition? position) => (to, position) switch
    {
        (AbilityMoveDestination.RemovedFromGame, _) => "Remove_From_Game",
        (AbilityMoveDestination.YourHand, _) => "Add_To_Hand",
        (AbilityMoveDestination.OwnerHand, _) => "Return",
        (AbilityMoveDestination.OwnerDiscardPile, _) => "Return_To_Discard",
        (AbilityMoveDestination.Beneath, _) => "Store_Beneath",
        (AbilityMoveDestination.AttachedTo, _) => "Place",
        (AbilityMoveDestination.Declared, null) => "Place",
        (_, AbilityDeckPosition.Top) => "Place_On_Top",
        (_, AbilityDeckPosition.Bottom) => "Place_On_Bottom",
        _ => "Shuffle_Into",
    };

    // rr:shuffle: "Shuffling is the game function of randomizing the contents of a deck." Every
    // card enters in the order selected, then the deck is shuffled once, whether or not a card
    // joined it; that order is the engine's choice and fixes the draws on the one stream.
    private static bool ShuffleIntoDeclared(IEnumerable<Card> cards, AbilityDeclaredArea deck, AbilityDeckAndRevealContext context)
    {
        bool applied = Each(cards, card => DeclaredAreaMoves.Enter(context.World, card, deck.Id,
            context.Trigger, Verb(AbilityMoveDestination.Declared, AbilityDeckPosition.Shuffled), context.Events));
        bool reordered = AbilityDeclaredAreas.Cards(context.World, deck).Count > 1;
        DeclaredAreaMoves.Shuffle(context.World, deck.Id, context.Trigger, context.Events);
        return applied | reordered;
    }

    private static bool Each(IEnumerable<Card> cards, Func<Card, bool> move)
    {
        bool applied = false;
        foreach (var card in cards) applied |= move(card);
        return applied;
    }

    // rr:ownership-and-control: "A card's owner is the player whose deck contained the card at the start of setup."
    private static int Owner(Card card, AbilityEffect.MoveCard move, AbilityDeckAndRevealContext context) =>
        card.Owner >= 0 && card.Owner < context.World.Seats.Count ? card.Owner
            : throw new RulesNotImplementedException(
                $"'{context.Source.FaceId}' moves card {card.ObjectId} to its owner's {move.To}, but no player owns it");

    private static bool RemoveFromGame(AbilityCardSelection selection, Card card, AbilityDeckAndRevealContext context)
    {
        if (!new AbilitySelectorEvaluation(context.Expressions.Bindings).CanRemove(selection, card)) return false;
        var from = card.Area;
        var removed = context.World.AreaOf(DeckType.RemovedArea);
        Departure.Leave(context.World, card, context.Trigger, context.Events, () =>
        {
            World.MoveToTop(card, removed);
            context.Events.Add(new CardsMoved(Places.Reference(from), Places.Reference(removed),
                [new Landing(card.ObjectId, removed.Cards.Count - 1)])
            { Trigger = context.Trigger, Verb = Verb(AbilityMoveDestination.RemovedFromGame, null) });
        });
        return true;
    }

    // Only a move into your own hand transfers a linked card. A hand conceals what
    // enters it; a card returned from play to its owner keeps the face everyone saw,
    // which is our choice.
    private static bool ToHand(Card card, Area hand, bool linked, AbilityDeckAndRevealContext context)
    {
        bool fromPlay = DeckTypes.IsInPlay(card.Area.Type);
        bool transfers = linked && !Characteristics.IsLost(context.World, card, "linked")
            && context.World.Facts.Attributes(card.FaceId).ContainsKey("Linked");
        if (!AbilityCardMovementExecution.Relocate(context.World, card, hand, context.Trigger, context.Events,
                Verb(linked ? AbilityMoveDestination.YourHand : AbilityMoveDestination.OwnerHand, null))) return false;
        if (transfers) card.TransferLinkedOwnership(context.Player);
        if (!linked && fromPlay) card.TurnFaceUp();
        return true;
    }

    private static bool ToOwnerDiscard(Card card, AbilityEffect.MoveCard move, AbilityDeckAndRevealContext context)
    {
        Owner(card, move, context);
        Discard.Card(context.World, card, context.Trigger, context.Events,
            verb: Verb(AbilityMoveDestination.OwnerDiscardPile, null));
        return true;
    }
}

using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Places a card on the top or bottom of the resolver's deck without consuming randomness.</summary>
internal static class AbilityDeckPlacement
{
    internal static bool Place(Card card, AbilityDeckAndRevealContext context, bool top)
    {
        if (!SideSchemeDeparture.Allowed(context.World, card)) return false;
        var deck = context.World.Seats[context.Player].Deck;
        var from = card.Area;
        var ending = context.World.Effects.PreflightConstantsEnding(card);
        using var departure = ending.Begin();
        if (DeckTypes.IsInPlay(from.Type))
            Discard.Attachments(context.World, card, context.Trigger, context.Events);
        if (top) World.MoveToTop(card, deck);
        else CardPlacement.MoveToBottom(card, deck);
        // Engine choice: the landing index counts from the deck's bottom.
        string verb = AbilityCardMoveExecution.Verb(AbilityMoveDestination.YourDeck,
            top ? AbilityDeckPosition.Top : AbilityDeckPosition.Bottom);
        context.Events.Add(new CardsMoved(Places.Reference(from), Places.Reference(deck),
            [new Landing(card.ObjectId, top ? deck.Cards.Count - 1 : 0)]) { Trigger = context.Trigger, Verb = verb });
        if (from.Host >= 0)
            context.Events.Add(new CardDetached(card.ObjectId, from.Host)
            { Trigger = context.Trigger, Verb = verb });
        ending.Complete(context.Trigger, context.Events);
        return true;
    }
}

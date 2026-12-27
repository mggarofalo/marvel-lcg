using static Marvel.Cards.Run.AbilityCardStateExecution;
using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Executes card effects whose only authority is live card state.</summary>
/// <remarks>The runner retains prompts, agenda continuations, and resolution-ledger
/// bookkeeping. This owner receives immutable expression bindings and emits only
/// committed state changes and semantic events.</remarks>
internal static class AbilityCardMovementExecution
{
    /// <summary>Moves a card into a hand, or onto the top or bottom of a deck, leaving play first if it was in play.</summary>
    /// <returns>Whether the card moved: a side scheme that may not leave play stays.</returns>
    internal static bool Relocate(World world, Card card, Area into, string trigger,
        List<Marvel.Rules.Events.GameEvent> events, string verb, bool bottom = false)
    {
        if (!SideSchemeDeparture.Allowed(world, card)) return false;
        var from = card.Area;
        var ending = world.Effects.PreflightConstantsEnding(card);
        using var departure = ending.Begin();
        if (DeckTypes.IsInPlay(from.Type)) Rules.Play.Discard.Attachments(world, card, trigger, events);
        if (bottom) CardPlacement.MoveToBottom(card, into);
        else World.MoveToTop(card, into);
        // Engine choice: the landing index counts from the area's bottom.
        events.Add(new CardsMoved(Places.Reference(from), Places.Reference(into),
            [new Landing(card.ObjectId, bottom ? 0 : into.Cards.Count - 1)])
        { Trigger = trigger, Verb = verb });
        if (from.Host >= 0)
            events.Add(new CardDetached(card.ObjectId, from.Host)
            { Trigger = trigger, Verb = verb });
        ending.Complete(trigger, events);
        return true;
    }

    internal static void AttachTo(AbilityCardSelection selection, AbilityCardStateContext context)
    {
        var host = Find(selection, context) ?? throw new RulesNotImplementedException(
            $"'{context.Source.FaceId}' attaches to a card that is not there");
        // rr:in-play-and-out-of-play.4: an ability interacts only with cards in play, so a host
        // that has left play since the ability was initiated is passed by. rr:attach-to places the
        // card beneath its host, which is another card.
        if (!DeckTypes.IsInPlay(host.Area.Type) || ReferenceEquals(host, context.Source)) return;
        var from = context.Source.Area;
        var onto = context.World.AreaOf(DeckType.UpgradesArea, host.Area.PlayArea, host.ObjectId, host.Area.CardOwner);
        World.MoveToTop(context.Source, onto);
        context.Events.Add(new CardsMoved(Places.Reference(from), Places.Reference(onto),
            [new Landing(context.Source.ObjectId, onto.Cards.Count - 1)])
        { Trigger = context.Trigger, Verb = "Attach" });
        context.Events.Add(new CardAttached(context.Source.ObjectId, host.ObjectId) { Trigger = context.Trigger, Verb = "Attach" });
    }

}

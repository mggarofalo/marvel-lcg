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
    internal static void MoveToHand(World world, Card card, Area hand, string trigger,
        List<Marvel.Rules.Events.GameEvent> events, string verb, int? linkedOwner = null)
    {
        if (!SideSchemeDeparture.Allowed(world, card)) return;
        var from = card.Area;
        var ending = world.Effects.PreflightConstantsEnding(card);
        using var departure = ending.Begin();
        if (DeckTypes.IsInPlay(from.Type)) Rules.Play.Discard.Attachments(world, card, trigger, events);
        if (linkedOwner is { } owner) card.TransferLinkedOwnership(owner);
        World.MoveToTop(card, hand);
        events.Add(new CardsMoved(Places.Reference(from), Places.Reference(hand),
            [new Landing(card.ObjectId, hand.Cards.Count - 1)])
        { Trigger = trigger, Verb = verb });
        if (from.Host >= 0)
            events.Add(new CardDetached(card.ObjectId, from.Host)
            { Trigger = trigger, Verb = verb });
        ending.Complete(trigger, events);
    }

    internal static void AttachTo(AbilityCardSelection selection, AbilityCardStateContext context)
    {
        var host = Find(selection, context) ?? throw new RulesNotImplementedException(
            $"'{context.Source.FaceId}' attaches to a card that is not there");
        var from = context.Source.Area;
        var onto = context.World.AreaOf(DeckType.UpgradesArea, host.Area.PlayArea, host.ObjectId, host.Area.CardOwner);
        World.MoveToTop(context.Source, onto);
        context.Events.Add(new CardsMoved(Places.Reference(from), Places.Reference(onto),
            [new Landing(context.Source.ObjectId, onto.Cards.Count - 1)])
        { Trigger = context.Trigger, Verb = "Attach" });
        context.Events.Add(new CardAttached(context.Source.ObjectId, host.ObjectId) { Trigger = context.Trigger, Verb = "Attach" });
    }

}

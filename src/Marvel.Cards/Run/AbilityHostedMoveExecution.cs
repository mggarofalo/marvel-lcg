using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Executes a <c>moveCard</c> onto another card: facedown beneath it, or facedown and attached to it.</summary>
/// <remarks>
/// <c>rr:move.2</c>: "If there is no valid source or destination for a move, the
/// move cannot be made." The host is found before any card is taken, so a host
/// that has left play takes nothing: a hidden card stays where it is. A card is
/// never placed on itself, which is the same rule.
/// </remarks>
internal static class AbilityHostedMoveExecution
{
    private static readonly AbilityDeckAndRevealResult NotMoved =
        new(true, false, null, ImmutableDictionary<string, long>.Empty);

    internal static AbilityDeckAndRevealResult Run(AbilityEffect.MoveCard move, AbilityDeckAndRevealContext context)
    {
        var host = Host(move.Host!, context);
        // rr:then.1: post-"then" text "must also attempt to resolve", and its host may
        // have left play part-way through the ability. Placing a card beneath or onto a
        // card out of play is our refusal: every hosted area belongs to a card in play.
        if (!DeckTypes.IsInPlay(host.Area.Type)) return NotMoved;
        bool applied = false;
        foreach (var card in AbilityTakenCardsExecution.Take(
                     move.Cards, move.Each, context.Expressions, context.Trigger, context.Events))
            applied |= card != host && Place(move.To, card, host, context);
        if (applied) AbilityTakenCardsExecution.Settle(move.Cards, context.Expressions, context.Trigger, context.Events);
        return applied ? new(true, true, null, ImmutableDictionary<string, long>.Empty) : NotMoved;
    }

    private static Card Host(AbilityCardSelection host, AbilityDeckAndRevealContext context)
    {
        var selection = new AbilitySelectorEvaluation(context.Expressions.Bindings);
        var result = selection.Result(selection.Find(host));
        foreach (var observation in result.Information) context.World.RecordInformation(observation);
        return result.Value ?? throw new RulesNotImplementedException(
            $"'{context.Source.FaceId}' places cards on a card that is not there");
    }

    private static bool Place(AbilityMoveDestination to, Card card, Card host, AbilityDeckAndRevealContext context)
    {
        var from = card.Area;
        switch (to)
        {
            case AbilityMoveDestination.Beneath:
                BeneathCards.Place(context.World, card, host, faceUp: false, context.Trigger, context.Events);
                return !ReferenceEquals(from, card.Area);
            case AbilityMoveDestination.AttachedTo:
                return Attach(card, host, context);
            default:
                throw new InvalidOperationException($"{to} is not a destination on another card");
        }
    }

    // A card from play leaves its in-play state as it goes facedown, as a stored card does
    // (rr:in-play-and-out-of-play.10: "Facedown cards attached to in-play cards are out of play").
    private static bool Attach(Card card, Card host, AbilityDeckAndRevealContext context)
    {
        var world = context.World;
        if (!SideSchemeDeparture.Allowed(world, card)) return false;
        if (!DeckTypes.IsInPlay(card.Area.Type))
        {
            AttachFaceDown(card, host, context);
            return true;
        }
        var ending = world.Effects.PreflightConstantsEnding(card);
        using var departure = ending.Begin();
        Discard.Attachments(world, card, context.Trigger, context.Events);
        Discard.ResetLeavingState(world, card, context.Trigger, context.Events);
        AttachFaceDown(card, host, context);
        ending.Complete(context.Trigger, context.Events);
        return true;
    }

    private static void AttachFaceDown(Card card, Card host, AbilityDeckAndRevealContext context)
    {
        var from = card.Area;
        string verb = AbilityCardMoveExecution.Verb(AbilityMoveDestination.AttachedTo, null);
        var onto = context.World.AreaOf(DeckType.UpgradesArea, host.Area.PlayArea, host.ObjectId, host.Area.CardOwner);
        World.MoveToTop(card, onto);
        card.TurnFaceDown();
        context.Events.Add(new CardsMoved(Places.Reference(from), Places.Reference(onto),
            [new Landing(card.ObjectId, onto.Cards.Count - 1)])
        { Trigger = context.Trigger, Verb = verb });
        context.Events.Add(new CardAttached(card.ObjectId, host.ObjectId) { Trigger = context.Trigger, Verb = verb });
    }
}

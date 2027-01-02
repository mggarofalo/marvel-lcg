using static Marvel.Cards.Run.AbilityEffectStructure;
using static Marvel.Cards.Run.AbilityRuntimeQueries;
using static Marvel.Cards.Run.AbilityProjectedStateQueries;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Traces movement operations through an area projection.</summary>
internal static class AbilityAreaMovementProjection
{
    internal static List<AreaProjectionState>? TryTraceDelayedStun(
        this AbilityAreaProjection projection, AbilityEffect effect, List<AreaProjectionState> states,
        long repetitions, long baseMultiplier)
    {
        if (effect is AbilityEffect.DelayedStun) return states;
        return null;
    }

    internal static List<AreaProjectionState>? TryTraceDelayedBody(
        this AbilityAreaProjection projection, AbilityEffect effect, List<AreaProjectionState> states,
        long repetitions, long baseMultiplier)
    {
        if (effect.OperationName() is "defense" or "delayUntil")
        {
            return projection.Trace(
                EffectBody(effect), states,
                repetitions, baseMultiplier);
        }
        return null;
    }

    /// <summary>Traces a take of a deck top or random cards without reading the cards.</summary>
    /// <remarks>
    /// A discard changes only the areas its take reads and the discard piles. A reveal
    /// from the encounter deck is opaque; one from an auxiliary deck moves nothing the
    /// projection follows, which is our choice. One from a declared deck is opaque as the
    /// encounter deck's is: the revealed card resolves (rr:reveal.step.4).
    /// </remarks>
    internal static List<AreaProjectionState>? TryTraceTakenCards(
        this AbilityAreaProjection projection, AbilityEffect effect, List<AreaProjectionState> states,
        long baseMultiplier)
    {
        if (AbilityTakenCards.Taken(effect) is not { } taken) return null;
        var areas = AbilityTakenCardsAdmission.Areas(taken);
        if (effect is AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Discard })
            projection.couldDiscard |= areas.Append(DeckType.DiscardPile).Append(DeckType.EncounterDiscardPile)
                .Any(projection.queried.Contains);
        else if (areas.Contains(DeckType.EncounterDeck) || taken is AbilityCardSelection.TopOf { Deck: AbilityDeck.Declared })
            projection.couldDiscard |= MayChangeAnyArea(effect, projection.queried, projection.context, baseMultiplier);
        return states;
    }

    internal static List<AreaProjectionState>? TryTraceDiscard(
        this AbilityAreaProjection projection, AbilityEffect effect, List<AreaProjectionState> states,
        long repetitions, long baseMultiplier)
    {
        if (effect.OperationName() == "discard")
        {
            var instruction = EffectOf<AbilityEffect.CardAction>(effect, projection.context);
            foreach (var state in states)
            {
                foreach (var card in ProjectedEvery(
                             instruction.Selection,
                             state,
                             projection.context))
                {
                    projection.couldDiscard |= projection.queried.Contains(card.Area.Type)
                        || projection.DiscardTreeChangesArea(card);
                    projection.MarkDiscardedTree(state, card);
                }
            }
            return states;
        }
        return null;
    }

    internal static List<AreaProjectionState>? TryTraceAttach(
        this AbilityAreaProjection projection, AbilityEffect effect, List<AreaProjectionState> states,
        long repetitions, long baseMultiplier)
    {
        // The source attached to a card: to the one named, or to the one its own row's attachTo
        // gives on the projected board. Other cards an attach moves are not projected.
        if (effect is AbilityEffect.Attach { Cards: AbilityCardSelection.Bound { Binding: AbilityCardBinding.This } } attach)
        {
            var placement = attach.To ?? projection.context.Program.AttachTo.GetValueOrDefault(projection.context.Source.FaceId);
            foreach (var state in states)
            {
                var host = placement is null ? null : ProjectedFind(placement, state, projection.context);
                if (host is null)
                {
                    continue;
                }
                projection.couldDiscard |= projection.queried.Contains(projection.context.Source.Area.Type)
                    || projection.queried.Contains(DeckType.UpgradesArea);
                state.Departed.Remove(projection.context.Source.ObjectId);
                state.Arrived.Remove(projection.context.Source.ObjectId);
                state.Entered.Add(projection.context.Source.ObjectId);
                state.Hosts[projection.context.Source.ObjectId] = host.ObjectId;
            }
            return states;
        }
        return null;
    }

    internal static List<AreaProjectionState>? TryTraceMoveCard(
        this AbilityAreaProjection projection, AbilityEffect effect, List<AreaProjectionState> states,
        long repetitions, long baseMultiplier)
    {
        // A move of hidden cards changes only the areas it takes from and puts into.
        if (effect is AbilityEffect.MoveCard hidden && AbilityTakenCardsAdmission.ReadOnTake(hidden.Cards))
        {
            projection.couldDiscard |= AbilityTakenCardsAdmission.Areas(hidden.Cards)
                .Concat(AbilityCardMovementAdmission.Destinations(hidden)).Any(projection.queried.Contains);
            return states;
        }
        // A move into a deck is opaque: a deck's order is hidden and a shuffle randomises it.
        var traced = effect switch
        {
            AbilityEffect.MoveCard { Position: null } move =>
                (move.Cards, AbilityCardMovementAdmission.Destinations(move)),
            AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Reveal } reveal =>
                (reveal.Selection, [DeckType.RevealingArea]),
            _ => ((AbilityCardSelection, DeckType[])?)null,
        };
        if (traced is (var selection, var destinations))
        {
            foreach (var state in states)
            {
                foreach (var card in ProjectedEvery(
                             selection, state, projection.context))
                {
                    projection.couldDiscard |= projection.queried.Contains(card.Area.Type)
                        || state.Hosts.ContainsKey(card.ObjectId) && projection.queried.Contains(DeckType.UpgradesArea)
                        || destinations.Any(projection.queried.Contains)
                        || projection.HostedCardsChangeArea(state, card.ObjectId);
                    if (!StaysInPlay(projection, effect, state, card)) Depart(projection, effect, state, card);
                }
            }
            return states;
        }
        return null;
    }

    // The card leaves its area with what is attached to it, which is discarded. A move the
    // projection follows puts the card itself into a discard pile or a hand; any other is not followed.
    private static void Depart(AbilityAreaProjection projection, AbilityEffect effect, AreaProjectionState state, Card card)
    {
        projection.MarkDiscardedTree(state, card);
        if (effect is AbilityEffect.MoveCard move
            && AbilityOpenAreaProjection.Destination(move, card, projection.context) is { } area)
            state.Arrived[card.ObjectId] = area;
        else state.Arrived.Remove(card.ObjectId);
    }

    // rr:leaves-play: a card leaves play when it "transitions from an in-play area to an
    // out-of-play area", and only then is it "considered to be a new copy of the card"
    // (rr:leaves-play.1). A card attached to a card in play stays in play, so later steps
    // still select it, now on its new host.
    private static bool StaysInPlay(
        AbilityAreaProjection projection, AbilityEffect effect, AreaProjectionState state, Card card)
    {
        if (effect is not AbilityEffect.MoveCard { To: AbilityMoveDestination.AttachedTo, Host: { } selector }
            || !DeckTypes.IsInPlay(card.Area.Type)
            || ProjectedFind(selector, state, projection.context) is not { } host
            || host.ObjectId == card.ObjectId) return false;
        state.Entered.Add(card.ObjectId);
        state.Hosts[card.ObjectId] = host.ObjectId;
        return true;
    }

    internal static List<AreaProjectionState>? TryTracePutIntoPlay(
        this AbilityAreaProjection projection, AbilityEffect effect, List<AreaProjectionState> states,
        long repetitions, long baseMultiplier)
    {
        if (effect.OperationName() == "putIntoPlay")
        {
            var instruction = EffectOf<AbilityEffect.PutIntoPlay>(effect, projection.context);
            foreach (var state in states)
            {
                var selector = instruction.Card;
                var cards = ProjectedEvery(selector, state, projection.context);
                if (cards.Count == 0
                    && selector is AbilityCardSelection.Bound { Binding: AbilityCardBinding.This }
                    && state.SourceReferenceCurrent)
                {
                    cards.Add(projection.context.Source);
                }
                foreach (var card in cards)
                {
                    state.Departed.Remove(card.ObjectId);
                    state.Arrived.Remove(card.ObjectId);
                    state.Entered.Add(card.ObjectId);
                    if (instruction.Engages)
                    {
                        state.EngagedWith[card.ObjectId] = instruction.Where == AbilityPlayDestination.EngagedWithFirstPlayer
                            ? projection.context.World.FirstPlayer : Resolver(projection.context);
                    }
                    if (StateFields.Modified(
                            projection.context.World, card, "toughness",
                            projection.context.World.Facts, projection.context.World.Players) > 0)
                    {
                        state.Tough[card.ObjectId] = Math.Max(
                            1, state.ToughOf(projection.context, card));
                    }
                    if (selector is AbilityCardSelection.Bound { Binding: AbilityCardBinding.This })
                    {
                        // Moving out of play and entering play creates a
                        // new incarnation. Later `this` references retain
                        // the old binding and no longer denote the card.
                        state.SourceReferenceCurrent = false;
                    }
                }
            }
            projection.couldDiscard |= MayChangeAnyArea(
                effect, projection.queried, projection.context, baseMultiplier);
            return states;
        }
        return null;
    }
}

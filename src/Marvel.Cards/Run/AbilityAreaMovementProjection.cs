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
    /// projection follows, which is our choice.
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
        else if (areas.Contains(DeckType.EncounterDeck))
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
        if (effect.OperationName() == "attachTo")
        {
            var instruction = EffectOf<AbilityEffect.CardAction>(effect, projection.context);
            foreach (var state in states)
            {
                var host = ProjectedFind(instruction.Selection, state, projection.context);
                if (host is null)
                {
                    continue;
                }
                projection.couldDiscard |= projection.queried.Contains(projection.context.Source.Area.Type)
                    || projection.queried.Contains(DeckType.UpgradesArea);
                state.Departed.Remove(projection.context.Source.ObjectId);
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
        if (effect is AbilityEffect.MoveCard hidden && AbilityTakenCardsAdmission.Hidden(hidden.Cards))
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
                        || destinations.Any(projection.queried.Contains)
                        || projection.HostedCardsChangeArea(state, card.ObjectId);
                    projection.MarkDiscardedTree(state, card);
                }
            }
            return states;
        }
        return null;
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

    internal static List<AreaProjectionState>? TryTraceOpaqueAreaMutation(
        this AbilityAreaProjection projection, AbilityEffect effect, List<AreaProjectionState> states,
        long repetitions, long baseMultiplier)
    {
        if (effect.OperationName() is "draw" or "drawToHandSize" or "search"
            or "moveCard" or "dealEncounterCard" or "dealEncounterCards" or "createGameArea"
            or "discardTop" or "discardUntil"
            or "engageTopAsMinion" or "indirectDamage" or "discardFromHand"
            or "spend"
            or "discardHandCards" or "discardResourceIcons"
            or "spendPrinted" or "spendEnergyX")
        {
            projection.couldDiscard |= MayChangeAnyArea(
                effect, projection.queried, projection.context, baseMultiplier);
            return states;
        }
        return null;
    }
}

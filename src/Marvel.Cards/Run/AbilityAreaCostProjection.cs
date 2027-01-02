using static Marvel.Cards.Run.AbilityRuntimeQueries;
using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Projects ability costs into area mutation state.</summary>
internal static class AbilityAreaCostProjection
{
    /// <summary>Traces every part of a cost in the order a payment commits them.</summary>
    /// <remarks>Taken damage first, then the merged price, then the rest (rr:cost.5, rr:cost.12); the order is ours.</remarks>
    internal static void TraceCost(this AbilityAreaProjection projection, ImmutableArray<AbilityEffect> cost, AreaProjectionState state)
    {
        var ordered = cost.Where(AbilityCostOrder.IsTaking)
            .Concat(cost.Where(step => step is AbilityEffect.Spend))
            .Concat(cost.Where(step => step is not AbilityEffect.Spend && !AbilityCostOrder.IsTaking(step)));
        foreach (var step in ordered) projection.TraceCost(step, state);
    }

    internal static void TraceCost(this AbilityAreaProjection projection, AbilityEffect payment, AreaProjectionState state)
    {
        if (projection.TraceUnfollowedCost(payment)) return;
        switch (payment)
        {
            case AbilityEffect.Damage damage:
                projection.TraceDamageCost(damage, state);
                return;
            case AbilityEffect.Heal heal:
                projection.TraceHealCost(heal, state);
                return;
            case AbilityEffect.MoveCard move:
                projection.TraceReturnCost(state, projection.CostTarget(move.Cards, state));
                return;
            case AbilityEffect.CardAction { Selection: var discarded }:
                projection.TraceDiscardCost(discarded, state);
                return;
            case AbilityCostEffect.ConsumeCampaignCard consume:
                projection.TraceDiscardCost(consume.Card, state);
                return;
            case AbilityCounterEffect.RemoveCounters counters:
                projection.TraceCounterCost(counters, state);
                return;
            case AbilityEffect.PlaceThreat threat:
                // A scheme that completes is replaced by its next stage, whose arrival is not followed.
                projection.couldDiscard |= !projection.TraceThreatCost(threat, state);
                return;
            default:
                throw new InvalidOperationException(
                    "Unknown compiled cost in area projection");
        }
    }

    // A cost whose cards the projection does not follow: one that takes cards from a deck or a
    // hand, and one that moves no card.
    private static bool TraceUnfollowedCost(this AbilityAreaProjection projection, AbilityEffect payment)
    {
        // A chosen number of counters is followed only once it is a number (AbilityChosenCounters.Admit).
        if (payment is AbilityCostEffect.DiscardUntilMinionEngaged or AbilityEffect.DiscardTop or AbilityCostEffect.DealEncounterToYou
            or AbilityCostEffect.InvocationTop or AbilityCostEffect.RemoveChosenCounters)
        {
            projection.couldDiscard = true;
            return true;
        }
        if (IsHandCost(payment))
        {
            projection.couldDiscard |= projection.queried.Contains(DeckType.HandsArea)
                || projection.queried.Contains(DeckType.DiscardPile);
            return true;
        }
        return IsAreaPreservingCost(payment);
    }

    // An exhaust, and a choice of cards that are exhausted or only chosen.
    private static bool IsAreaPreservingCost(AbilityEffect payment) =>
        payment is AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Exhaust }
            or AbilityCostEffect.ChooseCards { Discards: false };

    /// <summary>Places the threat on the projected main scheme, and says whether the scheme stays short of its target.</summary>
    /// <remarks>rr:main-scheme-main-scheme-deck.2: "If the amount of threat on a main scheme is equal to or greater than its target threat value, that main scheme is completed and the main scheme deck advances."</remarks>
    internal static bool TraceThreatCost(
        this AbilityAreaProjection projection, AbilityEffect.PlaceThreat threat, AreaProjectionState state)
    {
        var world = projection.context.World;
        if (AbilityThreatCost.Scheme(world, projection.context.Source) is not { } scheme) return false;
        long held = AbilityAmounts.SaturatingSum(state.ThreatOf(scheme), [AbilityCostShape.Amount(threat.Amount)]);
        state.Threat[scheme.ObjectId] = held;
        long target = StateFields.Modified(world, scheme, "target_threat", world.Facts, world.Players);
        return target <= 0 || held < target;
    }

    private static bool IsHandCost(AbilityEffect payment) =>
        payment is AbilityCostEffect.ChooseCards { Discards: true } or AbilityEffect.Spend or AbilityCostEffect.SpendChosen
        || AbilityCostShape.RandomDiscards(payment) is not null;

    // The fixed card a part acts on, unless an earlier part of the cost took it out of play.
    private static Card? CostTarget(this AbilityAreaProjection projection, AbilityCardSelection card, AreaProjectionState state)
    {
        var target = AbilityCostShape.Title(card) is { } title
            ? NamedAbilityCost.Target(projection.context.World, projection.context.Query.Player, title)
            : Named(((AbilityCardSelection.Bound)card).Binding, projection.context);
        return target is not null && !state.Departed.Contains(target.ObjectId)
            ? target : null;
    }

    private static void TraceDamageCost(this AbilityAreaProjection projection, AbilityEffect.Damage damage, AreaProjectionState state)
    {
        if (projection.CostTarget(damage.Cards, state) is not { } target)
        {
            return;
        }
        long amount = damage.Taken
            ? AbilityCostShape.Amount(damage.Amount)
            : ModifiedAbilityDamage(AbilityCostShape.Amount(damage.Amount), projection.context);
        projection.DealProjected(state, target, amount, 1);
    }

    private static void TraceHealCost(this AbilityAreaProjection projection, AbilityEffect.Heal heal, AreaProjectionState state)
    {
        if (projection.CostTarget(heal.Card, state) is { } target)
        {
            state.Damage[target.ObjectId] = Math.Max(
                0, state.DamageOf(target) - AbilityCostShape.Amount(heal.Amount));
        }
    }

    private static void TraceDiscardCost(
        this AbilityAreaProjection projection, AbilityCardSelection discarded, AreaProjectionState state)
    {
        if (projection.CostTarget(discarded, state) is not { } target)
        {
            return;
        }
        projection.couldDiscard |= projection.queried.Contains(target.Area.Type)
            || projection.DiscardTreeChangesArea(target);
        projection.MarkDiscardedTree(state, target);
    }

    private static void TraceReturnCost(this AbilityAreaProjection projection, AreaProjectionState state, Card? target)
    {
        if (target is null || state.Departed.Contains(target.ObjectId)) return;
        projection.couldDiscard |= projection.queried.Contains(target.Area.Type)
            || projection.queried.Contains(DeckType.HandsArea)
            || projection.HostedCardsChangeArea(state, target.ObjectId);
        projection.MarkDiscardedTree(state, target);
        state.Arrived[target.ObjectId] = (DeckType.HandsArea, target.Owner);
    }

    private static void TraceCounterCost(
        this AbilityAreaProjection projection, AbilityCounterEffect.RemoveCounters counters, AreaProjectionState state)
    {
        if (projection.CostTarget(counters.Card, state) is not { } holder)
        {
            return;
        }
        long removed = checked(
            projection.removedCounters.GetValueOrDefault(holder.ObjectId) + AbilityCounterCost.Count(counters, holder.InstanceState));
        projection.removedCounters[holder.ObjectId] = removed;
        if (!projection.UsesExhausted(holder, removed))
        {
            return;
        }
        projection.couldDiscard |= projection.queried.Contains(holder.Area.Type)
            || (Keywords.Has(projection.context.World, holder, "victory", projection.context.World.Facts)
                ? projection.HostedCardsChangeArea(state, holder.ObjectId)
                : projection.DiscardTreeChangesArea(holder));
        projection.MarkDiscardedTree(state, holder);
        // rr:victory-x: a card with uses and victory is added "to the victory display instead of discarding it".
        if (Keywords.Has(projection.context.World, holder, "victory", projection.context.World.Facts))
            state.Arrived[holder.ObjectId] = (DeckType.VictoryDisplay, -1);
    }

    private static bool UsesExhausted(this AbilityAreaProjection projection, Card holder, long removed) =>
        CounterCount(holder, "allPurpose") == removed
        && !Characteristics.IsLost(projection.context.World, holder, "uses")
        && AbilityProgramQueries.CounterPool(
            projection.context.World, projection.context.Program, holder)?.Uses == true;
}

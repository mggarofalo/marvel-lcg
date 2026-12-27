using static Marvel.Cards.Run.AbilityRuntimeQueries;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Projects ability costs into area mutation state.</summary>
internal static class AbilityAreaCostProjection
{
    internal static void TraceCost(this AbilityAreaProjection projection, AbilityCost payment, AreaProjectionState state)
    {
        if (projection.TraceUnfollowedCost(payment)) return;
        switch (payment)
        {
            case AbilityCost.Sequence sequence:
                projection.TraceSequenceCost(sequence, state);
                return;
            case AbilityCost.Damage damage:
                projection.TraceDamageCost(damage, state);
                return;
            case AbilityCost.Heal heal:
                projection.TraceHealCost(heal, state);
                return;
            case AbilityCost.ConsumeCampaignCard or AbilityCost.Discard
                or AbilityCost.ReturnSourceToHand or AbilityCost.ReturnTitledToHand:
                projection.TraceDepartureCost(payment, state);
                return;
            case AbilityCost.RemoveCounters counters:
                projection.TraceCounterCost(counters, state);
                return;
            case AbilityCost.PlaceMainSchemeThreat threat:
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
    private static bool TraceUnfollowedCost(this AbilityAreaProjection projection, AbilityCost payment)
    {
        if (payment is AbilityCost.DiscardUntilMinionEngaged or AbilityCost.DiscardTop or AbilityCost.DealEncounterToYou
            or AbilityCost.InvocationTop)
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

    private static bool IsAreaPreservingCost(AbilityCost payment) =>
        payment is AbilityCost.Exhaust or AbilityCost.ExhaustChosen or AbilityCost.ExhaustTitled
            or AbilityCost.ChooseFromDiscard or AbilityCost.ChooseScheme;

    private static void TraceDepartureCost(this AbilityAreaProjection projection, AbilityCost cost, AreaProjectionState state)
    {
        if (cost is AbilityCost.ReturnSourceToHand)
            projection.TraceReturnCost(state, projection.CostTarget(AbilityCostCard.Source, state));
        else if (cost is AbilityCost.ReturnTitledToHand named)
            projection.TraceReturnCost(state, NamedAbilityCost.Target(
                projection.context.World, projection.context.Query.Player, named.Title));
        else projection.TraceDiscardCost(cost switch
        {
            AbilityCost.Discard discard => discard,
            AbilityCost.ConsumeCampaignCard consume => new AbilityCost.Discard(consume.Card),
            _ => throw new InvalidOperationException("Unknown departure cost"),
        }, state);
    }

    /// <summary>Places the threat on the projected main scheme, and says whether the scheme stays short of its target.</summary>
    /// <remarks>rr:main-scheme-main-scheme-deck.2: "If the amount of threat on a main scheme is equal to or greater than its target threat value, that main scheme is completed and the main scheme deck advances."</remarks>
    internal static bool TraceThreatCost(
        this AbilityAreaProjection projection, AbilityCost.PlaceMainSchemeThreat threat, AreaProjectionState state)
    {
        var world = projection.context.World;
        if (AbilityThreatCost.Scheme(world, projection.context.Source) is not { } scheme) return false;
        long held = AbilityAmounts.SaturatingSum(state.ThreatOf(scheme), [threat.Amount]);
        state.Threat[scheme.ObjectId] = held;
        long target = StateFields.Modified(world, scheme, "target_threat", world.Facts, world.Players);
        return target <= 0 || held < target;
    }

    private static bool IsHandCost(AbilityCost payment) =>
        payment is AbilityCost.RandomDiscardFromHand or AbilityCost.DiscardFromHand or AbilityCost.Spend
            or AbilityCost.SpendX;

    private static Card? CostTarget(this AbilityAreaProjection projection, AbilityCostCard binding, AreaProjectionState state)
    {
        var card = Named(binding switch
        {
            AbilityCostCard.Source => AbilityCardBinding.This,
            AbilityCostCard.Identity => AbilityCardBinding.You,
            _ => throw new InvalidOperationException("Unknown compiled cost binding"),
        }, projection.context);
        return card is not null && !state.Departed.Contains(card.ObjectId)
            ? card : null;
    }

    private static void TraceSequenceCost(
        this AbilityAreaProjection projection, AbilityCost.Sequence sequence, AreaProjectionState state)
    {
        var damageFirst = sequence.Costs
            .Where(step => step is AbilityCost.Damage { MustTakeAll: true });
        var spendingSecond = sequence.Costs.OfType<AbilityCost.Spend>();
        var remaining = sequence.Costs.Where(step => step is not
            (AbilityCost.Spend or AbilityCost.Damage { MustTakeAll: true }));
        foreach (var step in damageFirst.Concat(spendingSecond).Concat(remaining))
        {
            projection.TraceCost(step, state);
        }
    }

    private static void TraceDamageCost(this AbilityAreaProjection projection, AbilityCost.Damage damage, AreaProjectionState state)
    {
        if (projection.CostTarget(damage.Card, state) is not { } target)
        {
            return;
        }
        long amount = damage.MustTakeAll
            ? damage.Amount
            : ModifiedAbilityDamage(damage.Amount, projection.context);
        projection.DealProjected(state, target, amount, 1);
    }

    private static void TraceHealCost(this AbilityAreaProjection projection, AbilityCost.Heal heal, AreaProjectionState state)
    {
        if (projection.CostTarget(heal.Card, state) is { } target)
        {
            state.Damage[target.ObjectId] = Math.Max(
                0, state.DamageOf(target) - heal.Amount);
        }
    }

    private static void TraceDiscardCost(
        this AbilityAreaProjection projection, AbilityCost.Discard discard, AreaProjectionState state)
    {
        if (projection.CostTarget(discard.Card, state) is not { } target)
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
        this AbilityAreaProjection projection, AbilityCost.RemoveCounters counters, AreaProjectionState state)
    {
        if (projection.CostTarget(counters.Card, state) is not { } holder)
        {
            return;
        }
        long removed = checked(
            projection.removedCounters.GetValueOrDefault(holder.ObjectId) + counters.Count);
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

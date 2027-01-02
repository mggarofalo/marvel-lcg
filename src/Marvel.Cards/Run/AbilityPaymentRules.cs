using static Marvel.Cards.Run.AbilityEffectStructure;
using static Marvel.Cards.Run.AbilityCostSelection;
using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

/// <summary>Cost eligibility, pricing and complete payment-answer validation.</summary>
/// <remarks>Reads current payment facts; owns no event sink or execution continuation.</remarks>
internal static class AbilityPaymentRules
{
    /// <summary>
    /// Whether an ability's cost can be paid — <c>rr:initiating-abilities.step.3</c>.
    /// </summary>
    /// <remarks>
    /// Asked before the ability is offered, because "the player's ability to pay
    /// them" is step 3 and step 5 aborts "without paying any costs" — so an
    /// ability that would abort is not an offer, it is a trap. An exhausted card
    /// cannot pay a cost of exhausting itself: <c>rr:exhausted.2</c>.
    /// </remarks>
    internal static bool Payable(
        World world, Card card, int player, ImmutableArray<AbilityEffect> cost,
        AbilityProgram program, IResourceCardAbilities resourceAbilities)
    {
        if (AbilityInvocationPayment.Contains(cost)
            && AbilityInvocationPayment.Top(world, player) is null)
            return false;
        cost = AbilityInvocationPayment.Expand(world, player, cost);
        return cost switch
        {
            [] => true,
            [var only] => Payable(world, card, player, only, new(program, resourceAbilities, cost)),
            // rr:cost.5: multiple costs "must be paid simultaneously".
            _ => AbilitySequenceCostAvailability.CanPay(world, card, player, cost, program, resourceAbilities),
        };
    }

    /// <summary>Whether an ability's cost can be paid.</summary>
    internal static bool Payable(
        World world, Card card, int player, CompiledCardAbility ability,
        AbilityProgram program, IResourceCardAbilities resourceAbilities) =>
        Payable(world, card, player, ability.Cost, program, resourceAbilities);

    /// <summary>The program and resources a part is asked with, and the whole cost it is a part of.</summary>
    internal readonly record struct Asked(
        AbilityProgram Program, IResourceCardAbilities Resources, ImmutableArray<AbilityEffect> Complete);

    /// <summary>Whether one part of a cost can be paid.</summary>
    /// <remarks>
    /// rr:cost-arrow-icon and rr:cost.10: a cost is paid in full or not at all, so a part can be
    /// paid exactly when its effect record can be initiated and resolves in full, which
    /// <see cref="AbilityCostContract"/> asks of the record's own arms. A heal is asked that on
    /// each board the payment projects. The arms before the last are the payment's own
    /// procedures: a price is allocated across every generator, a choice is counted among its
    /// candidates, and the deck and campaign words have no answer in the effect tables.
    /// </remarks>
    internal static bool Payable(World world, Card card, int player, AbilityEffect part, Asked asked)
    {
        if (part is AbilityCostEffect.InvocationTop && AbilityInvocationPayment.Top(world, player) is null) return false;
        part = AbilityInvocationPayment.Expand(world, player, part);
        return part switch
        {
            AbilityEffect.Heal healing => new AbilityHealingCostAvailability(world, card, player, asked.Program, asked.Resources)
                .CanPay(healing, completeCost: asked.Complete),
            AbilityEffect.DiscardTop discard => AbilityDeckCosts.CanDiscard(world, player, discard),
            // Hidden deck identities cannot establish whether this uncertain cost succeeds.
            AbilityCostEffect.DiscardUntilMinionEngaged or AbilityCostEffect.DealEncounterToYou => player >= 0 && AbilityDeckCosts.EncounterAvailable(world) > 0,
            AbilityCostEffect.ConsumeCampaignCard consume => CostTarget(world, card, player, consume.Card) is { } reward
                && AbilityPhysicalPayment.CanConsumeCampaign(world, card, reward),

            // A price, a card from a hand and damage are somebody's, and an ability offered to
            // every seat at once has not said whose. `AbilityTrigger.Player` is where
            // a card that means one seat says so.
            _ when player < 0 && IsSomebodys(part) => throw new RulesNotImplementedException(
                $"'{card.FaceId}' has a cost and is offered to every player, "
                + "so there is no hand to price it against"),

            // Asked of the whole hand, which is the right question rather than
            // an approximation: `rr:cost.4` permits generating beyond the cost,
            // so if everything together cannot pay then no choice among them
            // can, and if it can then spending it all is a payment.
            AbilityEffect.Spend spend => ResourcePayable(world, card, player, spend, asked.Resources),
            AbilityCostEffect.SpendChosen variable => Resources.Pays(
                string.Concat(CardPayment.Generators(
                        world, world.Facts, world.Seats[player], asked.Resources, abilitySource: card)
                    .SelectMany(source => source.Generates)),
                1,
                variable.Required(1)),
            // rr:cost.9: the least number is one, so the card must hold one such counter.
            AbilityCostEffect.RemoveChosenCounters => AbilityChosenCounters.Payable(world, card, player, [part]) is not null,
            // rr:cost.9: a choice of "any number" or "up to" a number is of at least one.
            AbilityCostEffect.ChooseCards choice => AbilityCostSelection.Candidates(world, card, player, choice).Count
                >= AbilityCostSelection.Range(choice.Count, int.MaxValue).Min,

            _ when AbilityCostShape.RandomDiscards(part) is { } count => AbilityRandomHandCost.CanPay(world, card, player, count),

            _ => AbilityCostContract.Payable(part, AbilityCostContract.Context(world, card, player, asked.Program, asked.Resources)),
        };
    }

    private static bool IsSomebodys(AbilityEffect part) =>
        part is AbilityEffect.Spend or AbilityCostEffect.SpendChosen or AbilityCostEffect.ChooseCards or AbilityEffect.Damage
        || AbilityCostShape.RandomDiscards(part) is not null;

    /// <summary>Whether a mandatory cost can be paid without asking a player.</summary>
    /// <remarks>
    /// A forced ability is not optional, but its arrow cost is still paid at
    /// <c>rr:initiating-abilities.step.5</c>. A cost that identifies its own
    /// payment, such as “discard this card,” needs no decision. Resource and
    /// variable-card costs do, so they remain explicitly unimplemented until
    /// the timing window can carry that mandatory payment prompt.
    /// </remarks>
    internal static bool MandatoryCostIsAutomatic(ImmutableArray<AbilityEffect> cost) => cost.All(part => part switch
    {
        AbilityCostEffect.DiscardUntilMinionEngaged or AbilityEffect.DiscardTop or AbilityCostEffect.DealEncounterToYou => true,
        AbilityEffect.MoveCard or AbilityCostEffect.ConsumeCampaignCard or AbilityCounterEffect.RemoveCounters => true,
        AbilityEffect.CardAction => AbilityCostShape.RandomDiscards(part) is null,
        _ => false,
    });

    private static bool ResourcePayable(World world, Card card, int player,
        AbilityEffect.Spend spend, IResourceCardAbilities resourceAbilities)
    {
        var price = AbilityPaymentPricing.Price(world, card, player, [spend], resourceAbilities)!;
        return ResourcePayment.Allocate(price, price.Generators.Select(source => source.Effect).ToArray()) is not null;
    }

    internal static bool CounterCostsPayable(
        World world, Card card, int player, ImmutableArray<AbilityEffect> cost)
    {
        var counterCosts = new Dictionary<(int Card, string Type), long>();
        var counterCards = new Dictionary<int, Card>();
        foreach (var removal in cost.OfType<AbilityCounterEffect.RemoveCounters>())
        {
            if (CostTarget(world, card, player, removal.Card) is not { } target)
            {
                return false;
            }
            // The whole count is owed (rr:cost-arrow-icon), and "each" of none is not a payment.
            long count = AbilityCounterCost.Count(removal, target.InstanceState);
            if (count <= 0) return false;
            var key = (target.ObjectId, removal.Counter);
            counterCards[target.ObjectId] = target;
            counterCosts[key] = checked(
                counterCosts.GetValueOrDefault(key) + count);
        }
        foreach (var byCard in counterCosts.GroupBy(cost => cost.Key.Card))
        {
            if (byCard.Any(cost => cost.Key.Type == "allPurpose")
                && byCard.Count() > 1)
            {
                throw new RulesNotImplementedException(
                    $"'{card.FaceId}' mixes an all-purpose counter cost with a typed "
                    + "counter cost on the same card");
            }
        }
        if (counterCosts.Any(cost => CounterKeyForRemoval(
                counterCards[cost.Key.Card], cost.Key.Type, cost.Value) is null))
        {
            return false;
        }
        return true;
    }

    /// <summary>The fixed card a part acts on, or null when the payer has none.</summary>
    /// <remarks>
    /// rr:cost.7: "that player must pay costs with cards and/or game elements they control." A
    /// part acts on the card whose ability this is, on the payer's identity, or on the one card
    /// of a title the payer controls; the load refuses any other.
    /// </remarks>
    internal static Card? CostTarget(World world, Card source, int player, AbilityCardSelection value) => value switch
    {
        AbilityCardSelection.Bound { Binding: AbilityCardBinding.This } => source,
        AbilityCardSelection.Bound { Binding: AbilityCardBinding.You } => player >= 0 ? world.Seats[player].IdentityCard : null,
        _ when AbilityCostShape.Title(value) is { } title => NamedAbilityCost.Target(world, player, title),
        _ => throw new InvalidOperationException("Unknown compiled cost card"),
    };

    internal static bool EventPayable(
        World world, Card card, int player, CompiledCardAbility ability,
        IResourceCardAbilities resourceAbilities, IReadOnlyList<int>? discarded = null, int? discardCount = null)
    {
        if (EffectiveCards.Kind(card, world.Facts) != CardKind.Event)
        {
            return true;
        }

        ability = ability with { Cost = AbilityInvocationPayment.Expand(world, player, ability.Cost) };

        AttachedUpgradeCostBound.Validate(world, card, player, ability.Cost, []);
        if (!Resources.HasPlayableCost(card.FaceId, world.Facts))
        {
            return false;
        }

        if (ability.Cost is [AbilityCostEffect.SpendChosen])
        {
            var price = AbilityPaymentPricing.CombinedPrice(world, card, player, ability, resourceAbilities)!;
            var sources = price.Generators.Where(source => discarded is null || !discarded.Contains(source.Effect))
                .Select(source => source.Effect).ToArray();
            return ResourcePayment.Allocate(price, sources, new Dictionary<string, long> { ["X"] = 1 }) is not null;
        }

        long cost = CardPayment.CostOf(
            world, world.Facts, world.Seats[player], card).Amount;
        string required = AbilityPaymentPricing.PrintedRequirement(world, card, ability, cost)
            + ResourceRequirement(ability.Cost, card);
        cost += ResourceRequirement(ability.Cost, card).Length + GenericResourceAmount(ability.Cost);
        var generators = AbilityPaymentPricing.EventGenerators(world, card, player, ability.Effect, resourceAbilities);
        if (discarded is not null)
        {
            var available = generators.Where(source => !discarded.Contains(source.Effect)).ToArray();
            var price = new CostOption(0, cost.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Rule: [required], Sources: available);
            return ResourcePayment.Allocate(price, available.Select(source => source.Effect).ToArray()) is not null;
        }
        return AbilityHandDiscardAvailability.CanPay(ability.Cost,
            AbilityCostSelection.HandCandidates(world, card, player, ability.Cost), generators, cost, required, discardCount);
    }

    internal static bool EventPaysResources(World world, Card card, ImmutableArray<AbilityEffect> cost) =>
        EffectiveCards.Kind(card, world.Facts) == CardKind.Event
        && (AbilityInvocationPayment.Contains(cost) || cost is [AbilityCostEffect.SpendChosen]
            || ResourceRequirement(cost, card).Length + GenericResourceAmount(cost) > 0);

    internal static int GenericResourceAmount(ImmutableArray<AbilityEffect> cost) =>
        cost.OfType<AbilityEffect.Spend>().Sum(spend => spend.Generic);

    internal static string ResourceRequirement(ImmutableArray<AbilityEffect> cost, Card card) => cost switch
    {
        [AbilityCostEffect.SpendChosen] => throw new RulesNotImplementedException(
            $"event '{card.FaceId}' combines a printed cost with a variable X cost"),
        _ => string.Concat(cost.Select(step => step switch
        {
            AbilityEffect.Spend { DistinctTypes: true } => throw new RulesNotImplementedException(
                "event printed costs combined with a distinct-type arrow cost are not implemented"),
            AbilityEffect.Spend { PrintedOnly: false } spend => spend.Resources,
            AbilityEffect.Spend { PrintedOnly: true } => throw new RulesNotImplementedException(
                $"event '{card.FaceId}' combines its printed card cost with a printed-resource "
                + "arrow cost, whose allocation is not implemented"),
            _ => string.Empty,
        })),
    };
}

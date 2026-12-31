using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityPaymentRules;

namespace Marvel.Cards.Run;

/// <summary>Assesses all components of one simultaneous arrow cost together.</summary>
internal static class AbilitySequenceCostAvailability
{
    internal static bool CanPay(
        World world, Card card, int player, ImmutableArray<AbilityEffect> steps,
        AbilityProgram program, IResourceCardAbilities resourceAbilities)
    {
        if (!PhysicalCostsPayable(world, card, player, steps))
        {
            return false;
        }

        var spends = steps.OfType<AbilityEffect.Spend>().ToList();
        if (spends.Count > 0)
        {
            if (player < 0)
            {
                throw new RulesNotImplementedException(
                    $"'{card.FaceId}' has simultaneous resource costs and is offered to "
                    + "every player, so there is no hand to price them against");
            }

            bool printed = spends.All(step => step.PrintedOnly);
            if (!printed && spends.Any(step => step.PrintedOnly))
            {
                throw new RulesNotImplementedException(
                    $"'{card.FaceId}' mixes printed and ordinary simultaneous "
                    + "resource costs, whose allocation is not implemented");
            }

            var price = AbilityPaymentPricing.Price(world, card, player, steps, resourceAbilities)!;
            if (ResourcePayment.Allocate(price, price.Generators.Select(source => source.Effect).ToArray()) is null)
                return false;
        }

        // The counters every part removes are counted together above.
        return steps.Where(step => step is not (AbilityEffect.Spend or AbilityCounterEffect.RemoveCounters))
            .All(step => Payable(world, card, player, step, new(program, resourceAbilities, steps)));
    }

    private static bool PhysicalCostsPayable(World world, Card card, int player, ImmutableArray<AbilityEffect> cost) =>
        AbilityRandomHandCost.CanPayTogether(world, card, player, cost)
        && CounterCostsPayable(world, card, player, cost)
        && AbilityDeckCosts.CanPayTogether(world, player, cost);
}

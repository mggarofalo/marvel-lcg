using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Whether the exhausting parts of a cost can be paid on a projected board.</summary>
/// <remarks>rr:exhausted.2: "An exhausted card cannot be exhausted again", so a card that pays by exhausting is ready.</remarks>
internal static class AbilityExhaustionCostAvailability
{
    internal static bool CanPay(World world, Card source, int player, ImmutableArray<AbilityEffect> cost,
        AbilityQueryProjection? projection) => cost.All(part => part switch
    {
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Exhaust, Selection: var fixedCard } =>
            AbilityPaymentRules.CostTarget(world, source, player, fixedCard) is { } card && Ready(card, projection),
        AbilityCostEffect.ChooseCards { Exhausts: true } chosen => AbilityCostSelection.Among(world, source, player, chosen)
            .Count(card => Ready(card, projection)) >= AbilityCostSelection.Range(chosen.Count, int.MaxValue).Min,
        _ => true,
    });

    private static bool Ready(Card card, AbilityQueryProjection? projection) =>
        (projection?.Quantities(card) ?? card.InstanceState).Ready;
}

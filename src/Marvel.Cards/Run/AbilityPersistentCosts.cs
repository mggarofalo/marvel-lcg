using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Retains the actor and full supported cost rather than turning an action into a free effect.</summary>
internal static class AbilityPersistentCosts
{
    internal static IReadOnlyList<PersistentCost>? Describe(ImmutableArray<AbilityEffect> cost)
    {
        var found = new List<PersistentCost>();
        return cost.All(step => Append(step, found)) ? found.ToArray() : null;
    }

    private static bool Append(AbilityEffect cost, List<PersistentCost> found)
    {
        PersistentCost? described = cost switch
        {
            AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Exhaust, Selection: AbilityCardSelection.Bound card } => new("Exhaust", Target(card)),
            AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Discard, Selection: AbilityCardSelection.Bound card } => new("Discard", Target(card)),
            // "Remove each" has no fixed amount to describe.
            AbilityCounterEffect.RemoveCounters { Count: AbilityNumber.Constant count } counters =>
                new("RemoveCounters", Target(counters.Card), count.Value, Counter: counters.Counter),
            AbilityEffect.Spend { Generic: 0 } spend => new("SpendResources", "ActingPlayer", Resources: spend.Resources, PrintedOnly: spend.PrintedOnly),
            _ => null,
        };
        if (described is null) return false;
        found.Add(described);
        return true;
    }

    private static string Target(AbilityCardSelection card) => AbilityCostShape.IsYou(card) ? "ActingIdentity" : "Source";
}

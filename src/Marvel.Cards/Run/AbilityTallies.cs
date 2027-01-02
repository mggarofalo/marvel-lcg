using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Where a resolution keeps each tally among its results.</summary>
/// <remarks>
/// A tally is kept with the resolution's other results, so a suspended resolution keeps it.
/// No key here is a name the <c>result</c> word admits, so a row reads a tally only through
/// <c>measure</c>. The keys are ours.
/// </remarks>
internal static class AbilityTallies
{
    /// <summary>The counters this ability has removed.</summary>
    internal const string Removed = "removed";

    /// <summary>The results admission reads before a cost is paid: what paying the cost will have removed.</summary>
    /// <remarks>
    /// A cost is paid in full or not at all (rr:cost.10), so the number its removals take is known
    /// on the board before payment, and the effect is admitted with it (rr:cost.6).
    /// </remarks>
    internal static ImmutableDictionary<string, long> Projected(World world, Card card, int player, ImmutableArray<AbilityEffect> cost)
    {
        long removed = cost.OfType<AbilityCounterEffect.RemoveCounters>().Sum(removal =>
            AbilityPaymentRules.CostTarget(world, card, player, removal.Card) is { } holder
                ? AbilityCounterCost.Count(removal, holder.InstanceState) : 0);
        var results = ImmutableDictionary<string, long>.Empty;
        return removed > 0 ? results.SetItem(Removed, removed) : results;
    }

    /// <summary>The admission context of an ability whose cost is still to be paid, reading what that cost will have removed.</summary>
    internal static AbilityAdmissionContext BeforePayment(AbilityAdmissionContext context, ImmutableArray<AbilityEffect> cost) =>
        context with
        {
            Expressions = context.Expressions with
            {
                Results = context.Expressions.Results.SetItems(
                    Projected(context.World, context.Source, context.Query.Player, cost)),
            },
        };

    internal static string Key(AbilityTally tally) => tally switch
    {
        AbilityTally.Removed => Removed,
        _ => throw new InvalidOperationException("Unknown compiled tally"),
    };
}

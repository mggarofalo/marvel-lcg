using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The number of counters a removal before the arrow takes.</summary>
/// <remarks>
/// rr:cost-arrow-icon: the text before the arrow is paid in whole, so the number is fixed before
/// anything commits: the written number, or every counter of the name the card holds for
/// "remove each". rr:cost.9 gives a chosen number a minimum of one ("any number" and "up to");
/// holding "each" to the same minimum, so that a card with no counter cannot pay, is ours.
/// </remarks>
internal static class AbilityCounterCost
{
    /// <summary>The counters the removal takes from a card in this state; zero when it cannot be paid.</summary>
    internal static long Count(AbilityCounterEffect.RemoveCounters removal, CardInstanceState held) =>
        removal.Every ? AbilityExpressionEvaluation.CounterCount(held, removal.Counter) : AbilityCostShape.Amount(removal.Count);
}

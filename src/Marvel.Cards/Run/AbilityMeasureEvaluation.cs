using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Reads a measure: one statistic over the cards of a selection or of a receipt.</summary>
/// <remarks>
/// Our choices. A general selector and a receipt name a set, and the measure reads every card of
/// it; any other selection is one card or none. A receipt read for its cards or for a fact they
/// print gives every card it recorded, moved or not; read for a token or a value modifiers change,
/// it gives the cards that are still the copies acted on. rr:non-numerical-variable: a value
/// nothing defines is "equal to 0", so no card is 0.
/// </remarks>
internal static class AbilityMeasureEvaluation
{
    internal static long Amount(
        AbilityExpressionContext context, AbilitySelectorEvaluation selectors, AbilityNumber.Measure measure)
    {
        var cards = Cards(context, selectors, measure);
        if (!AbilityStatistics.HasValues(measure.Field))
            return AbilityAmounts.SaturatingTotal(cards.Select(card => AbilityStatisticReading.Live(context, measure.Field, card)));
        // A card is counted once for each different value it has, so a group is a number of cards.
        var values = measure.Reading == AbilityMeasureReading.MostCommon
            ? cards.SelectMany(card => Values(context.World, measure, card).Distinct(StringComparer.Ordinal))
            : cards.SelectMany(card => Values(context.World, measure, card));
        return measure.Reading switch
        {
            AbilityMeasureReading.Distinct => values.Distinct(StringComparer.Ordinal).LongCount(),
            // Ruling 650f96ee0ca7dda4: "three events in her hand, which is the most common card type
            // in her hand, so Stryfe has 3 ATK". Two values tied for the most give the same number.
            AbilityMeasureReading.MostCommon => values.GroupBy(value => value, StringComparer.Ordinal)
                .Select(group => group.LongCount()).DefaultIfEmpty(0).Max(),
            _ => values.LongCount(),
        };
    }

    // A projected cost receipt is held by the expression context, so the discarded cards are read there.
    private static IEnumerable<Card> Cards(
        AbilityExpressionContext context, AbilitySelectorEvaluation selectors, AbilityNumber.Measure measure) => measure.Recorded switch
        {
            AbilityReceipt.Discarded => context.Discarded,
            { } receipt => context.Bindings.Receipts.Cards(receipt),
            null => selectors.Measured(measure.Of),
        };

    // The values a statistic gives one card, kept when they equal the one the measure matches.
    private static IEnumerable<string> Values(World world, AbilityNumber.Measure measure, Card card)
    {
        var values = AbilityStatisticReading.Values(world, measure.Field, card);
        return measure.Matching is { } matching
            ? values.Where(value => string.Equals(value, matching, StringComparison.Ordinal)) : values;
    }
}

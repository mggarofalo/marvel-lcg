using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Reads a measure from the receipt its resolution has recorded so far.</summary>
internal static class AbilityMeasureEvaluation
{
    internal static long Amount(AbilityExpressionContext context, AbilityNumber.Measure measure)
    {
        // A projected cost receipt is held by the expression context, so the discarded cards are read there.
        var cards = measure.Of == AbilityReceipt.Discarded ? context.Discarded : context.Bindings.Receipts.Cards(measure.Of);
        var statistic = AbilityStatistics.Of(measure.Field);
        return (measure.Reading, measure.Field) switch
        {
            (AbilityMeasureReading.Total, AbilityReceiptField.PrintedCost or AbilityReceiptField.BoostIcons) =>
                cards.Sum(card => AbilityStatisticReading.Live(context, statistic, card)),
            (AbilityMeasureReading.Total, _) => cards.Sum(card => Values(context.World, measure, statistic, card).LongCount()),
            (AbilityMeasureReading.Distinct, _) => cards.SelectMany(card => Values(context.World, measure, statistic, card))
                .Distinct(StringComparer.Ordinal).LongCount(),
            _ => throw new InvalidOperationException("Unknown compiled measure reading"),
        };
    }

    // The values a field gives one card, kept when they equal the one the measure matches.
    private static IEnumerable<string> Values(World world, AbilityNumber.Measure measure, AbilityStatistic statistic, Card card)
    {
        var values = AbilityStatisticReading.Values(world, statistic, card);
        return measure.Matching is { } matching
            ? values.Where(value => string.Equals(value, matching, StringComparison.Ordinal)) : values;
    }
}

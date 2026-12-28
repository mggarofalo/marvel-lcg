using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Reads a measure from the receipt its resolution has recorded so far.</summary>
internal static class AbilityMeasureEvaluation
{
    internal static long Amount(AbilityExpressionContext context, AbilityNumber.Measure measure)
    {
        var world = context.World;
        // A projected cost receipt is held by the expression context, so the discarded cards are read there.
        var cards = measure.Of == AbilityReceipt.Discarded ? context.Discarded : context.Bindings.Receipts.Cards(measure.Of);
        return (measure.Reading, measure.Field) switch
        {
            (AbilityMeasureReading.Total, AbilityReceiptField.PrintedCost) => cards.Sum(card =>
                world.Facts.PrintedValue(card.FaceId, "Cost", world.Players)),
            (AbilityMeasureReading.Total, AbilityReceiptField.BoostIcons) => cards.Sum(card =>
                AbilityBoostCounting.Counted(world, context.Results, card)),
            (AbilityMeasureReading.Total, _) => cards.Sum(card => Values(world, measure, card).LongCount()),
            (AbilityMeasureReading.Distinct, _) => cards.SelectMany(card => Values(world, measure, card))
                .Distinct(StringComparer.Ordinal).LongCount(),
            _ => throw new InvalidOperationException("Unknown compiled measure reading"),
        };
    }

    // The values a field gives one card, before matching. A printed resource is
    // its one-letter symbol, so wild is a value of its own.
    private static IEnumerable<string> Values(World world, AbilityNumber.Measure measure, Card card)
    {
        IEnumerable<string> values = measure.Field switch
        {
            AbilityReceiptField.Cards => [string.Empty],
            AbilityReceiptField.PrintedResources => Resources.GeneratedBy(card.FaceId, world.Facts).Select(icon => icon.ToString()),
            AbilityReceiptField.CardType => [world.Facts.Kind(card.FaceId).ToString()],
            AbilityReceiptField.Traits => world.Facts.Traits(card.FaceId),
            AbilityReceiptField.StarIcon => AbilityBoostCounting.HasStarIcon(world, card) ? [string.Empty] : [],
            _ => throw new InvalidOperationException("Unknown compiled receipt field"),
        };
        return measure.Matching is { } matching
            ? values.Where(value => string.Equals(value, matching, StringComparison.Ordinal)) : values;
    }
}

using Marvel.Cards.Run;
using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers a measure over the cards an earlier part of the same ability acted on.</summary>
/// <remarks>
/// rr:non-numerical-variable: a card ability defines X. A measure names the
/// receipt that defines it and what it reads from each receipt card. Without
/// <c>total</c> or <c>count</c> it is the number of receipt cards; <c>total</c>
/// adds up one field's values; <c>count</c> is the number of different values
/// of one field. <c>resource</c> and <c>trait</c> keep only the values equal to
/// theirs. The spellings of the receipts, fields and readings are the engine's
/// choice.
/// </remarks>
internal static class AbilityMeasureLowering
{
    internal static AbilityNumber.Measure Lower(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "of", "total", "count", "resource", "trait");
        var receipt = Receipt(Required(fields, "of", location), location.Child("of"));
        bool totals = fields.TryGetValue("total", out var total);
        bool counts = fields.TryGetValue("count", out var count);
        if (totals && counts)
            throw location.Error("a measure totals a field or counts its different values, not both");
        if (!totals && !counts)
        {
            Unmatched(fields, AbilityStatistics.Cards, location);
            return new(receipt, AbilityStatistics.Cards, AbilityMeasureReading.Total, null);
        }

        var reading = totals ? AbilityMeasureReading.Total : AbilityMeasureReading.Distinct;
        var readingLocation = location.Child(totals ? "total" : "count");
        var field = Field(totals ? total! : count!, readingLocation);
        Admit(field, reading, readingLocation);
        return new(receipt, field, reading, Matching(fields, field, location));
    }

    private static void Admit(AbilityStatistic field, AbilityMeasureReading reading, AbilityLocation location)
    {
        if (reading == AbilityMeasureReading.Total && field is AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.CardType })
            throw location.Error("a card type has no amount to total");
        if (reading == AbilityMeasureReading.Distinct && field is not AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.PrintedResources
                or AbilityPrintedStatistic.CardType or AbilityPrintedStatistic.Traits })
            throw location.Error("this field has no values to tell apart");
    }

    private static AbilityCardSelection.Receipt Receipt(AbilityValue value, AbilityLocation location) =>
        new(Receipt(Text(value, location)) ?? throw location.Error($"'{Text(value, location)}' is not a receipt a measure can read"));

    /// <summary>The receipt a reserved word names, if <paramref name="word"/> is one.</summary>
    /// <remarks>A measure and a card position read a receipt by the same word; the two spellings are ours.</remarks>
    internal static AbilityReceipt? Receipt(string word) => word switch
    {
        "discarded" => AbilityReceipt.Discarded,
        "exhausted" => AbilityReceipt.Exhausted,
        _ => null,
    };

    private static AbilityStatistic Field(AbilityValue value, AbilityLocation location) => Text(value, location) switch
    {
        "printedResources" => new AbilityStatistic.Printed(AbilityPrintedStatistic.PrintedResources),
        "cost" => AbilityStatistics.Cost,
        "boostIcons" => AbilityStatistics.BoostIcons,
        "type" => new AbilityStatistic.Printed(AbilityPrintedStatistic.CardType),
        "traits" => new AbilityStatistic.Printed(AbilityPrintedStatistic.Traits),
        "star" => new AbilityStatistic.Printed(AbilityPrintedStatistic.Star),
        var name => throw location.Error($"'{name}' is not a field a measure can read"),
    };

    private static string? Matching(
        IReadOnlyDictionary<string, AbilityValue> fields, AbilityStatistic field, AbilityLocation location)
    {
        Unmatched(fields, field, location);
        if (fields.TryGetValue("resource", out var resource))
            return Resource(resource, location.Child("resource")).ToString();
        return fields.TryGetValue("trait", out var trait) ? Text(trait, location.Child("trait")) : null;
    }

    private static void Unmatched(
        IReadOnlyDictionary<string, AbilityValue> fields, AbilityStatistic field, AbilityLocation location)
    {
        if (fields.ContainsKey("resource") && field is not AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.PrintedResources })
            throw location.Child("resource").Error("only printed resources can be matched to a resource");
        if (fields.ContainsKey("trait") && field is not AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Traits })
            throw location.Child("trait").Error("only traits can be matched to a trait");
    }
}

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
            Unmatched(fields, AbilityReceiptField.Cards, location);
            return new(receipt, AbilityReceiptField.Cards, AbilityMeasureReading.Total, null);
        }

        var reading = totals ? AbilityMeasureReading.Total : AbilityMeasureReading.Distinct;
        var readingLocation = location.Child(totals ? "total" : "count");
        var field = Field(totals ? total! : count!, readingLocation);
        Admit(field, reading, readingLocation);
        return new(receipt, field, reading, Matching(fields, field, location));
    }

    private static void Admit(AbilityReceiptField field, AbilityMeasureReading reading, AbilityLocation location)
    {
        if (reading == AbilityMeasureReading.Total && field == AbilityReceiptField.CardType)
            throw location.Error("a card type has no amount to total");
        if (reading == AbilityMeasureReading.Distinct && field is not (AbilityReceiptField.PrintedResources
                or AbilityReceiptField.CardType or AbilityReceiptField.Traits))
            throw location.Error("this field has no values to tell apart");
    }

    private static AbilityReceipt Receipt(AbilityValue value, AbilityLocation location) =>
        Receipt(Text(value, location)) ?? throw location.Error($"'{Text(value, location)}' is not a receipt a measure can read");

    /// <summary>The receipt a reserved word names, if <paramref name="word"/> is one.</summary>
    /// <remarks>A measure and a card position read a receipt by the same word; the two spellings are ours.</remarks>
    internal static AbilityReceipt? Receipt(string word) => word switch
    {
        "discarded" => AbilityReceipt.Discarded,
        "exhausted" => AbilityReceipt.Exhausted,
        _ => null,
    };

    private static AbilityReceiptField Field(AbilityValue value, AbilityLocation location) => Text(value, location) switch
    {
        "printedResources" => AbilityReceiptField.PrintedResources,
        "cost" => AbilityReceiptField.PrintedCost,
        "boostIcons" => AbilityReceiptField.BoostIcons,
        "type" => AbilityReceiptField.CardType,
        "traits" => AbilityReceiptField.Traits,
        "star" => AbilityReceiptField.StarIcon,
        var name => throw location.Error($"'{name}' is not a field a measure can read"),
    };

    private static string? Matching(
        IReadOnlyDictionary<string, AbilityValue> fields, AbilityReceiptField field, AbilityLocation location)
    {
        Unmatched(fields, field, location);
        if (fields.TryGetValue("resource", out var resource))
            return Resource(resource, location.Child("resource")).ToString();
        return fields.TryGetValue("trait", out var trait) ? Text(trait, location.Child("trait")) : null;
    }

    private static void Unmatched(
        IReadOnlyDictionary<string, AbilityValue> fields, AbilityReceiptField field, AbilityLocation location)
    {
        if (fields.ContainsKey("resource") && field != AbilityReceiptField.PrintedResources)
            throw location.Child("resource").Error("only printed resources can be matched to a resource");
        if (fields.ContainsKey("trait") && field != AbilityReceiptField.Traits)
            throw location.Child("trait").Error("only traits can be matched to a trait");
    }
}

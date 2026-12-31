using System.Collections.Immutable;
using Marvel.Cards.Run;
using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers a measure: one statistic over the cards of a selection or of a receipt.</summary>
/// <remarks>
/// rr:non-numerical-variable: a card ability defines X. A measure names the cards that define
/// it and what it reads of each. Without <c>total</c> or <c>count</c> it is the number of
/// cards; <c>total</c> adds up one statistic; <c>count</c> is the number of different values of
/// one; <c>mostCommon</c> is the size of the largest group of cards that share a value of
/// one. <c>resource</c> and <c>trait</c> keep only the values equal to theirs, and
/// <c>printed</c> reads a characteristic's base value. The spellings are the engine's choice.
/// </remarks>
internal static class AbilityMeasureLowering
{
    internal static AbilityNumber.Measure Lower(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "of", "total", "count", "mostCommon", "resource", "trait", "printed");
        var cards = SelectCards(Required(fields, "of", location), location.Child("of"));
        var readings = Readings.Where(reading => fields.ContainsKey(reading.Slot)).ToList();
        if (readings.Count > 1)
            throw location.Error("a measure reads its statistic one way: total, count or mostCommon");
        if (readings.Count == 0)
        {
            Unmatched(fields, AbilityStatistics.Cards, location);
            if (fields.ContainsKey("printed"))
                throw location.Child("printed").Error("'printed' reads a characteristic a measure totals");
            return new(cards, AbilityStatistics.Cards, AbilityMeasureReading.Total, null);
        }

        var (slot, reading) = readings[0];
        var readingLocation = location.Child(slot);
        var field = Field(fields[slot], AbilityStatisticLowering.Printed(fields, location), readingLocation);
        Admit(field, reading, readingLocation);
        AdmitCards(cards, field, readingLocation);
        return new(cards, field, reading, Matching(fields, field, location));
    }

    private static readonly ImmutableArray<(string Slot, AbilityMeasureReading Reading)> Readings =
    [
        ("total", AbilityMeasureReading.Total),
        ("count", AbilityMeasureReading.Distinct),
        ("mostCommon", AbilityMeasureReading.MostCommon),
    ];

    private static void Admit(AbilityStatistic field, AbilityMeasureReading reading, AbilityLocation location)
    {
        if (reading == AbilityMeasureReading.Total && field is AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.CardType })
            throw location.Error("a card type has no amount to total");
        if (reading == AbilityMeasureReading.Distinct && field is not AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.PrintedResources
                or AbilityPrintedStatistic.CardType or AbilityPrintedStatistic.Traits })
            throw location.Error("this field has no values to tell apart");        // One card may print two equal icons, so "cards" and "icons" differ there, and no printed
        // text says which the largest group would count.
        if (reading == AbilityMeasureReading.MostCommon && field is not AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.CardType or AbilityPrintedStatistic.Traits })
            throw location.Error("only a card type or a trait has a most common value among cards");
    }

    // rr:in-play-and-out-of-play.4: "Card abilities only interact with ... cards that are in
    // play", and no token or modifier is on a card outside it, so only a printed fact is read
    // there. A ranking keeps every tied card, so the total of the statistic it ranks by adds the
    // tied cards and is not "the highest": refused until a printed card needs the extreme value.
    private static void AdmitCards(AbilityCardSelection cards, AbilityStatistic field, AbilityLocation location)
    {
        if (cards is AbilityCardSelection.Filtered { Filter.OutOfPlay: true } && AbilityStatisticLowering.IsCurrent(field))
            throw location.Error("a card outside play holds no token and takes no modifier; only a printed statistic is read there");
        if (cards is AbilityCardSelection.Ranked ranked && ranked.By == field)
            throw location.Error("a ranking keeps every tied card, so this would add the tied values; the extreme value has no spelling");
    }

    /// <summary>The receipt a reserved word names, if <paramref name="word"/> is one.</summary>
    /// <remarks>A measure and a card position read a receipt by the same word; the two spellings are ours.</remarks>
    internal static AbilityReceipt? Receipt(string word) => word switch
    {
        "discarded" => AbilityReceipt.Discarded,
        "exhausted" => AbilityReceipt.Exhausted,
        _ => null,
    };

    private static AbilityStatistic Field(AbilityValue value, bool printed, AbilityLocation location) =>
        AbilityStatisticLowering.Named(Text(value, location), printed, location)
        ?? throw location.Error($"'{Text(value, location)}' is not a field a measure can read");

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

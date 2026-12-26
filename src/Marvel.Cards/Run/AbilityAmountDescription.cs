using System.Globalization;
using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>Readable phrases for an amount, for any instruction that takes one.</summary>
/// <remarks>
/// A consumer asks for the amount's phrase and never inspects how the amount
/// is built. A measure is phrased from its receipt, field, reading and match;
/// a sum of phrased operands is phrased from its operands. An
/// amount with no phrase gives null, and the consumer keeps its own fallback.
/// </remarks>
internal static class AbilityAmountDescription
{
    /// <summary>One unit of a counted amount, as in "for each card discarded this way".</summary>
    /// <remarks>Only a receipt's card count can count a repeat or a set of targets today.</remarks>
    internal static string? Each(AbilityNumber amount) => amount is AbilityNumber.Measure { Field: AbilityReceiptField.Cards } measure
        ? $"card {Verb(measure.Of)} this way" : null;

    /// <summary>The whole amount, as in "the number of cards discarded this way".</summary>
    internal static string? Total(AbilityNumber amount) => amount switch
    {
        AbilityNumber.Constant constant => constant.Value.ToString(CultureInfo.InvariantCulture),
        AbilityNumber.Measure { Reading: AbilityMeasureReading.Distinct } measure =>
            $"the number of different {Noun(measure)} among {Cards(measure)}",
        AbilityNumber.Measure { Field: AbilityReceiptField.Cards } measure =>
            $"the number of cards {Verb(measure.Of)} this way",
        AbilityNumber.Measure measure => $"the {Noun(measure)} {On(measure)} {Cards(measure)}",
        AbilityNumber.Sum sum => Sum(sum.Operands),
        _ => null,
    };

    private static string? Sum(IEnumerable<AbilityNumber> operands)
    {
        var phrases = operands.Select(Total).ToList();
        return phrases.Count > 0 && phrases.All(phrase => phrase is not null) ? string.Join(" plus ", phrases) : null;
    }

    // Icons are on a card; a cost is of it.
    private static string On(AbilityNumber.Measure measure) =>
        measure.Field == AbilityReceiptField.PrintedCost ? "of" : "on";

    private static string Cards(AbilityNumber.Measure measure) => $"the cards {Verb(measure.Of)} this way";

    private static string Noun(AbilityNumber.Measure measure) => measure.Field switch
    {
        AbilityReceiptField.PrintedResources when measure.Matching is { } resource =>
            $"printed {AbilityBasicUseDescription.Resource(resource[0])} resources",
        AbilityReceiptField.PrintedResources => "printed resources",
        AbilityReceiptField.PrintedCost => "printed costs",
        AbilityReceiptField.BoostIcons => "boost icons",
        AbilityReceiptField.CardType => "card types",
        AbilityReceiptField.Traits when measure.Matching is { } trait => $"{trait} traits",
        AbilityReceiptField.Traits => "traits",
        AbilityReceiptField.StarIcon => "star icons",
        _ => throw new InvalidOperationException("Unknown compiled receipt field"),
    };

    private static string Verb(AbilityReceipt receipt) => receipt switch
    {
        AbilityReceipt.Discarded => "discarded",
        AbilityReceipt.Exhausted => "exhausted",
        _ => throw new InvalidOperationException("Unknown compiled receipt"),
    };
}

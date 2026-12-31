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
    internal static string? Each(AbilityNumber amount) =>
        amount is AbilityNumber.Measure { Field: AbilityStatistic.Cards, Recorded: { } receipt }
            ? $"card {AbilityReceipts.Word(receipt)} this way" : null;

    /// <summary>The whole amount, as in "the number of cards discarded this way".</summary>
    internal static string? Total(AbilityNumber amount) => amount switch
    {
        AbilityNumber.Constant constant => constant.Value.ToString(CultureInfo.InvariantCulture),
        AbilityNumber.Measure { Recorded: null } measure => OfSelection(measure),
        AbilityNumber.Measure { Reading: AbilityMeasureReading.Distinct } measure =>
            $"the number of different {Noun(measure)} among {Cards(measure)}",
        AbilityNumber.Measure { Field: AbilityStatistic.Cards } measure => $"the number of {Cards(measure)[4..]}",
        AbilityNumber.Measure measure => $"the {Noun(measure)} {On(measure)} {Cards(measure)}",
        AbilityNumber.Sum sum => Sum(sum.Operands),
        _ => null,
    };

    private static string? Sum(IEnumerable<AbilityNumber> operands)
    {
        var phrases = operands.Select(Total).ToList();
        return phrases.Count > 0 && phrases.All(phrase => phrase is not null) ? string.Join(" plus ", phrases) : null;
    }

    /// <summary>The value a ranking compares, as a tie-break names it: "cost", "SCH", "printed hit points".</summary>
    internal static string Ranked(AbilityStatistic statistic) => statistic switch
    {
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Cost } => "cost",
        AbilityStatistic.Quantity { Kind: AbilityCardQuantity.Threat } => "threat",
        AbilityStatistic.Quantity { Kind: AbilityCardQuantity.Damage } => "damage",
        AbilityStatistic.Quantity => "remaining hit points",
        AbilityStatistic.Characteristic { Base: true } printed => "printed " + AbilityValuePhrase.Stat(printed.Field),
        AbilityStatistic.Characteristic current => AbilityValuePhrase.Stat(current.Field),
        _ => throw new InvalidOperationException($"statistic '{statistic}' does not rank"),
    };

    // A statistic of the cards a selection names: tokens and icons are on a card, a value is of it.
    private static string OfSelection(AbilityNumber.Measure measure)
    {
        string cards = AbilitySelectionPhrase.Of(measure.Of);
        return measure.Field switch
        {
            AbilityStatistic.Quantity { Kind: AbilityCardQuantity.Threat } => $"the threat on {cards}",
            AbilityStatistic.Quantity { Kind: AbilityCardQuantity.Damage } => $"the damage on {cards}",
            AbilityStatistic.Quantity => $"the remaining hit points on {cards}",
            AbilityStatistic.Characteristic { Field: AbilityPrintedCharacteristics.Health, Base: true } => $"the starting hit points on {cards}",
            AbilityStatistic.Characteristic { Field: Marvel.Rules.Play.BasicUse.InUse } => $"the matching power of {cards}",
            AbilityStatistic.Characteristic { Base: true } printed => $"the printed {printed.Field} of {cards}",
            AbilityStatistic.Characteristic current => $"the {current.Field} of {cards}",
            AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Cost } => $"the total printed cost of {cards}",
            AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.BoostIcons } => $"the boost icons on {cards}",
            _ => throw new InvalidOperationException("Unknown compiled statistic of a selection"),
        };
    }

    // Icons are on a card; a cost is of it.
    private static string On(AbilityNumber.Measure measure) =>
        measure.Field is AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Cost } ? "of" : "on";

    private static string Cards(AbilityNumber.Measure measure) => $"the cards {AbilityReceipts.Word(measure.Recorded!.Value)} this way";

    private static string Noun(AbilityNumber.Measure measure) => measure.Field switch
    {
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.PrintedResources } when measure.Matching is { } resource =>
            $"printed {AbilityValuePhrase.Resource(resource[0])} resources",
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.PrintedResources } => "printed resources",
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Cost } => "printed costs",
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.BoostIcons } => "boost icons",
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.CardType } => "card types",
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Traits } when measure.Matching is { } trait => $"{trait} traits",
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Traits } => "traits",
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Star } => "star icons",
        _ => throw new InvalidOperationException("Unknown compiled receipt field"),
    };
}

using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>Readable phrases for a measure, composed from its receipt and field.</summary>
internal static class AbilityMeasureDescription
{
    /// <summary>One unit of the measure, as in "for each card discarded this way".</summary>
    internal static string Each(AbilityNumber.Measure measure) => measure.Field switch
    {
        AbilityReceiptField.Cards => $"card {Verb(measure.Of)} this way",
        AbilityReceiptField.PrintedResources => $"printed resource on the cards {Verb(measure.Of)} this way",
        _ => throw new InvalidOperationException("Unknown compiled receipt field"),
    };

    /// <summary>The whole measure, as in "the number of cards discarded this way".</summary>
    internal static string Total(AbilityNumber.Measure measure) => measure.Field switch
    {
        AbilityReceiptField.Cards => $"the number of cards {Verb(measure.Of)} this way",
        AbilityReceiptField.PrintedResources => $"the printed resources on the cards {Verb(measure.Of)} this way",
        _ => throw new InvalidOperationException("Unknown compiled receipt field"),
    };

    private static string Verb(AbilityReceipt receipt) => receipt switch
    {
        AbilityReceipt.Discarded => "discarded",
        AbilityReceipt.Exhausted => "exhausted",
        _ => throw new InvalidOperationException("Unknown compiled receipt"),
    };
}

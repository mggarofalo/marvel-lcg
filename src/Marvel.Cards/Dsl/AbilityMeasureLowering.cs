using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers a measure over the cards an earlier part of the same ability acted on.</summary>
internal static class AbilityMeasureLowering
{
    // rr:non-numerical-variable: a card ability defines X. A measure names
    // the receipt that defines it and what it reads from each receipt card.
    // The spellings of the receipts and fields are the engine's choice.
    internal static AbilityNumber.Measure Lower(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "of", "field");
        var of = Required(fields, "of", location);
        var receipt = Text(of, location.Child("of")) switch
        {
            "discarded" => AbilityReceipt.Discarded,
            "exhausted" => AbilityReceipt.Exhausted,
            var name => throw location.Child("of").Error($"'{name}' is not a receipt a measure can read"),
        };
        if (!fields.TryGetValue("field", out var field)) return new(receipt, AbilityReceiptField.Cards);
        return new(receipt, Text(field, location.Child("field")) switch
        {
            "printedResources" => AbilityReceiptField.PrintedResources,
            var name => throw location.Child("field").Error($"'{name}' is not a field a measure can read"),
        });
    }
}

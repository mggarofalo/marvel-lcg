using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers the <c>value</c> criterion of a filter: <c>by</c> a printed statistic, <c>atLeast</c> a written number.</summary>
/// <remarks>
/// A statistic of the board (a token, a current characteristic, the power in use) is refused: a
/// filter is read of decks, hands and captured occurrences, where none of them exists. Counting
/// boost icons is an occurrence, and a type and a trait are the filter's own <c>kind</c> and
/// <c>trait</c>. The slot names are the engine's choice.
/// </remarks>
internal static class AbilityCardValueLowering
{
    internal static AbilityCardValueCriterion Lower(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "by", "printed", "resource", "atLeast");
        var by = location.Child("by");
        string name = Text(Required(fields, "by", location), by);
        var field = AbilityStatisticLowering.Named(name, AbilityStatisticLowering.Printed(fields, location), by);
        if (field is not (AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Cost or AbilityPrintedStatistic.PrintedResources }
            or AbilityStatistic.Characteristic { Base: true }))
            throw by.Error($"'{name}' is not a printed value a filter compares: cost, printedResources, or a characteristic with 'printed'");
        bool resources = field is AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.PrintedResources };
        if (fields.ContainsKey("resource") && !resources)
            throw location.Child("resource").Error("only printed resources can be matched to a resource");
        long least = Integer(Required(fields, "atLeast", location), location.Child("atLeast"));
        if (least < 0) throw location.Child("atLeast").Error("a printed value is not below zero");
        return new(field, fields.TryGetValue("resource", out var resource) ? Resource(resource, location.Child("resource")).ToString() : null, least);
    }
}

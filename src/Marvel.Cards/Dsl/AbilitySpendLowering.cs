using Marvel.Rules.Play;
using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilityResourceLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers the price of <c>spend</c>: the resources a player spends to pay.</summary>
/// <remarks>
/// rr:cost.3: "a player spends resources that they generate". A price is one resource of each
/// named type (rr:resource.4), a number of any type (rr:resource.3), or a number the payer
/// chooses of one named type (rr:cost.9: a cost of X is chosen by the payer). Each price has
/// one spelling; that a chosen number is at least 1 and names one type is ours.
/// </remarks>
internal static class AbilitySpendLowering
{
    /// <summary>The word for a number the payer chooses.</summary>
    internal const string AnyNumber = "anyNumber";

    internal static AbilityCost Lower(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.Map) return new AbilityCost.Spend(ResourceTypes(value, location), PrintedOnly: false);
        var fields = Fields(value, location, "count", "distinct", "printed", "resource");
        if (fields.TryGetValue("printed", out var printed))
        {
            return fields.Count == 1 ? new AbilityCost.Spend(ResourceTypes(printed, location.Child("printed")), PrintedOnly: true)
                : throw location.Error("a printed-resource price names its types and takes no other slot");
        }
        var count = Required(fields, "count", location);
        bool distinct = AbilityEffectLowering.Marker(fields, "distinct", location);
        if (count is AbilityValue.Word { Value: AnyNumber }) return Chosen(fields, distinct, location);
        if (fields.ContainsKey("resource"))
            throw location.Child("resource").Error("a counted price of one type is written as a list of that type; 'resource' goes with a chosen number");
        int amount = AbilityCostLowering.PositiveCount(count, location.Child("count"));
        if (distinct && amount > Resources.Types.Length)
            throw location.Error("distinct resource count exceeds the resource types");
        return new AbilityCost.Spend("", PrintedOnly: false) { Generic = amount, DistinctTypes = distinct };
    }

    private static AbilityCost.SpendX Chosen(
        IReadOnlyDictionary<string, AbilityValue> fields, bool distinct, AbilityLocation location)
    {
        if (distinct) throw location.Child("distinct").Error("a chosen number of resources is of one type");
        if (!fields.TryGetValue("resource", out var resource))
            throw location.Error("a chosen number of resources names one type with 'resource'");
        return new() { Resource = ResourceType(resource, location.Child("resource")) };
    }
}

using System.Collections.Immutable;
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

    /// <summary>The refusal of <c>spend</c> as a step of an effect.</summary>
    internal const string NotAStep = "'spend' stands before the arrow or as an option of 'choose'";

    /// <summary>The options of a choice, one of which may be to spend resources.</summary>
    /// <remarks>
    /// rr:choose-option.2.1 counts among a choice's options those that "Have a cost the player
    /// cannot pay." A wild resource stands for any type there (ruling 437680ffd6d92fb8: "For a
    /// wild resource to be treated a different type of resource, it must be "spent.""). An option
    /// names its types or a count; that the other prices are refused here is ours.
    /// </remarks>
    internal static ImmutableArray<AbilityEffect> Options(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.List list) throw location.Error("expected a list of effects");
        var options = ImmutableArray.CreateBuilder<AbilityEffect>(list.Values.Count);
        for (int index = 0; index < list.Values.Count; index++)
        {
            var at = location.Item(index);
            options.Add(list.Values[index] is AbilityValue.Map { Entries.Count: 1 } node && node.Entry("spend") is { } price
                ? Option(price, at.Child("spend")) : AbilityEffectLowering.LowerEffect(list.Values[index], at));
        }
        return options.MoveToImmutable();
    }

    private static AbilityEffect.Spend Option(AbilityValue price, AbilityLocation location) =>
        Lower(price, location) is AbilityCost.Spend { PrintedOnly: false, DistinctTypes: false } spend
            ? new(spend.Resources, spend.Generic)
            : throw location.Error("a spend option names its types or a count of any type");

    private static AbilityCost.SpendX Chosen(
        IReadOnlyDictionary<string, AbilityValue> fields, bool distinct, AbilityLocation location)
    {
        if (distinct) throw location.Child("distinct").Error("a chosen number of resources is of one type");
        if (!fields.TryGetValue("resource", out var resource))
            throw location.Error("a chosen number of resources names one type with 'resource'");
        return new() { Resource = ResourceType(resource, location.Child("resource")) };
    }
}

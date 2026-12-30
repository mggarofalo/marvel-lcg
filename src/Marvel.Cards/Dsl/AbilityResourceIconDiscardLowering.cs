using static Marvel.Cards.Dsl.AbilityLowering;

namespace Marvel.Cards.Dsl;

internal static class AbilityResourceIconDiscardLowering
{
    internal static AbilityEffect.DiscardResourceIcons Lower(AbilityValue value, AbilityLocation location)
    {
        string resources = "";
        if (value is AbilityValue.Map map && map.Entry("count") is { } count)
        {
            if (map.Entries.Keys.Any(key => key is not ("count" or "resource")))
                throw location.Error("expected count and optional resource");
            if (map.Entry("resource") is { } types)
            {
                resources = AbilityResourceLowering.ResourceTypes(types, location.Child("resource"));
                if (resources.Distinct().Count() != resources.Length)
                    throw location.Error("expected distinct resource types");
            }
            value = count;
        }
        var number = Number(value, location.Child("count"));
        if (number is AbilityNumber.Constant { Value: < 0 })
            throw location.Error("discardResourceIcons requires a nonnegative count");
        return new(number) { Resources = resources };
    }
}

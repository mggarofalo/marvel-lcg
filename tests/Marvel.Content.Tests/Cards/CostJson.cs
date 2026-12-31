using System.Collections.Immutable;
using Marvel.Cards.Dsl;

namespace Marvel.Content.Tests.Cards;

/// <summary>Lowers the text before an arrow, written as a row writes it, for a test that needs its effect records.</summary>
internal static class CostJson
{
    internal static ImmutableArray<AbilityEffect> Lower(string cost)
    {
        var parsed = AbilityCatalog.Parse($$$"""
            {"cards":[{"card":"01005","abilities":[{
              "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
              "cost":{{{cost}}},"effect":{"draw":{"player":"you","count":1}}
            }]}]}
            """).Abilities[0].Cost!;
        return AbilityLowering.Cost(new AbilityValue.Map(
            new Dictionary<string, AbilityValue>(StringComparer.Ordinal) { [parsed.Kind] = parsed.Argument }),
            new AbilityLocation("01005", 0, "cost"));
    }
}

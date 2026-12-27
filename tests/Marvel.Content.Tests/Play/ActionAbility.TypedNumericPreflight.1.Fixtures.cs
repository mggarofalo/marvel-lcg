using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Xunit;

namespace Marvel.Content.Tests.Play;
internal static class ActionAbilityTypedNumericPreflightFixtures
{
    // A book macro over the general selector names its filter; a singular reference is a bare word;
    // any other word is a named query.
    private static AbilityValue From(string cards) => cards switch
    {
        "villain" => new AbilityValue.Word("theVillain"),
        "mainScheme" => new AbilityValue.Word("theMainScheme"),
        "minions" => Select(("kind", new AbilityValue.Word("minion"))),
        "minionsEngagedWithYou" => Select(("kind", new AbilityValue.Word("minion")), ("engagedWith", new AbilityValue.Word("you"))),
        "sideSchemes" => Select(("kind", new AbilityValue.Word("sideScheme"))),
        "schemes" => Select(("kind", new AbilityValue.List([new AbilityValue.Word("mainScheme"), new AbilityValue.Word("sideScheme")]))),
        _ => new AbilityValue.Map(new Dictionary<string, AbilityValue> { ["query"] = new AbilityValue.Word(cards) }),
    };

    private static AbilityValue.Map Select(params (string Field, AbilityValue Value)[] criteria) =>
        new(new Dictionary<string, AbilityValue> { ["select"] = new AbilityValue.Map(
            criteria.ToDictionary(criterion => criterion.Field, criterion => criterion.Value, StringComparer.Ordinal)) });

    internal static (AbilityRunner Runner, Dictionary<string, AbilityValue> Fields) MutableNumericRunner(string operation, string arguments, bool choice, string? cards = null)
    {
        var parsed = AbilityCatalog.Parse($$"""
            {"cards":[{"card":"01006","abilities":[{
              "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"game"},
              "cost":{"exhaust":"this"},"effect":{"{{operation}}":{{arguments}}}
            }]}]}
            """);
        var fields = ((AbilityValue.Map)parsed.Abilities[0].Effect.Argument).Entries.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        var effect = new AbilityNode(operation, new AbilityValue.Map(fields));
        if (cards is not null)
        {
            effect = new AbilityNode("chooseCard", new AbilityValue.Map(new Dictionary<string, AbilityValue> { ["from"] = From(cards), ["effect"] = new AbilityValue.Map(new Dictionary<string, AbilityValue> { [operation] = effect.Argument }), }));
        }
        else if (choice)
        {
            effect = new AbilityNode("choose", new AbilityValue.Map(new Dictionary<string, AbilityValue> { ["options"] = new AbilityValue.List([new AbilityValue.Map(new Dictionary<string, AbilityValue> { [operation] = effect.Argument }), new AbilityValue.Map(new Dictionary<string, AbilityValue> { ["draw"] = new AbilityValue.Map(new Dictionary<string, AbilityValue> { ["player"] = new AbilityValue.Word("you"), ["count"] = new AbilityValue.Number(1), }), }), ]), }));
        }

        return (new AbilityRunner(new AbilityBook([parsed.Abilities[0] with { Effect = effect },
            .. AuthoredCards.Book.Abilities.Where(ability => ability.Effect.Kind == "defineProfile")], parsed.Authored) { Macros = AuthoredCards.Book.Macros }), fields);
    }
}

using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Xunit;

namespace Marvel.Content.Tests.Cards;

/// <summary>A choice of a card inside an attack's or a thwart's effect is held to its bounds when the book loads.</summary>
/// <remarks>The bounds are engine choices; each is refused by a message that names it.</remarks>
public sealed class PowerChoiceLoweringTests
{
    private const string Enemies = """{"select":{"kind":["villain","minion"]}}""";
    private const string Schemes = """{"select":{"kind":["mainScheme","sideScheme"]}}""";
    private const string Deal = """{"dealDamage":{"cards":"chosen","amount":1}}""";
    private const string Choice = """{"chooseCard":{"from":ENEMIES,"effect":DEAL}}""";

    [Theory]
    [InlineData("""{"attack":{"target":"theVillain","effect":{"seq":[{"dealDamage":{"cards":"theVillain","amount":1}},CHOICE]}}}""")]
    [InlineData("""{"attack":{"effect":{"seq":[{"dealDamage":{"cards":{"select":{"kind":"minion"}},"amount":1}},CHOICE]}}}""")]
    [InlineData("""{"attack":{"target":"theVillain","effect":{"then":{"effect":{"dealDamage":{"cards":"theVillain","amount":1}},"then":CHOICE}}}}""")]
    [InlineData("""{"attack":{"target":"theVillain","effect":{"seq":[{"dealDamage":{"cards":"theVillain","amount":1}},{"if":{"test":{"finalStep":"true"},"then":CHOICE}}]}}}""")]
    [InlineData("""{"seq":[{"attack":{"target":"theVillain","effect":{"seq":[{"dealDamage":{"cards":"theVillain","amount":1}},CHOICE]}}},{"ready":"you"}]}""")]
    public void AChoiceThatEndsItsPowerLoads(string body)
    {
        Assert.NotNull(Runner(body));
    }

    [Theory]
    [InlineData("""{"attack":{"target":ENEMIES,"count":2,"as":"struck","effect":{"seq":[{"dealDamage":{"cards":{"bound":"struck"},"amount":1}},CHOICE]}}}""",
        "needs an attack or thwart aimed at one card or at none")]
    [InlineData("""{"legalPractice":{"schemes":SCHEMES,"power":{"thwart":{"target":"chosen","effect":{"seq":[{"removeThreat":{"scheme":"chosen","amount":1}},{"chooseCard":{"from":SCHEMES,"effect":{"removeThreat":{"scheme":"chosen","amount":1}}}}]}}}}}""",
        "needs an attack or thwart aimed at one card or at none")]
    [InlineData("""{"attack":{"target":"theVillain","effect":{"seq":[CHOICE,{"dealDamage":{"cards":"theVillain","amount":1}}]}}}""",
        "is the last thing that power does")]
    [InlineData("""{"attack":{"target":"theVillain","effect":{"then":{"effect":CHOICE,"then":{"dealDamage":{"cards":"theVillain","amount":1}}}}}}""",
        "is the last thing that power does")]
    [InlineData("""{"attack":{"target":"theVillain","effect":{"seq":[{"dealDamage":{"cards":"theVillain","amount":1}},{"chooseCard":{"chooser":"firstPlayer","from":ENEMIES,"effect":DEAL}}]}}}""",
        "no 'chooser'")]
    [InlineData("""{"attack":{"target":"theVillain","effect":{"seq":[{"dealDamage":{"cards":"theVillain","amount":1}},{"chooseCard":{"from":{"select":{"kind":"minion","in":"encounterDiscardPile"}},"effect":DEAL}}]}}}""",
        "made from a select of cards in play")]
    [InlineData("""{"attack":{"target":"theVillain","effect":{"seq":[{"dealDamage":{"cards":"theVillain","amount":1}},{"chooseCard":{"from":ENEMIES,"effect":{"choose":{"options":[DEAL,{"ready":"you"}]}}}}]}}}""",
        "does plain instructions to the card chosen, not 'choose'")]
    [InlineData("""{"attack":{"effect":{"dealDamage":{"cards":"chosen","amount":1}}}}""",
        "an attack with no target has no 'chosen' outside a choice in its effect")]
    public void AChoiceOutsideTheBoundsIsRefusedByName(string body, string expected)
    {
        var failure = Assert.Throws<AbilityException>(() => Runner(body));

        Assert.Contains(expected, failure.Message, StringComparison.Ordinal);
    }

    private static AbilityRunner Runner(string body) => new(AbilityCatalog.Parse("""
        {"cards":[{"card":"05030","abilities":[{
          "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this","form":"hero"},
          "effect":BODY}]}]}
        """.Replace("BODY", body, StringComparison.Ordinal)
        .Replace("CHOICE", Choice, StringComparison.Ordinal).Replace("ENEMIES", Enemies, StringComparison.Ordinal)
        .Replace("SCHEMES", Schemes, StringComparison.Ordinal).Replace("DEAL", Deal, StringComparison.Ordinal)));
}

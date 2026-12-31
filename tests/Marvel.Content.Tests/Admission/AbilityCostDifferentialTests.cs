using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Admission;

/// <summary>
/// The cost differential: each part before the arrow keeps the effect record its words lower
/// to, and the engine holds the payment's answer to that record's contract wherever a test
/// asks whether a cost can be paid.
/// </summary>
public sealed class AbilityCostDifferentialTests
{
    // rr:cost-arrow-icon: "everything before the arrow is a cost". The words there are effect
    // words, so each part has an effect record; a word only a cost uses has none.
    [Fact]
    [Rule("rr:cost-arrow-icon")]
    public void EachPartBeforeTheArrowKeepsItsEffectRecord()
    {
        var parts = Ability("""{"and":[{"exhaust":"this"},{"dealEncounterCard":"you"},{"chooseCard":{"from":{"select":{"in":"yourHand"}},"effect":{"discard":"chosen"}}}]}""").CostParts;

        Assert.Equal(3, parts.Length);
        Assert.Equal(AbilityCardInstruction.Exhaust, Assert.IsType<AbilityEffect.CardAction>(parts[0]).Instruction);
        Assert.Null(parts[1]);
        Assert.IsType<AbilityCostEffect.ChooseCards>(parts[2]);
    }

    [Fact]
    public void ACostOfOnePartKeepsOneRecord() =>
        Assert.IsType<AbilityEffect.Heal>(Assert.Single(Ability("""{"heal":{"card":"you","amount":1}}""").CostParts));

    [Fact]
    public void AnAbilityWithoutACostKeepsNone() =>
        Assert.Empty(Assert.Single(AbilityLowering.Book(AbilityCatalog.Parse(Row(cost: null))).On("14006")).CostParts);

    // Were the switch off, every other test would pass without the comparison having been made.
    [Fact]
    public void TheComparisonIsOnForThisAssembly() =>
        Assert.True(AppContext.TryGetSwitch(AbilityCostDifferential.Switch, out bool on) && on);

    private static CompiledCardAbility Ability(string cost) =>
        Assert.Single(AbilityLowering.Book(AbilityCatalog.Parse(Row(cost))).On("14006"));

    private static string Row(string? cost) =>
        "{\"cards\":[{\"card\":\"14006\",\"abilities\":[{\"trigger\":{\"event\":\"WhenActionTriggered\",\"timing\":\"Action\",\"subject\":\"this\"},"
        + (cost is null ? "" : "\"cost\":" + cost + ",")
        + "\"effect\":{\"dealDamage\":{\"cards\":\"you\",\"amount\":1}}}]}]}";
}

using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Xunit;

namespace Marvel.Content.Tests.Cards;

/// <summary>"Exhaust an ally you control → add that ally's matching power to your hero's power for this use", as general words.</summary>
public sealed class BasicUseAllyLoweringTests
{
    private const string Cost = """{"chooseCard":{"from":{"select":{"kind":"ally","controller":"you"}},"effect":{"exhaust":"chosen"}}}""";
    private const string Boost = """{"grant":{"card":"you","keyword":"basicPower","amount":{"measure":{"of": "exhausted", "total": "basicPower"}},"during":"basicPower"}}""";
    private const string Use = """{"event":"WhenBasicPowerInitiated","timing":"Interrupt","actor":"you","form":"hero","player":"you"}""";

    private static AbilityBook Book(string effect, string? cost = Cost, string trigger = Use) =>
        AbilityCatalog.Parse($$$"""
        {"cards":[{"card":"06032","abilities":[{
          "trigger":{{{trigger}}},
          {{{(cost is null ? "" : $"\"cost\":{cost},")}}}"effect":{{{effect}}}
        }]}]}
        """);

    [Fact]
    public void TheRowIsAChosenExhaustionAndAGrantOfTheExhaustedCardsMatchingPower()
    {
        var program = AbilityLowering.Book(Book(Boost));
        var ability = Assert.Single(program.Abilities);

        var cost = Assert.IsType<AbilityCostEffect.ChooseCards>(Assert.Single(ability.Cost));
        Assert.True(cost.Exhausts);
        Assert.True(cost.Filter.SelectsAlliesYouControl);
        var grant = Assert.IsType<AbilityEffect.GrantField>(ability.Effect);
        Assert.Equal(BasicUse.InUse, grant.Field);
        Assert.IsType<AbilityGrantPeriod.BasicPower>(grant.Lasts);
        var amount = Assert.IsType<AbilityNumber.Measure>(grant.Amount);
        Assert.Equal(new AbilityStatistic.Characteristic(BasicUse.InUse, Base: false), amount.Field);
        Assert.Equal(AbilityReceipt.Exhausted, Assert.IsType<AbilityCardSelection.Receipt>(amount.Of).Of);
        Assert.Null(amount.Recorded);
    }

    [Theory]
    [InlineData("""{"event":"WhenActionTriggered","timing":"Action","subject":"this","form":"hero"}""")]
    [InlineData("""{"event":"WhenAttackInitiated","timing":"Interrupt","actor":"you"}""")]
    public void AMatchingPowerIsReadOnlyWhereTheAbilityAnswersAUseOfABasicPower(string trigger)
    {
        // "matching" means the power the basic power in use names (rr:basic-power.1), so there must be one.
        string effect = """{"dealDamage":{"cards":"theVillain","amount":{"measure":{"of": "exhausted", "total": "basicPower"}}}}""";

        var error = Assert.Throws<AbilityException>(() => AbilityLowering.Book(Book(effect, trigger: trigger)));

        Assert.Contains("the ability must answer a use of one", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"chooseCard":{"from":{"select":{"kind":"ally","controller":"you"}},"effect":{"exhaust":"chosen"},"matchingBasicPower":"true"}}""", Boost, "matchingBasicPower")]
    [InlineData(Cost, """{"grant":{"card":"you","keyword":"basicPower","amount":"exhaustedAllyPower","during":"basicPower"}}""", "expected a number")]
    public void TheWordsThatSaidItOfOneCardAreNoLongerRead(string cost, string effect, string says)
    {
        var error = Assert.Throws<AbilityException>(() => AbilityLowering.Book(Book(effect, cost)));

        Assert.Contains(says, error.Message, StringComparison.Ordinal);
    }
}

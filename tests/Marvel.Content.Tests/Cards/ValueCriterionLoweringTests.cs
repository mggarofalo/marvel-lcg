using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Xunit;

namespace Marvel.Content.Tests.Cards;

/// <summary>What the <c>value</c> criterion and the <c>mostCommon</c> reading lower to, and what is refused at load.</summary>
public sealed class ValueCriterionLoweringTests
{
    [Fact]
    public void ACriterionNamesAPrintedStatisticAndAWrittenNumber()
    {
        Assert.Equal(new AbilityCardValueCriterion(AbilityStatistics.PrintedHealth, null, 6),
            Criterion("\"by\":\"health\",\"printed\":\"true\",\"atLeast\":6"));
        Assert.Equal(new AbilityCardValueCriterion(AbilityStatistics.Cost, null, 0), Criterion("\"by\":\"cost\",\"atLeast\":0"));
        Assert.Equal(new AbilityCardValueCriterion(new AbilityStatistic.Printed(AbilityPrintedStatistic.PrintedResources), Resources.Energy.ToString(), 1),
            Criterion("\"by\":\"printedResources\",\"resource\":\"energy\",\"atLeast\":1"));
    }

    [Theory]
    [InlineData("\"by\":\"health\",\"atLeast\":6", "is not a printed value a filter compares")]
    [InlineData("\"by\":\"threat\",\"atLeast\":1", "is not a printed value a filter compares")]
    [InlineData("\"by\":\"damage\",\"atLeast\":1", "is not a printed value a filter compares")]
    [InlineData("\"by\":\"remainingHealth\",\"atLeast\":1", "is not a printed value a filter compares")]
    [InlineData("\"by\":\"boostIcons\",\"atLeast\":1", "is not a printed value a filter compares")]
    [InlineData("\"by\":\"type\",\"atLeast\":1", "is not a printed value a filter compares")]
    [InlineData("\"by\":\"traits\",\"atLeast\":1", "is not a printed value a filter compares")]
    [InlineData("\"by\":\"hitPoints\",\"atLeast\":1", "is not a printed value a filter compares")]
    [InlineData("\"by\":\"cost\",\"resource\":\"energy\",\"atLeast\":1", "only printed resources")]
    [InlineData("\"by\":\"cost\",\"atLeast\":-1", "not below zero")]
    [InlineData("\"by\":\"cost\"", "atLeast")]
    [InlineData("\"atLeast\":1", "by")]
    [InlineData("\"by\":\"cost\",\"atLeast\":{\"count\":{\"select\":{}}}", "")]
    [InlineData("\"by\":\"cost\",\"atMost\":1", "")]
    public void ACriterionComparesOnlyAPrintedValueWithAWrittenNumber(string criterion, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => Criterion(criterion));
        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACriterionStandsInASelectASearchAndATriggerRole()
    {
        const string value = "\"value\":{\"by\":\"cost\",\"atLeast\":2}";
        var expected = new AbilityCardValueCriterion(AbilityStatistics.Cost, null, 2);
        var searched = Ability("{\"event\":\"WhenActionTriggered\",\"timing\":\"Action\",\"subject\":\"this\",\"form\":\"hero\"}",
            "{\"search\":{\"in\":\"yourDeck\",\"for\":{\"kind\":\"ally\"," + value + "},\"then\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"ownerHand\"}}}}");
        var role = Ability("{\"event\":\"WhenCardPlayed\",\"timing\":\"Response\",\"player\":\"you\",\"subject\":{\"kind\":\"event\"," + value + "}}",
            "{\"draw\":{\"player\":\"you\",\"count\":1}}");

        Assert.Equal(expected, Criterion("\"by\":\"cost\",\"atLeast\":2"));
        Assert.Contains("Value = AbilityCardValueCriterion", searched.Effect.ToString(), StringComparison.Ordinal);
        Assert.Contains("Value = AbilityCardValueCriterion", role.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"mostCommon\":\"type\"", AbilityPrintedStatistic.CardType)]
    [InlineData("\"mostCommon\":\"traits\"", AbilityPrintedStatistic.Traits)]
    public void TheMostCommonReadingTakesATypeOrATrait(string reading, AbilityPrintedStatistic statistic)
    {
        var measure = Assert.IsType<AbilityNumber.Measure>(MeasureSelectionLoweringTests.Lower(
            "{\"measure\":{\"of\":{\"select\":{\"in\":\"yourHand\"}}," + reading + "}}"));

        Assert.Equal(AbilityMeasureReading.MostCommon, measure.Reading);
        Assert.Equal(new AbilityStatistic.Printed(statistic), measure.Field);
    }

    [Theory]
    [InlineData("\"mostCommon\":\"printedResources\"", "only a card type or a trait")]
    [InlineData("\"mostCommon\":\"cost\"", "only a card type or a trait")]
    [InlineData("\"mostCommon\":\"damage\"", "only a card type or a trait")]
    [InlineData("\"mostCommon\":\"type\",\"count\":\"type\"", "one way")]
    [InlineData("\"mostCommon\":\"type\",\"total\":\"cost\"", "one way")]
    public void AMostCommonValueOfAnythingElseIsRefused(string reading, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => MeasureSelectionLoweringTests.Lower(
            "{\"measure\":{\"of\":\"this\"," + reading + "}}"));
        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    private static AbilityCardValueCriterion? Criterion(string criterion) =>
        Assert.IsType<AbilityCardSelection.Filtered>(Assert.IsType<AbilityNumber.Count>(MeasureSelectionLoweringTests.Lower(
            "{\"count\":{\"select\":{\"kind\":\"minion\",\"value\":{" + criterion + "}}}}")).Cards).Filter.Value;

    private static CompiledCardAbility Ability(string trigger, string effect) => Assert.Single(AbilityLowering.Book(AbilityCatalog.Parse(
        "{\"cards\":[{\"card\":\"14006\",\"abilities\":[{\"trigger\":" + trigger + ",\"effect\":" + effect + "}]}]}")).On("14006"));
}

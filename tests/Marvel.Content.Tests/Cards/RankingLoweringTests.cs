using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Xunit;

namespace Marvel.Content.Tests.Cards;

/// <summary>What <c>minBy</c> and <c>maxBy</c> rank by, and which rankings are refused at load.</summary>
public sealed class RankingLoweringTests
{
    [Fact]
    public void ARankingNamesAnyStatisticThatGivesACardOneNumber()
    {
        Assert.Equal(AbilityStatistics.PrintedHealth, By("\"by\":\"health\",\"printed\":\"true\""));
        Assert.Equal(AbilityStatistics.Current("health"), By("\"by\":\"health\""));
        Assert.Equal(new AbilityStatistic.Characteristic("attack", Base: true), By("\"by\":\"attack\",\"printed\":\"true\""));
        Assert.Equal(AbilityStatistics.Damage, By("\"by\":\"damage\""));
        Assert.Equal(AbilityStatistics.Threat, By("\"by\":\"threat\""));
        Assert.Equal(AbilityStatistics.RemainingHealth, By("\"by\":\"remainingHealth\""));
        Assert.Equal(AbilityStatistics.Cost, By("\"by\":\"cost\""));
    }

    [Theory]
    [InlineData("\"by\":\"printedHealth\"", "is not a card ranking")]
    [InlineData("\"by\":\"basicPower\"", "is not a card ranking")]
    [InlineData("\"by\":\"printedResources\"", "is not a card ranking")]
    [InlineData("\"by\":\"type\"", "is not a card ranking")]
    [InlineData("\"by\":\"boostIcons\"", "is not a card ranking")]
    [InlineData("\"by\":\"cost\",\"printed\":\"true\"", "has no printed value apart")]
    [InlineData("\"by\":\"attack\",\"printed\":\"false\"", "expected 'true'")]
    public void AStatisticThatDoesNotRankIsRefused(string by, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => By(by));
        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"alterEgo\"", "attack")]
    [InlineData("[\"hero\",\"alterEgo\"]", "attack")]
    [InlineData("\"ally\"", "scheme")]
    [InlineData("\"upgrade\"", "health")]
    public void ARankingByACharacteristicNamesOnlyKindsThatHaveIt(string kinds, string by)
    {
        // Ruling e42804287abaeed1: "Since Alter-Egos do not have an ATK value, they are not valid
        // targets", so the row leaves such a kind out and it is never ranked as zero.
        var failure = Assert.Throws<AbilityException>(() => Lower(
            "{\"maxBy\":{\"of\":{\"select\":{\"kind\":" + kinds + "}},\"by\":\"" + by + "\"}}"));
        Assert.Contains("to rank by", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AKindIsNotAskedForAValueReadOnItsCorrespondingCardOrForATokenOrACost()
    {
        // The value is the corresponding villain's, and every card may hold a token or print a cost.
        Assert.Equal(AbilityStatistics.Current("attack"), Lower(
            """{"maxBy":{"of":{"select":{"kind":"sideScheme"}},"by":"attack","on":"corresponding"}}""").By);
        Assert.Equal(AbilityStatistics.Threat, Lower("""{"maxBy":{"of":{"select":{"kind":"alterEgo"}},"by":"threat"}}""").By);
        Assert.Equal(AbilityStatistics.Cost, Lower("""{"maxBy":{"of":{"select":{"kind":"alterEgo"}},"by":"cost"}}""").By);
        Assert.Equal(AbilityStatistics.Current("attack"), Lower("""{"maxBy":{"of":{"select":{"kind":["hero","ally"]}},"by":"attack"}}""").By);
        Assert.Equal(AbilityStatistics.Current("thwart"), Lower("""{"maxBy":{"of":{"select":{"kind":["hero","ally"]}},"by":"thwart"}}""").By);
    }

    private static AbilityStatistic By(string by) =>
        Lower("{\"maxBy\":{\"of\":{\"select\":{\"kind\":\"minion\"}}," + by + "}}").By;

    private static AbilityCardSelection.Ranked Lower(string selection)
    {
        const string trigger = """{"event":"WhenActionTriggered","timing":"Action","subject":"this","form":"hero"}""";
        string effect = """{"dealDamage":{"cards":""" + selection + ""","amount":1}}""";
        var book = AbilityCatalog.Parse(
            """{"cards":[{"card":"14006","abilities":[{"trigger":""" + trigger + ""","effect":""" + effect + "}]}]}");
        var damage = Assert.IsType<AbilityEffect.Damage>(Assert.Single(AbilityLowering.Book(book).On("14006")).Effect);
        return Assert.IsType<AbilityCardSelection.Ranked>(damage.Cards);
    }
}

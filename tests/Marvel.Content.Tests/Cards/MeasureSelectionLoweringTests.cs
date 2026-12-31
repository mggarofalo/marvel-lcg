using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Cards;

/// <summary>What a measure over a selection lowers to, and which spellings are refused at load.</summary>
public sealed class MeasureSelectionLoweringTests
{
    private static readonly AbilityCardSelection This = new AbilityCardSelection.Bound(AbilityCardBinding.This);

    [Fact]
    public void EachStatisticNameLowersToItsStatisticOverTheCardsNamed()
    {
        Assert.Equal(Total(AbilityStatistics.Threat), Lower("""{"measure":{"of":"this","total":"threat"}}"""));
        Assert.Equal(Total(AbilityStatistics.Damage), Lower("""{"measure":{"of":"this","total":"damage"}}"""));
        Assert.Equal(Total(AbilityStatistics.RemainingHealth), Lower("""{"measure":{"of":"this","total":"remainingHealth"}}"""));
        Assert.Equal(Total(AbilityStatistics.BoostIcons), Lower("""{"measure":{"of":"this","total":"boostIcons"}}"""));
        Assert.Equal(Total(AbilityStatistics.Cost), Lower("""{"measure":{"of":"this","total":"cost"}}"""));
        Assert.Equal(Total(AbilityStatistics.Current("recover")), Lower("""{"measure":{"of":"this","total":"recover"}}"""));
        Assert.Equal(Total(AbilityStatistics.Current("printed_stage")), Lower("""{"measure":{"of":"this","total":"printed_stage"}}"""));
        Assert.Equal(Total(AbilityStatistics.PrintedHealth), Lower("""{"measure":{"of":"this","total":"health","printed":"true"}}"""));
        Assert.Equal(Total(new AbilityStatistic.Characteristic("thwart", Base: true)),
            Lower("""{"measure":{"of":"this","total":"thwart","printed":"true"}}"""));
        Assert.Equal(Total(AbilityStatistics.Cards), Lower("""{"measure":{"of":"this"}}"""));
    }

    [Fact]
    public void AMeasureOverASelectionReadsTheSelectionAndOverAReceiptEveryRecordedCardOfAPrintedFact()
    {
        var selected = Assert.IsType<AbilityNumber.Measure>(Lower(
            """{"measure":{"of":{"select":{"in":"yourHand"}},"total":"printedResources","resource":"mental"}}"""));
        var exhausted = Assert.IsType<AbilityNumber.Measure>(Lower("""{"measure":{"of":"exhausted","total":"attack"}}"""));
        var discarded = Assert.IsType<AbilityNumber.Measure>(Lower("""{"measure":{"of":"discarded","total":"cost"}}"""));

        Assert.IsType<AbilityCardSelection.Filtered>(selected.Of);
        Assert.Null(selected.Recorded);
        Assert.Equal(Resources.Mental.ToString(), selected.Matching);
        // A value modifiers change is read of the receipt cards that are still the copies acted on.
        Assert.Equal(AbilityReceipt.Exhausted, exhausted.Receipt);
        Assert.Null(exhausted.Recorded);
        Assert.Equal(AbilityReceipt.Discarded, discarded.Recorded);
    }

    [Theory]
    [InlineData("""{"of":"this","total":"cost","printed":"true"}""", "has no printed value apart")]
    [InlineData("""{"of":"this","total":"threat","printed":"true"}""", "has no printed value apart")]
    [InlineData("""{"of":"this","total":"basicPower","printed":"true"}""", "has no printed value apart")]
    [InlineData("""{"of":"this","total":"attack","printed":"false"}""", "expected 'true'")]
    [InlineData("""{"of":"this","printed":"true"}""", "reads a characteristic")]
    [InlineData("""{"of":"this","total":"cannot_be_stunned"}""", "not a field")]
    [InlineData("""{"of":"this","count":"attack"}""", "no values to tell apart")]
    [InlineData("""{"of":"this","count":"damage"}""", "no values to tell apart")]
    public void AStatisticIsSpelledOneWayAndOnlyACharacteristicACardPrintsIsRead(string measure, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => Lower("{\"measure\":" + measure + "}"));
        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [Rule("rr:in-play-and-out-of-play")]
    [InlineData("damage")]
    [InlineData("threat")]
    [InlineData("remainingHealth")]
    [InlineData("attack")]
    [InlineData("basicPower")]
    public void ATokenOrACurrentValueIsNotReadOfCardsOutsidePlay(string statistic)
    {
        // rr:in-play-and-out-of-play.4: "Card abilities only interact with, and can only target,
        // cards that are in play". A printed fact is read anywhere the cards may be seen.
        var failure = Assert.Throws<AbilityException>(() => Lower(
            """{"measure":{"of":{"select":{"in":"yourDiscardPile"}},"total":""" + "\"" + statistic + "\"}}"));
        Assert.Contains("only a printed statistic is read there", failure.Message, StringComparison.Ordinal);

        Assert.IsType<AbilityNumber.Measure>(Lower("""{"measure":{"of":{"select":{"in":"yourDiscardPile"}},"total":"cost"}}"""));
        Assert.IsType<AbilityNumber.Measure>(Lower(
            """{"measure":{"of":{"select":{"in":"yourDiscardPile"}},"total":"attack","printed":"true"}}"""));
    }

    [Theory]
    [Rule("rr:search")]
    [InlineData("""{"select":{"in":"yourDeck"}}""")]
    [InlineData("""{"select":{"in":"encounterDeck","kind":"minion"}}""")]
    [InlineData("""{"topOf":"encounterDeck"}""")]
    [InlineData("""{"atRandom":{"player":"you","count":1}}""")]
    public void AMeasureDoesNotSayWhatAHiddenAreaHoldsOrTakeACard(string cards)
    {
        // rr:search: only a search looks through a deck. The top of a deck and a random card are
        // read by the action that takes them.
        Assert.Throws<AbilityException>(() => Lower("{\"measure\":{\"of\":" + cards + ",\"total\":\"cost\"}}"));
    }

    [Fact]
    public void TheTotalOfTheStatisticARankingRanksByIsRefusedAndAnotherIsRead()
    {
        // Every tied card is kept, so the total would add the tied values and is not "the highest".
        const string ranked = """{"maxBy":{"of":{"select":{"kind":"minion"}},"by":"threat"}}""";
        var failure = Assert.Throws<AbilityException>(() => Lower("{\"measure\":{\"of\":" + ranked + ",\"total\":\"threat\"}}"));

        Assert.Contains("every tied card", failure.Message, StringComparison.Ordinal);
        Assert.IsType<AbilityNumber.Measure>(Lower("{\"measure\":{\"of\":" + ranked + ",\"total\":\"damage\"}}"));
    }

    [Theory]
    [InlineData("""{"tokensOn":"this"}""")]
    [InlineData("""{"damageOn":"this"}""")]
    [InlineData("""{"remainingHealth":"this"}""")]
    [InlineData("""{"startingHealth":"this"}""")]
    [InlineData("""{"boostIcons":"this"}""")]
    [InlineData("""{"sumPrintedCost":"this"}""")]
    [InlineData("""{"modified":{"card":"this","field":"attack"}}""")]
    public void TheWordsAMeasureReplacedAreNoLongerAmounts(string amount)
    {
        var failure = Assert.Throws<AbilityException>(() => Lower(amount));
        Assert.Contains("is not a numeric operation", failure.Message, StringComparison.Ordinal);
    }

    private static AbilityNumber.Measure Total(AbilityStatistic statistic) => AbilityStatistics.Total(This, statistic);

    internal static AbilityNumber Lower(string amount)
    {
        const string trigger = """{"event":"WhenActionTriggered","timing":"Action","subject":"this","form":"hero"}""";
        string effect = """{"dealDamage":{"cards":"theVillain","amount":""" + amount + "}}";
        var book = AbilityCatalog.Parse(
            """{"cards":[{"card":"14006","abilities":[{"trigger":""" + trigger + ""","effect":""" + effect + "}]}]}");
        return Assert.IsType<AbilityEffect.Damage>(Assert.Single(AbilityLowering.Book(book).On("14006")).Effect).Amount;
    }
}

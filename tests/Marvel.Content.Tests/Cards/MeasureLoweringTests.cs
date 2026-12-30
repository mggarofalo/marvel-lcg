using Marvel.Cards.Dsl;
using Xunit;

namespace Marvel.Content.Tests.Cards;

// A measure lowers to one typed reading of one receipt field, and refuses a reading the field cannot give.
public sealed class MeasureLoweringTests
{
    [Theory]
    [InlineData("""{"of":"discarded"}""", AbilityReceiptField.Cards, AbilityMeasureReading.Total, null)]
    [InlineData("""{"of":"exhausted","total":"printedResources"}""", AbilityReceiptField.PrintedResources, AbilityMeasureReading.Total, null)]
    [InlineData("""{"of":"discarded","total":"printedResources","resource":"energy"}""", AbilityReceiptField.PrintedResources, AbilityMeasureReading.Total, "Y")]
    [InlineData("""{"of":"discarded","count":"printedResources"}""", AbilityReceiptField.PrintedResources, AbilityMeasureReading.Distinct, null)]
    [InlineData("""{"of":"discarded","total":"cost"}""", AbilityReceiptField.PrintedCost, AbilityMeasureReading.Total, null)]
    [InlineData("""{"of":"discarded","total":"boostIcons"}""", AbilityReceiptField.BoostIcons, AbilityMeasureReading.Total, null)]
    [InlineData("""{"of":"discarded","count":"type"}""", AbilityReceiptField.CardType, AbilityMeasureReading.Distinct, null)]
    [InlineData("""{"of":"discarded","total":"traits","trait":"THWART"}""", AbilityReceiptField.Traits, AbilityMeasureReading.Total, "THWART")]
    [InlineData("""{"of":"discarded","total":"star"}""", AbilityReceiptField.StarIcon, AbilityMeasureReading.Total, null)]
    public void EachFieldLowersToItsTypedReading(
        string measure, AbilityReceiptField field, AbilityMeasureReading reading, string? matching)
    {
        var lowered = Assert.IsType<AbilityNumber.Measure>(Lower(measure));
        Assert.Equal(field, lowered.Field);
        Assert.Equal(reading, lowered.Reading);
        Assert.Equal(matching, lowered.Matching);
    }

    [Theory]
    [InlineData("""{"of":"discarded","total":"cost","count":"type"}""", "not both")]
    [InlineData("""{"of":"discarded","total":"type"}""", "no amount to total")]
    [InlineData("""{"of":"discarded","count":"cost"}""", "no values to tell apart")]
    [InlineData("""{"of":"discarded","count":"star"}""", "no values to tell apart")]
    [InlineData("""{"of":"discarded","total":"cost","resource":"energy"}""", "only printed resources")]
    [InlineData("""{"of":"discarded","resource":"energy"}""", "only printed resources")]
    [InlineData("""{"of":"discarded","total":"printedResources","trait":"THWART"}""", "only traits")]
    [InlineData("""{"of":"discarded","total":"printedResources","resource":"X"}""", "resource type")]
    [InlineData("""{"of":"discarded","total":"health"}""", "not a field")]
    [InlineData("""{"of":"played"}""", "not a receipt")]
    public void AReadingTheFieldCannotGiveIsRefused(string measure, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => Lower(measure));
        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    private const string Trigger =
        """{"event":"WhenActionTriggered","timing":"Action","subject":"this","form":"hero"}""";

    private static AbilityNumber Lower(string measure)
    {
        string effect = """{"dealDamage":{"cards":"theVillain","amount":{"measure":""" + measure + "}}}";
        var book = AbilityCatalog.Parse(
            """{"cards":[{"card":"14006","abilities":[{"trigger":""" + Trigger + ""","effect":""" + effect + "}]}]}");
        return Assert.IsType<AbilityEffect.Damage>(Assert.Single(AbilityLowering.Book(book).On("14006")).Effect).Amount;
    }
}

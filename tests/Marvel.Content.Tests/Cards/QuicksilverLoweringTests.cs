using Marvel.Cards.Dsl;
using Xunit;

namespace Marvel.Content.Tests.Cards;

// Malformed shapes of the vocabulary the Quicksilver pack added are refused before gameplay.
public sealed class QuicksilverLoweringTests
{
    private const string Trigger =
        """{"event":"WhenActionTriggered","timing":"Action","subject":"this","form":"hero"}""";

    [Theory]
    [InlineData("""{"chooseHealRecipients":{"from":{"select":{"kind":["hero","alterEgo","ally"]} },"amount":1}}""", "maximum")]
    [InlineData("""{"chooseHealRecipients":{"from":{"select":{"kind":["hero","alterEgo","ally"]} },"amount":0,"maximum":2}}""", "amount")]
    [InlineData("""{"chooseStatusRecipients":{"from":{"select": {"kind": ["villain", "minion"]}},"status":"stunned","maximum":2,"count":2}}""", "either")]
    [InlineData("""{"boostBasicUse":{"measure":{"of":"paid"}}}""", "boostBasicUse")]
    [InlineData("""{"seqEachTargeted":[{"draw":{"player":"you","count":1}}]}""", "choice option")]
    public void NewEffectsRefuseAnyOtherShape(string effect, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Book(Book(Ability(effect))));
        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void APrintedXCostAcceptsOnlyThePrintedSpelling()
    {
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Book(Book(
            Ability("""{"draw":{"player":"you","count":1}}""", """ "cost":{"spendX":"energy"}, """))));
        Assert.Contains("printed", failure.Message, StringComparison.Ordinal);

        var program = AbilityLowering.Book(Book(
            Ability("""{"draw":{"player":"you","count":1}}""", """ "cost":{"spendX":"printed"}, """)));
        var cost = Assert.IsType<AbilityCostEffect.SpendChosen>(Assert.Single(Assert.Single(program.On("14006")).Cost));
        Assert.Null(cost.Resource);
    }

    private static string Ability(string effect, string extra = "") =>
        $$"""{"trigger":{{Trigger}},{{extra}}"effect":{{effect}}}""";

    private static AbilityBook Book(string abilities) =>
        AbilityCatalog.Parse($$"""{"cards":[{"card":"14006","abilities":[{{abilities}}]}]}""");
}

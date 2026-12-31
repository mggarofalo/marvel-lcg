using Marvel.Cards.Dsl;
using Xunit;

namespace Marvel.Content.Tests.Cards;

// "The villain" and "the main scheme" are bare-word references, and a query name with no
// meaning of its own is not a word.
public sealed class SingularReferenceLoweringTests
{
    [Theory]
    [InlineData("theVillain", AbilityCardQuery.Villain)]
    [InlineData("theMainScheme", AbilityCardQuery.MainScheme)]
    public void ABareWordNamesTheOneCardAReferenceMeans(string word, AbilityCardQuery reference)
    {
        // "Any card effect that refers to “the villain” only refers to the active villain": the
        // reference is one card, so it lowers to the reference and not to a selection of a kind.
        var program = AbilityLowering.Book(Effect($$$"""{"heal":{"card":"{{{word}}}","amount":1}}"""));

        var heal = Assert.IsType<AbilityEffect.Heal>(Assert.Single(program.On("01091")).Effect);
        Assert.Equal(new AbilityCardSelection.Query(reference), heal.Card);
    }

    [Theory]
    [InlineData("villain")]
    [InlineData("mainScheme")]
    [InlineData("villainInThisGameArea")]
    [InlineData("charactersYouControl")]
    [InlineData("alliesYouControl")]
    [InlineData("identitySpecificInYourHand")]
    [InlineData("otherEnvironments")]
    public void ARetiredQueryNameIsRefused(string name)
    {
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Book(
            Effect($$$"""{"heal":{"card":{"query":"{{{name}}}"},"amount":1}}""")));

        Assert.Contains($"'{name}' is not a card query", failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("villain")]
    [InlineData("mainScheme")]
    public void AKindWordAloneIsNotAReference(string word)
    {
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Book(
            Effect($$$"""{"heal":{"card":"{{{word}}}","amount":1}}""")));

        Assert.Contains("is not a card binding", failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"kind":["hero","alterEgo","ally"],"controller":"you"}""", AbilityCardQuery.CharactersYouControl)]
    [InlineData("""{"kind":"ally","controller":"you"}""", AbilityCardQuery.AlliesYouControl)]
    public void AChosenExhaustCostKeepsTheGroupItsSelectionNames(string select, AbilityCardQuery group)
    {
        var program = AbilityLowering.Book(Effect("""{"draw":{"player":"you","count":1}}""",
            $$$"""{"chooseCard":{"from":{"select":{{{select}}} },"effect":{"exhaust":"chosen"} } }"""));

        var cost = Assert.IsType<AbilityCostEffect.ChooseCards>(Assert.Single(Assert.Single(program.On("01091")).Cost));
        Assert.True(cost.Exhausts);
        Assert.Equal(group, cost.Filter.SelectsAlliesYouControl ? AbilityCardQuery.AlliesYouControl
            : cost.Filter.SelectsCharactersYouControl ? AbilityCardQuery.CharactersYouControl
            : cost.Filter.SelectsUpgradesOnYourHero ? AbilityCardQuery.UpgradesOnYourHero : AbilityCardQuery.Villain);
    }

    [Theory]
    [InlineData("""{"kind":"ally"}""")]
    [InlineData("""{"kind":["hero","alterEgo","ally"]}""")]
    [InlineData("""{"kind":["hero","ally"],"trait":"AVENGER"}""")]
    [InlineData("""{"kind":["hero","ally"]}""")]
    [InlineData("""{"kind":["hero","alterEgo","ally"],"controller":"you","notTrait":"AVENGER"}""")]
    [InlineData("""{"kind":"upgrade","controller":"you"}""")]
    public void AChosenExhaustCostRefusesAnyOtherSelection(string select)
    {
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Book(Effect(
            """{"draw":{"player":"you","count":1} }""", $$$"""{"chooseCard":{"from":{"select":{{{select}}} },"effect":{"exhaust":"chosen"} } }""")));

        Assert.Contains("supported exhaust-cost relation", failure.Message, StringComparison.Ordinal);
    }

    private static AbilityBook Effect(string effect, string? cost = null) => AbilityCatalog.Parse(
        """{"cards":[{"card":"01091","abilities":[{"trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},"""
        + (cost is null ? "" : "\"cost\":" + cost + ",") + "\"effect\":" + effect + "}]}]}");
}

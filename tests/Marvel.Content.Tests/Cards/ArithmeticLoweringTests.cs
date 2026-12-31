using Marvel.Cards.Dsl;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Cards;

/// <summary>What the loader accepts as a product, a minimum and a division.</summary>
public sealed class ArithmeticLoweringTests
{
    [Theory]
    [InlineData("""{"mul":[]}""")]
    [InlineData("""{"mul":[2,3]}""")]
    [InlineData("""{"mul":[2,{"count":{"select":{}}}]}""")]
    [InlineData("""{"mul":[{"count":{"select":{}}},-1,2]}""")]
    [Rule("rr:for-each")]
    public void AProductOfOneReadAmountAndWrittenIntegersLoads(string amount)
    {
        // rr:for-each: "an effect is repeated based on the number of a countable game element".
        Assert.IsType<AbilityNumber.Product>(Lower(amount));
    }

    [Theory]
    [InlineData("""{"mul":[{"count":{"select":{}}},{"count":{"select":{}}}]}""")]
    [InlineData("""{"mul":[2,{"perPlayer":1},{"count":{"select":{}}}]}""")]
    [InlineData("""{"mul":[{"add":[1,1]},{"add":[1,1]}]}""")]
    public void AProductOfTwoAmountsThatAreNotWrittenIntegersIsRefused(string amount)
    {
        // Our choice: "N for each" has one counted amount, so a product of two is no printed form.
        var failure = Assert.Throws<AbilityException>(() => Lower(amount));
        Assert.Contains("at most one operand", failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"min":[]}""", "at least one numeric operand")]
    [InlineData("""{"floorDiv":{"value":3,"divisor":0}}""", "positive integer divisor")]
    [InlineData("""{"floorDiv":{"value":3,"divisor":-2}}""", "positive integer divisor")]
    [InlineData("""{"floorDiv":{"value":3,"divisor":{"count":{"select":{}}}}}""", "expected an integer")]
    [InlineData("""{"floorDiv":{"value":3}}""", "divisor")]
    public void AMinimumOfNothingAndADivisorThatIsNotAWrittenPositiveIntegerAreRefused(string amount, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => Lower(amount));
        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    private static AbilityNumber Lower(string amount)
    {
        const string trigger = """{"event":"WhenActionTriggered","timing":"Action","subject":"this","form":"hero"}""";
        string effect = """{"dealDamage":{"cards":"theVillain","amount":""" + amount + "}}";
        var book = AbilityCatalog.Parse(
            """{"cards":[{"card":"14006","abilities":[{"trigger":""" + trigger + ""","effect":""" + effect + "}]}]}");
        return Assert.IsType<AbilityEffect.Damage>(Assert.Single(AbilityLowering.Book(book).On("14006")).Effect).Amount;
    }
}

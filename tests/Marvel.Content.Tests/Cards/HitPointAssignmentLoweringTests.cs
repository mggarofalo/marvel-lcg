using Marvel.Cards.Dsl;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Cards;

/// <summary>Which amounts <c>setHitPoints</c> loads with.</summary>
public sealed class HitPointAssignmentLoweringTests
{
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("{\"perPlayer\":0}")]
    // A value tokens or modifiers change: the damage on a card, its current maximum.
    [InlineData("{\"measure\":{\"of\": \"you\", \"total\": \"damage\"}}")]
    [InlineData("{\"measure\":{\"of\": \"you\", \"total\": \"health\"}}")]
    [InlineData("{\"measure\":{\"of\": \"you\", \"total\": \"remainingHealth\"}}")]
    // A printed fact that is no characteristic, and a printed characteristic of several cards.
    [InlineData("{\"measure\":{\"of\": \"you\", \"total\": \"cost\"}}")]
    [InlineData("{\"measure\":{\"of\": {\"select\":{\"kind\":\"ally\"}}, \"total\": \"health\", \"printed\": \"true\"}}")]
    [InlineData("{\"measure\":{\"of\": \"you\"}}")]
    [InlineData("{\"measure\":{\"of\": \"exhausted\", \"total\": \"health\", \"printed\": \"true\"}}")]
    // Arithmetic over an admitted amount is still not a value a card prints for a dial.
    [InlineData("{\"add\":[1,{\"measure\":{\"of\": \"you\", \"total\": \"health\", \"printed\": \"true\"}}]}")]
    [InlineData("{\"count\":{\"select\":{\"kind\":\"ally\"}}}")]
    public void AnAmountThatIsNotWrittenOrPrintedOnOneBoundCardDoesNotLoad(string amount)
    {
        var error = Assert.Throws<AbilityException>(() => AbilityLowering.Book(AbilityCatalog.Parse(Row(amount))));
        Assert.Contains("amount", error.Message);
    }

    [Theory]
    [Rule("rr:hit-points")]
    [InlineData("1")]
    [InlineData("{\"perPlayer\":10}")]
    [InlineData("{\"measure\":{\"of\": \"you\", \"total\": \"health\", \"printed\": \"true\"}}")]
    [InlineData("{\"measure\":{\"of\": \"trigger.subject\", \"total\": \"health\", \"printed\": \"true\"}}")]
    public void AWrittenValueOrAPrintedCharacteristicOfOneBoundCardLoads(string amount)
    {
        // rr:hit-points.1: "An identity's printed hit point value". A card sets a dial to a number
        // it writes or to the value a card prints.
        var effect = Assert.Single(AbilityLowering.Book(AbilityCatalog.Parse(Row(amount))).Abilities).Effect;
        Assert.IsType<AbilityEffect.SetHitPoints>(effect);
    }

    private static string Row(string amount) => """
        {"cards":[{"card":"test","abilities":[{
        "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
        "effect":{"setHitPoints":{"card":"you","amount":AMOUNT}}}]}]}
        """.Replace("AMOUNT", amount, StringComparison.Ordinal);
}

using Marvel.Cards.Dsl;
using Xunit;

namespace Marvel.Content.Tests.Cards;

// notSame.copy "revealed" reads what its own ability revealed, so the engine
// admits it only in an effect that reveals a card.
public sealed class RevealMemoryLoweringTests
{

    [Fact]
    public void AnEffectThatRevealsMayReadItsReveals()
    {
        var book = AbilityLowering.Book(AbilityCatalog.Parse(Card(
            Choose("reveal"))));
        Assert.NotNull(book);
    }

    [Fact]
    public void AnEffectThatRevealsNothingIsRejected()
    {
        var error = Assert.Throws<AbilityException>(() => AbilityLowering.Book(AbilityCatalog.Parse(Card(
            Choose("discard")))));
        Assert.Contains("revealed requires an effect that reveals a card", error.Message);
    }

    [Fact]
    public void APlayConditionIsRejected()
    {
        var error = Assert.Throws<AbilityException>(() => AbilityLowering.Book(AbilityCatalog.Parse(Card(
            Choose("reveal"),
            ",\"when\":{\"exists\":\"revealed\"}"))));
        Assert.Contains("at 'when': revealed is read only by an effect", error.Message);
    }

    private static string Choose(string instruction) =>
        """{"search":{"in":"encounterDeck","for":{"kind":"obligation","notSame":{"copy":"revealed"}},"then":{"INSTRUCTION":"chosen"}}}"""
            .Replace("INSTRUCTION", instruction, StringComparison.Ordinal);

    private static string Card(string effect, string extra = "") =>
        "{\"cards\":[{\"card\":\"test\",\"abilities\":[{"
        + "\"trigger\":{\"event\":\"WhenCardRevealed\",\"timing\":\"WhenRevealed\",\"subject\":\"this\"},"
        + "\"effect\":" + effect + extra + "}]}]}";
}

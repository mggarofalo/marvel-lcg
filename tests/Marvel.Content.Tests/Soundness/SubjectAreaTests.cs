using Marvel.Cards.Dsl;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>An effect that acts only on cards in play is refused, when the book loads, a card written to be outside play.</summary>
/// <remarks>
/// rr:in-play-and-out-of-play.4: "Card abilities only interact with, and can only target, cards
/// that are in play (unless the ability text specifically refers to an out-of-play area)."
/// </remarks>
public sealed class SubjectAreaTests
{
    private const string Discarded = "{\"select\":{\"in\":\"yourDiscardPile\"}}";

    private const string HandAlly = "{\"select\":{\"in\":\"yourHand\",\"kind\":\"ally\"}}";

    [Theory]
    [Rule("rr:in-play-and-out-of-play.4")]
    [InlineData("{\"exhaust\":" + Discarded + "}")]
    [InlineData("{\"ready\":{\"select\":{\"in\":\"encounterDiscardPile\"}}}")]
    [InlineData("{\"dealDamage\":{\"cards\":" + HandAlly + ",\"amount\":1}}")]
    [InlineData("{\"placeCounters\":{\"card\":" + Discarded + ",\"counter\":\"soundness\",\"count\":1}}")]
    [InlineData("{\"moveCard\":{\"card\":\"this\",\"to\":{\"attachedTo\":" + Discarded + "}}}")]
    // The answer of a choice among cards outside play is outside play.
    [InlineData("{\"chooseCard\":{\"from\":" + Discarded + ",\"effect\":{\"exhaust\":\"chosen\"}}}")]
    [InlineData("{\"chooseCard\":{\"from\":" + HandAlly + ",\"effect\":{\"seq\":[{\"draw\":{\"player\":\"you\",\"count\":1}},{\"heal\":{\"card\":\"chosen\",\"amount\":1}}]}}}")]
    // rr:search: the card a search finds is in the searched area.
    [InlineData("{\"search\":{\"in\":\"yourDeck\",\"for\":{\"kind\":\"ally\"},\"then\":{\"exhaust\":\"chosen\"}}}")]
    public void ACardWrittenToBeOutsidePlayIsRefused(string effect)
    {
        var error = Assert.Throws<AbilityException>(() => SoundnessBook.Program(effect));

        Assert.Contains("rr:in-play-and-out-of-play.4", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [Rule("rr:in-play-and-out-of-play.4")]
    // "unless the ability text specifically refers to an out-of-play area": these do.
    [InlineData("{\"moveCard\":{\"cards\":" + Discarded + ",\"to\":\"yourHand\"}}")]
    [InlineData("{\"chooseCard\":{\"from\":" + Discarded + ",\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"yourHand\"}}}}")]
    // rr:play-put-into-play: once put into play the chosen card is in play.
    [InlineData("{\"chooseCard\":{\"from\":" + HandAlly + ",\"effect\":{\"seq\":[{\"putIntoPlay\":{\"card\":\"chosen\",\"where\":\"yourPlayArea\"}},{\"exhaust\":\"chosen\"}]}}}")]
    [InlineData("{\"search\":{\"in\":\"yourDeck\",\"for\":{\"kind\":\"ally\"},\"then\":{\"seq\":[{\"putIntoPlay\":{\"card\":\"chosen\",\"where\":\"yourPlayArea\"}},{\"exhaust\":\"chosen\"}]}}}")]
    public void AnEffectThatRefersToAnAreaOutsidePlayLoads(string effect) =>
        Assert.NotNull(SoundnessBook.Program(effect));

    [Theory]
    [Rule("rr:in-play-and-out-of-play.4")]
    [InlineData("exhaust(trigger.target)")]
    [InlineData("ready(trigger.target)")]
    [InlineData("placeCounters(trigger.target)")]
    [InlineData("giveStatus(trigger.target)")]
    public void AnEffectThatActsOnlyInPlayPassesByATargetDefeatedBeforeItsWindowOpened(string effect)
    {
        // Black Cat defends the villain's attack and is defeated by it. A forced response to the
        // attack's end still names her as its target, and she lies in the discard pile.
        var program = SoundnessWindowGrammar.Effects().Single(written => written.Program.Name
            == "ForcedResponse@WhenAttackEnds/villainAttackDefended/identity:" + effect);

        Assert.All(SoundnessWindowProbe.Run(program), cell =>
        {
            Assert.Equal(SoundnessOutcome.Ran, cell.Outcome);
            Assert.Empty(cell.Failures);
        });
    }
}

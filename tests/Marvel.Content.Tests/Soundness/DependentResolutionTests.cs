using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Whether text after "then" is admitted, by how completely the text before it resolves.</summary>
/// <remarks>
/// rr:then: "the text preceding the word "then" must be fully true or resolved before the
/// remainder of the effect described after the word "then" can be resolved." Each program runs
/// on the scenes of <see cref="SoundnessScenes"/>.
/// </remarks>
public sealed class DependentResolutionTests
{
    private const string Mark = "{\"placeCounters\":{\"card\":\"you\",\"counter\":\"soundness\",\"count\":1}}";
    private const string DamageVillain = "{\"dealDamage\":{\"cards\":\"theVillain\",\"amount\":1}}";
    private const string DiscardThis = "{\"discard\":\"this\"}";
    private const string ChooseDiscardedAlly = "{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourDiscardPile\",\"kind\":\"ally\"}},"
        + "\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"removedFromGame\"}}}}";

    private static IReadOnlyList<SoundnessCell> Run(string name, string effect) =>
        SoundnessProbe.Run(new SoundnessProgram(name, effect, Depth: 2));

    private static string Then(string first, string second) => "{\"then\":{\"effect\":" + first + ",\"then\":" + second + "}}";

    // ruling:e4fb5b0b155bb23f tells dealing damage from taking it, so damage dealt to a character
    // that can be dealt it is resolved in full.
    [Fact]
    [Rule("rr:then.1")]
    public void TextAfterThenIsAdmittedAfterDamageThatCanBeDealt()
    {
        var cells = Run("then(dealDamage(villain);placeCounters(you))", Then(DamageVillain, Mark));

        Assert.All(cells, cell => Assert.Equal(SoundnessOutcome.Ran, cell.Outcome));
        Assert.All(cells, cell => Assert.Empty(cell.Failures));
    }

    // Damage a card says is taken resolves in full where all of it can be taken, and no scene
    // gives the identity a tough status card, so the text after "then" is admitted on each; and
    // as an option beside placing threat it is sound on each.
    [Theory]
    [Rule("rr:then.1")]
    [InlineData("then(takeDamage(you);placeCounters(you))",
        "{\"then\":{\"effect\":{\"takeDamage\":{\"cards\":\"you\",\"amount\":1}},\"then\":" + Mark + "}}")]
    [InlineData("choose(takeDamage(you),placeThreat(mainScheme))",
        "{\"choose\":{\"options\":[{\"takeDamage\":{\"cards\":\"you\",\"amount\":1}},{\"placeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}}]}}")]
    public void DamageThatCanBeTakenResolvesInFull(string name, string effect)
    {
        var cells = Run(name, effect);

        Assert.All(cells, cell => Assert.Equal(SoundnessOutcome.Ran, cell.Outcome));
        Assert.All(cells, cell => Assert.Empty(cell.Failures));
    }

    // Shuffling a deck has no measure of how completely it resolved, so the engine raises
    // before it offers rather than guess.
    [Fact]
    [Rule("rr:then.2")]
    public void TextAfterThenIsRefusedBeforeTheOfferWhereNoRuleMeasuresItsPredecessor()
    {
        var cells = Run("then(shuffle(yourDeck);placeCounters(you))", Then("{\"shuffle\":\"yourDeck\"}", Mark));

        Assert.All(cells, cell => Assert.Equal(SoundnessOutcome.RaisedBeforeOffer, cell.Outcome));
    }

    // The dependent pair is the first step, so the board it is asked about is the board its
    // predecessor resolves on; the later choice then reads the discard pile as the pair leaves it.
    [Fact]
    [Rule("rr:then.1")]
    public void ALaterStepReadsTheBoardADependentPairLeaves()
    {
        var cell = Run("seq(then(dealDamage(villain);discard(this));chooseCard({yourDiscardPile:ally},moveCard(removed)))",
            "{\"seq\":[" + Then(DamageVillain, DiscardThis) + "," + ChooseDiscardedAlly + "]}").Single(cell => cell.Scene == "dealt");

        Assert.Equal(SoundnessOutcome.Ran, cell.Outcome);
        Assert.Empty(cell.Failures);
    }
}

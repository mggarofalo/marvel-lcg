using Marvel.Cards.Run;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>The areas an effect declares include those the rules move as its consequence.</summary>
/// <remarks>
/// Each program runs on a canonical soundness scene as Black Cat's Action. The harness's
/// <c>areas</c> property checks the declaration against what the engine then changed; these
/// tests pin the rule behind each consequence and the board on which it does not apply.
/// </remarks>
public sealed class AreaDeclarationTests
{
    [Fact]
    [Rule("rr:hit-points.3")]
    public void DamageThatDefeatsAnAllyDeclaresTheAreaItLeaves()
    {
        // "An ally or minion with zero or fewer remaining hit points is defeated and placed
        // in the appropriate discard pile." Black Cat has 1 damage in worn and 2 hit points.
        Assert.Contains(DeckType.AlliesArea, Declared("worn", "{\"dealDamage\":{\"cards\":\"this\",\"amount\":1}}"));
        Assert.DoesNotContain(DeckType.AlliesArea, Declared("dealt", "{\"dealDamage\":{\"cards\":\"this\",\"amount\":1}}"));
    }

    [Fact]
    [Rule("rr:player-deck.1")]
    public void ADrawThatEmptiesTheDeckDeclaresItsReset()
    {
        // "If a player deck empties, the player shuffles their discard pile to make a new
        // deck. That player immediately deals themself one facedown encounter card." spent
        // leaves one card in the deck; dealt leaves the rest of the deck after the deal.
        const string draw = "{\"draw\":{\"player\":\"you\",\"count\":1}}";
        var spent = Declared("spent", draw);
        Assert.Contains(DeckType.DiscardPile, spent);
        Assert.Contains(DeckType.DealtEncounterCardsDeck, spent);
        Assert.DoesNotContain(DeckType.DiscardPile, Declared("dealt", draw));
    }

    [Fact]
    [Rule("rr:reveal")]
    public void AnEncounterRevealDeclaresWhereTheRevealedCardEntersPlay()
    {
        // A revealed side scheme, minion, environment or obligation enters play by its
        // type, and its When Revealed abilities resolve; the card stays hidden until taken.
        var declared = Declared("dealt", "{\"reveal\":{\"topOf\":\"encounterDeck\"}}");
        Assert.Contains(DeckType.SideSchemesArea, declared);
        Assert.Contains(DeckType.EngagedEnemiesArea, declared);
    }

    [Fact]
    [Rule("rr:leaves-play.1")]
    public void ACardAttachedInPlayCanStillBeMovedOutOfPlay()
    {
        // Attaching keeps the card in play, so it is not "a new copy" and a later step
        // still moves it.
        var declared = Declared("dealt", "{\"seq\":[{\"moveCard\":{\"card\":\"this\",\"to\":{\"attachedTo\":\"you\"}}},"
            + "{\"moveCard\":{\"card\":\"this\",\"to\":\"removedFromGame\"}}]}");
        Assert.Contains(DeckType.RemovedArea, declared);
    }

    [Theory]
    [InlineData("{\"discardHandOfKind\":\"event\"}", DeckType.HandsArea, DeckType.DiscardPile)]
    [InlineData("{\"discardHandWithResource\":\"Y\"}", DeckType.HandsArea, DeckType.DiscardPile)]
    [InlineData("{\"chooseDiscardToShuffle\":{\"max\":3}}", DeckType.DiscardPile, DeckType.PlayerDeck)]
    [InlineData("{\"chooseTopForHand\":{\"count\":3}}", DeckType.PlayerDeck, DeckType.DiscardPile)]
    [InlineData("{\"payOrEffect\":{\"resources\":\"R\",\"otherwise\":{\"moveCard\":{\"cards\":\"this\","
        + "\"to\":\"encounterDeck\",\"position\":\"shuffled\"}}}}", DeckType.AlliesArea, DeckType.EncounterDeck)]
    public void AnEffectThatMovesCardsDeclaresWhereFromAndWhereTo(string effect, DeckType from, DeckType to)
    {
        var declared = Declared("dealt", effect);
        Assert.Contains(from, declared);
        Assert.Contains(to, declared);
    }

    private static IReadOnlySet<DeckType> Declared(string scene, string effect)
    {
        var program = SoundnessBook.Program(effect);
        var runner = new AbilityRunner(program);
        var failures = new List<SoundnessFailure>();
        var declared = SoundnessAreaDeclaration.Declared(SoundnessScenes.Deal(scene, runner), program, runner,
            program.On(SoundnessBook.Mover)[0].Effect, failures);
        Assert.Empty(failures);
        return Assert.IsAssignableFrom<IReadOnlySet<DeckType>>(declared);
    }
}

using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Content.Tests.Soundness;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary><c>select</c> with <c>in</c>: cards outside play, a hidden area's read only by the action that takes them.</summary>
public sealed class OutOfPlaySelectorTests
{
    [Theory]
    [InlineData("{\"exhaust\":{\"select\":{\"in\":\"encounterDeck\"}}}", "select/in")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":[\"yourHand\",\"yourDeck\"]}},\"effect\":{\"exhaust\":\"chosen\"}}}", "select/in")]
    [InlineData("{\"discard\":{\"select\":{\"in\":\"yourDiscardPile\"}}}", "discard/select")]
    [InlineData("{\"moveCard\":{\"cards\":{\"select\":{\"in\":\"yourHand\",\"controller\":\"you\"}},\"to\":\"removedFromGame\"}}", "select/controller")]
    [InlineData("{\"moveCard\":{\"cards\":{\"select\":{\"in\":\"encounterDeck\",\"kind\":\"minion\",\"engagedWith\":\"you\"}},\"to\":\"removedFromGame\"}}", "select/engagedWith")]
    [InlineData("{\"moveCard\":{\"cards\":{\"select\":{\"in\":\"yourDeck\",\"kind\":\"hero\"}},\"to\":\"removedFromGame\"}}", "select/kind")]
    [InlineData("{\"moveCard\":{\"cards\":{\"select\":{\"in\":[\"yourDeck\",\"yourDeck\"]}},\"to\":\"removedFromGame\"}}", "select/in")]
    [InlineData("{\"moveCard\":{\"cards\":{\"select\":{\"in\":\"yourPlayArea\"}},\"to\":\"removedFromGame\"}}", "select/in")]
    [InlineData("{\"moveCard\":{\"cards\":{\"select\":{\"in\":[]}},\"to\":\"removedFromGame\"}}", "select/in")]
    [InlineData("{\"moveCard\":{\"card\":{\"select\":{\"in\":\"yourDeck\",\"kind\":\"ally\"}},\"to\":\"yourHand\"}}", "card/select")]
    [InlineData("{\"reveal\":{\"select\":{\"in\":\"encounterDeck\",\"kind\":\"minion\"}}}", "reveal/select")]
    [InlineData("{\"reveal\":{\"select\":{\"in\":\"yourDiscardPile\"}}}", "reveal/select")]
    [InlineData("{\"moveCard\":{\"cards\":{\"select\":{\"in\":\"encounterDiscardPile\"}},\"to\":\"yourHand\"}}", "moveCard/to")]
    [InlineData("{\"moveCard\":{\"cards\":{\"select\":{\"in\":\"yourHand\"}},\"to\":\"ownerHand\"}}", "moveCard/to")]
    [InlineData("{\"moveCard\":{\"cards\":{\"select\":{\"in\":\"yourDiscardPile\"}},\"to\":\"ownerDiscardPile\"}}", "moveCard/to")]
    [InlineData("{\"moveCard\":{\"cards\":{\"select\":{\"in\":\"yourDeck\"}},\"to\":\"yourDeck\",\"position\":\"top\"}}", "moveCard/to")]
    public void ASelectionOutsidePlayLoadsOnlyWhereItsAreasAndItsActionAllow(string effect, string path)
    {
        var failure = Assert.Throws<AbilityException>(() => SoundnessBook.Program(effect));

        Assert.Contains(path, failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{\"moveCard\":{\"cards\":{\"select\":{\"in\":[\"yourDeck\",\"yourDiscardPile\"],\"kind\":\"upgrade\"}},\"to\":\"yourHand\"}}")]
    [InlineData("{\"moveCard\":{\"cards\":{\"select\":{\"in\":\"yourDeck\"}},\"to\":\"yourDeck\",\"position\":\"bottom\"}}")]
    [InlineData("{\"moveCard\":{\"card\":{\"select\":{\"in\":\"yourDiscardPile\",\"owner\":\"you\"}},\"to\":\"yourHand\"}}")]
    [InlineData("{\"reveal\":{\"select\":{\"in\":[\"encounterDiscardPile\",\"scenarioSetAside\"],\"title\":\"Rhino\"}}}")]
    public void ASelectionOutsidePlayLoadsInATake(string effect) => Assert.NotNull(SoundnessBook.Program(effect));

    [Rule("rr:in-play-and-out-of-play.4")]
    [Fact]
    public void NoCheckReadsASelectionInAHiddenArea()
    {
        // rr:in-play-and-out-of-play.4: an ability reaches a card out of play only where it
        // "specifically refers to an out-of-play area"; the take that refers to a deck reads it.
        var (world, source) = Board("dealt");
        var selection = new AbilityCardSelection.Filtered(new AbilityCardFilter([]) { Areas = [AbilitySearchArea.YourDeck] });

        Assert.Throws<InvalidOperationException>(() => new AbilitySelectorEvaluation(Context(world, source)).Every(selection));
    }

    [Rule("rr:discard-pile.2")]
    [Rule("rr:search")]
    [Rule("rr:search.2")]
    [Fact]
    public void AnOpenPileIsReadAsItIsAndADeckOnlyByHowManyCardsItHolds()
    {
        // rr:discard-pile.2: "Each discard pile is open information". rr:search: a player looks
        // through a deck only when searching it, and rr:search.2: "Cards being searched are not
        // considered to leave the searched area."
        var (world, source) = Board("spent");
        var deck = world.Seats[0].Deck.Cards.ToList();
        var pile = world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0).Cards.ToList();
        var upgrades = new AbilityCardFilter([CardKind.Upgrade]) { Areas = [AbilitySearchArea.YourDeck, AbilitySearchArea.YourDiscardPile] };
        var open = new AbilityCardFilter([CardKind.Upgrade]) { Areas = [AbilitySearchArea.YourDiscardPile] };
        var matching = pile.Where(card => EffectiveCards.Kind(card, world.Facts) == CardKind.Upgrade).ToList();
        Assert.True(matching.Count > 1, "the spent deal discards more than one upgrade");

        Assert.Equal(deck.Count + matching.Count, AbilityCardFilterAreas.MayTake(upgrades, Context(world, source), each: true));
        Assert.Equal(matching.Count, AbilityCardFilterAreas.MayTake(open, Context(world, source), each: true));
        var searched = AbilityCardFilterAreas.Searched(upgrades, Context(world, source));
        Assert.Equal([.. deck.Where(card => EffectiveCards.Kind(card, world.Facts) == CardKind.Upgrade), .. matching], searched.Value);
        Assert.Equal([InformationKind.Search], searched.Information);
        Assert.Empty(AbilityCardFilterAreas.Searched(open, Context(world, source)).Information);
        Assert.Equal(deck, world.Seats[0].Deck.Cards);
    }

    [Rule("rr:search.1")]
    [Fact]
    public void ATakeOfOneCardRaisesBeforeTheOfferWhenSeveralOpenCardsMatch()
    {
        // rr:search.1: "If a player finds multiple cards that satisfy the criteria of a search,
        // the player chooses among those options." Asking during a take is not implemented.
        var (world, source) = Board("spent");
        var upgrades = new AbilityCardFilter([CardKind.Upgrade]) { Areas = [AbilitySearchArea.YourDiscardPile] };

        Assert.Throws<RulesNotImplementedException>(() => AbilityCardFilterAreas.MayTake(upgrades, Context(world, source), each: false));
    }

    [Rule("rr:player-deck.1")]
    [Fact]
    public void ATakeThatEmptiesYourDeckRebuildsItFromYourDiscardPile()
    {
        // rr:player-deck.1: "If a player deck empties, the player shuffles their discard pile to
        // make a new deck."
        var scene = Run("spent", "{\"moveCard\":{\"cards\":{\"select\":{\"in\":\"yourDeck\"}},\"to\":\"removedFromGame\"}}");

        Assert.NotEmpty(scene.World.Seats[0].Deck.Cards);
        Assert.Single(Removed("spent", scene));
    }

    [Rule("rr:encounter-deck.1")]
    [Fact]
    public void ATakeThatEmptiesTheEncounterDeckRebuildsItFromItsDiscardPile()
    {
        // rr:encounter-deck.1: "If the encounter deck is empty, the encounter discard pile is
        // immediately shuffled to create a new encounter deck."
        var scene = Run("spent", "{\"moveCard\":{\"cards\":{\"select\":{\"in\":\"encounterDeck\"}},\"to\":\"removedFromGame\"}}");

        Assert.NotEmpty(scene.World.AreaOf(DeckType.EncounterDeck).Cards);
        Assert.Empty(scene.World.AreaOf(DeckType.EncounterDiscardPile).Cards);
    }

    [Fact]
    public void ATakeMovesEveryMatchingCardInTheOrderTheAreasAreNamed()
    {
        var before = SoundnessScenes.Deal("spent", new AbilityRunner(SoundnessBook.Program("{\"draw\":{\"player\":\"you\",\"count\":1}}")));
        var expected = before.World.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0).Cards
            .Where(card => EffectiveCards.Kind(card, before.World.Facts) == CardKind.Upgrade).Select(card => card.ObjectId).ToList();

        var scene = Run("spent", "{\"moveCard\":{\"cards\":{\"select\":{\"in\":\"yourDiscardPile\",\"kind\":\"upgrade\"}},\"to\":\"removedFromGame\"}}");

        Assert.Equal(expected, Removed("spent", scene));
    }

    [Fact]
    public void ADescriptionNamesTheAreas()
    {
        var upgrades = new AbilityCardFilter([CardKind.Upgrade]) { Areas = [AbilitySearchArea.YourDeck, AbilitySearchArea.YourDiscardPile] };
        var encounter = new AbilityCardFilter([]) { Areas = [AbilitySearchArea.EncounterDiscardPile], Trait = "TEMPORAL" };

        Assert.Equal("an upgrade in your deck or your discard pile", AbilityCardFilterPhrases.Candidate(upgrades));
        Assert.Equal("all upgrades in your deck or your discard pile", AbilityCardFilterPhrases.Every(upgrades));
        Assert.Equal("all TEMPORAL cards in the encounter discard pile", AbilityCardFilterPhrases.Every(encounter));
    }

    [Fact]
    public void AFilterOnYourOwnAreasDependsOnWhoResolves()
    {
        Assert.True(new AbilityCardFilter([]) { Areas = [AbilitySearchArea.YourHand] }.ReadsResolver);
        Assert.False(new AbilityCardFilter([]) { Areas = [AbilitySearchArea.EncounterDiscardPile] }.ReadsResolver);
        Assert.True(new AbilityCardFilter([]) { Areas = [AbilitySearchArea.EncounterDeck] }.ReadsHiddenArea);
        Assert.False(new AbilityCardFilter([]) { Areas = [AbilitySearchArea.YourDiscardPile, AbilitySearchArea.YourHand] }.ReadsHiddenArea);
    }

    private static (World World, Card Source) Board(string scene)
    {
        var dealt = SoundnessScenes.Deal(scene, new AbilityRunner(SoundnessBook.Program("{\"draw\":{\"player\":\"you\",\"count\":1}}")));
        return (dealt.World, dealt.Find(new SceneCard(SoundnessBook.Mover)));
    }

    // The cards the resolution removed from the game: the removed area less what the deal put there.
    private static List<int> Removed(string name, CanonicalCoreScene scene)
    {
        var dealt = Board(name).World.AreaOf(DeckType.RemovedArea).Cards.Select(card => card.ObjectId).ToHashSet();
        return [.. scene.World.AreaOf(DeckType.RemovedArea).Cards.Select(card => card.ObjectId).Where(id => !dealt.Contains(id))];
    }

    private static AbilityQueryContext Context(World world, Card source) =>
        new(world, source, new Occurrence(1, []), 0, source.Incarnation, null, null, null, []);

    // Deals the scene with the effect as the mover's Action and resolves it, answering every prompt by one seeded policy.
    private static CanonicalCoreScene Run(string name, string effect)
    {
        var runner = new AbilityRunner(SoundnessBook.Program(effect));
        var scene = SoundnessScenes.Deal(name, runner);
        var mover = scene.Find(new SceneCard(SoundnessBook.Mover));
        var offer = Assert.Single(runner.Actions(scene.World, 0), item => item.Card == mover.ObjectId);
        runner.ExecuteAction(scene.World, new PlayerAction(offer, [], []));
        var policy = new ActingPolicy(984, declineOneIn: int.MaxValue);
        for (int answered = 0; answered < 32; answered++)
        {
            if (Sequence.Work(scene.World, scene.World.Facts, runner, []) is not { } asked) return scene;
            Sequence.Answer(scene.World, scene.World.Facts, runner, asked, policy.Answer(asked), []);
        }
        throw new InvalidOperationException("still asking");
    }
}

using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Content.Tests.Soundness;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary><c>select</c> with <c>in</c> over open areas: a choice of target, read wherever a card selector is.</summary>
public sealed class OpenAreaChoiceTests
{
    private const string ChooseDiscardedUpgrade =
        "{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourDiscardPile\",\"kind\":\"upgrade\"}},"
        + "\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"removedFromGame\"}}}}";

    [Rule("rr:search")]
    [Theory]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourDeck\"}},\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"yourHand\"}}}}")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":[\"yourDiscardPile\",\"yourDeck\"],\"kind\":\"ally\"}},\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"yourHand\"}}}}")]
    [InlineData("{\"chooseCard\":{\"from\":{\"maxBy\":{\"of\":{\"select\":{\"in\":\"encounterDeck\"}},\"by\":\"cost\"}},\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"removedFromGame\"}}}}")]
    [InlineData("{\"putIntoPlay\":{\"card\":{\"select\":{\"in\":\"encounterDeck\",\"kind\":\"minion\"}},\"where\":\"printedDestination\"}}")]
    [InlineData("{\"attachCards\":{\"cards\":{\"select\":{\"in\":[\"encounterDeck\",\"encounterDiscardPile\"],\"kind\":\"attachment\"}},\"host\":\"this\"}}")]
    [InlineData("{\"if\":{\"test\":{\"exists\":{\"select\":{\"in\":\"encounterDeck\",\"kind\":\"minion\"}}},\"then\":{\"draw\":{\"player\":\"you\",\"count\":1}}}}")]
    [InlineData("{\"heal\":{\"card\":\"you\",\"amount\":{\"count\":{\"select\":{\"in\":\"yourDeck\"}}}}}")]
    [InlineData("{\"exhaust\":{\"select\":{\"in\":\"yourDeck\"}}}")]
    public void AHiddenAreaIsRefusedWhereverNoActionTakesItsCards(string effect)
    {
        // rr:search: a player looks through a deck only when an ability has them search it.
        var failure = Assert.Throws<AbilityException>(() => SoundnessBook.Program(effect));

        Assert.Contains("select/in", failure.Message, StringComparison.Ordinal);
        Assert.Contains("a deck is hidden", failure.Message, StringComparison.Ordinal);
    }

    [Rule("rr:discard-pile.2")]
    [Theory]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourDiscardPile\",\"title\":\"Bamf!\"}},\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"yourHand\"}}}}")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourHand\",\"kind\":\"ally\"}},\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"removedFromGame\"}}}}")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":[\"encounterDiscardPile\",\"scenarioSetAside\"]}},\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"removedFromGame\"}}}}")]
    [InlineData("{\"putIntoPlay\":{\"card\":{\"select\":{\"in\":\"scenarioSetAside\",\"title\":\"Rhino\"}},\"where\":\"printedDestination\"}}")]
    [InlineData("{\"attachCards\":{\"cards\":{\"last\":{\"select\":{\"in\":\"encounterDiscardPile\",\"kind\":\"attachment\"}}},\"host\":\"this\"}}")]
    [InlineData("{\"if\":{\"test\":{\"exists\":{\"select\":{\"in\":\"yourDiscardPile\",\"trait\":\"SPELL\"}}},\"then\":{\"draw\":{\"player\":\"you\",\"count\":1}}}}")]
    public void AnOpenAreaLoadsWhereverACardSelectorDoes(string effect) => Assert.NotNull(SoundnessBook.Program(effect));

    [Rule("rr:discard-pile.2")]
    [Fact]
    public void AnOpenAreaIsReadAsItIsAndAHiddenOneNotAtAll()
    {
        // rr:discard-pile.2: "Each discard pile is open information, and may be looked at by any
        // player at any time."
        var (world, source) = Board("spent");
        var pile = world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0).Cards;
        var upgrades = pile.Where(card => EffectiveCards.Kind(card, world.Facts) == CardKind.Upgrade).ToList();
        Assert.True(upgrades.Count > 1, "the spent deal discards more than one upgrade");
        var open = new AbilityCardSelection.Filtered(new AbilityCardFilter([CardKind.Upgrade]) { Areas = [AbilitySearchArea.YourDiscardPile] });
        var hidden = new AbilityCardSelection.Filtered(
            new AbilityCardFilter([CardKind.Upgrade]) { Areas = [AbilitySearchArea.YourDiscardPile, AbilitySearchArea.YourDeck] });

        Assert.Equal(upgrades, new AbilitySelectorEvaluation(Context(world, source)).Every(open));
        Assert.Throws<InvalidOperationException>(() => new AbilitySelectorEvaluation(Context(world, source)).Every(hidden));
        Assert.Throws<InvalidOperationException>(() => new AbilitySelectorEvaluation(Context(world, source)).Find(hidden));
        Assert.Throws<InvalidOperationException>(() => AbilityCardFilterAreas.Open(hidden.Filter, Context(world, source)));
    }

    [Rule("rr:choose-game-element.1")]
    [Fact]
    public void AChoiceAmongSeveralCardsOfAnOpenAreaAsksThePlayerAndTakesTheAnswer()
    {
        // rr:choose-game-element.1: "The player resolving the ability that uses the word “choose”
        // is the player who makes the choice specified by the card."
        var runner = new AbilityRunner(SoundnessBook.Program(ChooseDiscardedUpgrade));
        var scene = SoundnessScenes.Deal("spent", runner);
        var world = scene.World;
        var upgrades = world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0).Cards
            .Where(card => EffectiveCards.Kind(card, world.Facts) == CardKind.Upgrade).Select(card => card.ObjectId).ToList();
        var removedBefore = world.AreaOf(DeckType.RemovedArea).Cards.Select(card => card.ObjectId).ToHashSet();
        var mover = scene.Find(new SceneCard(SoundnessBook.Mover));
        var offer = Assert.Single(runner.Actions(world, 0), item => item.Card == mover.ObjectId);

        runner.ExecuteAction(world, new PlayerAction(offer, [], []));
        var asked = Sequence.Work(world, world.Facts, runner, []);

        Assert.NotNull(asked);
        Assert.Equal(0, asked.Player);
        Assert.Equal(upgrades.Order(), Candidates(asked).Order());
        int answer = upgrades[^1];
        Sequence.Answer(world, world.Facts, runner, asked, Take(asked, answer), []);
        Assert.Null(Sequence.Work(world, world.Facts, runner, []));
        Assert.Equal([answer], world.AreaOf(DeckType.RemovedArea).Cards.Select(card => card.ObjectId).Where(id => !removedBefore.Contains(id)));
    }

    [Rule("rr:choose-game-element.2")]
    [Fact]
    public void AChoiceWithNoCardInItsOpenAreaCannotBeInitiated()
    {
        // rr:choose-game-element.2: "If a player card ability requires the choosing of one or more
        // targets, and there are no valid targets for any part of the ability, the ability cannot
        // be initiated."
        var runner = new AbilityRunner(SoundnessBook.Program(ChooseDiscardedUpgrade));
        var scene = SoundnessScenes.Deal("dealt", runner);
        Assert.Empty(scene.World.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0).Cards);

        Assert.DoesNotContain(runner.Actions(scene.World, 0), item => item.Card == scene.Find(new SceneCard(SoundnessBook.Mover)).ObjectId);
    }

    [Rule("rr:choose-game-element.1")]
    [Fact]
    public void AnEffectThatNamesOneCardRaisesWhenSeveralMatchAndFindsNothingWhenNoneDoes()
    {
        // rr:choose-game-element.1 gives the player the choice among several; only chooseCard asks.
        var (world, source) = Board("spent");
        var several = new AbilityCardSelection.Filtered(new AbilityCardFilter([CardKind.Upgrade]) { Areas = [AbilitySearchArea.YourDiscardPile] });
        var none = new AbilityCardSelection.Filtered(new AbilityCardFilter([]) { Areas = [AbilitySearchArea.YourDiscardPile], Title = "Nobody" });
        var pile = world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0).Cards;
        var titled = pile.GroupBy(card => world.Facts.Title(card.FaceId), StringComparer.Ordinal).First(group => group.Count() == 1).Single();
        var one = new AbilityCardSelection.Filtered(
            new AbilityCardFilter([]) { Areas = [AbilitySearchArea.YourDiscardPile], Title = world.Facts.Title(titled.FaceId) });

        Assert.Throws<RulesNotImplementedException>(() => new AbilitySelectorEvaluation(Context(world, source)).Find(several));
        Assert.Null(new AbilitySelectorEvaluation(Context(world, source)).Find(none));
        Assert.Same(titled, new AbilitySelectorEvaluation(Context(world, source)).Find(one));
    }

    [Fact]
    public void AnOpenSelectionReadsItsAreasAndFollowsNoMembershipInPlay()
    {
        var open = new AbilityCardFilter([]) { Areas = [AbilitySearchArea.YourDiscardPile, AbilitySearchArea.ScenarioSetAside], Trait = "TECH" };
        var hidden = new AbilityCardFilter([]) { Areas = [AbilitySearchArea.YourDeck] };

        Assert.Equal(new HashSet<DeckType> { DeckType.DiscardPile, DeckType.AsideDeck },
            AbilitySelectionAreaReads.For(new AbilityCardSelection.Filtered(open)));
        Assert.Empty(AbilitySelectionAreaReads.For(new AbilityCardSelection.Filtered(hidden)));
        Assert.Empty(AbilitySelectionAreaReads.For(new AbilityCardSelection.Filtered(new AbilityCardFilter([]) { Trait = "TECH" })));
        // A card outside play is no villain stage, and gains no trait or controller while an ability resolves.
        Assert.False(AbilityCardFilterChanges.MembershipCanChange(open));
        Assert.False(AbilityCardFilterChanges.MaySelectVillain(open));
        Assert.True(AbilityCardFilterChanges.MembershipCanChange(new AbilityCardFilter([]) { Trait = "TECH" }));
        Assert.True(AbilityCardFilterChanges.MaySelectVillain(new AbilityCardFilter([])));
    }

    [Fact]
    public void AStepThatMovesACardOutOfAnOpenAreaLeavesItOutOfALaterChoiceThere()
    {
        // The first choice removes one upgrade; the second, over the same pile, is asked among the rest.
        string twice = "{\"seq\":[" + ChooseDiscardedUpgrade + "," + ChooseDiscardedUpgrade + "]}";
        var runner = new AbilityRunner(SoundnessBook.Program(twice));
        var scene = SoundnessScenes.Deal("spent", runner);
        var world = scene.World;
        var upgrades = world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0).Cards
            .Where(card => EffectiveCards.Kind(card, world.Facts) == CardKind.Upgrade).Select(card => card.ObjectId).ToList();
        var mover = scene.Find(new SceneCard(SoundnessBook.Mover));
        var offer = Assert.Single(runner.Actions(world, 0), item => item.Card == mover.ObjectId);

        runner.ExecuteAction(world, new PlayerAction(offer, [], []));
        var first = Sequence.Work(world, world.Facts, runner, [])!;
        Sequence.Answer(world, world.Facts, runner, first, Take(first, upgrades[0]), []);
        var second = Sequence.Work(world, world.Facts, runner, []);

        Assert.NotNull(second);
        Assert.Equal(upgrades.Skip(1).Order(), Candidates(second).Order());
    }

    private static IEnumerable<int> Candidates(Prompt asked) => asked.Affordances.Select(affordance => affordance.AnchorId);

    private static Decision Take(Prompt asked, int card) =>
        Decision.Take(asked.Affordances.Single(affordance => affordance.AnchorId == card).Id);

    private static (World World, Card Source) Board(string scene)
    {
        var dealt = SoundnessScenes.Deal(scene, new AbilityRunner(SoundnessBook.Program("{\"draw\":{\"player\":\"you\",\"count\":1}}")));
        return (dealt.World, dealt.Find(new SceneCard(SoundnessBook.Mover)));
    }

    private static AbilityQueryContext Context(World world, Card source) =>
        new(world, source, new Occurrence(1, []), 0, source.Incarnation, null, null, null, []);
}

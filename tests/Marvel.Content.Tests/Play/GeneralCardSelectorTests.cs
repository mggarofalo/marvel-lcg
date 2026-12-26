using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>The general card selector: what <c>select</c> keeps, in what order, and what it refuses.</summary>
public sealed class GeneralCardSelectorTests
{
    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    private static readonly AbilityLocation Location = new("01005", 0, "effect");

    [Theory]
    [InlineData("{\"select\":{\"kind\":\"villain\"}}", "select/kind")]
    [InlineData("{\"select\":{\"kind\":\"mainScheme\"}}", "select/kind")]
    [InlineData("{\"select\":{\"kind\":\"event\"}}", "select/kind")]
    [InlineData("{\"select\":{\"kind\":[]}}", "select/kind")]
    [InlineData("{\"select\":{\"kind\":[\"ally\",\"ally\"]}}", "select/kind")]
    [InlineData("{\"select\":{\"controller\":\"trigger.player\"}}", "select/controller")]
    [InlineData("{\"select\":{\"owner\":\"anyone\"}}", "select/owner")]
    [InlineData("{\"select\":{\"trait\":\"\"}}", "select/trait")]
    [InlineData("{\"select\":{\"except\":{\"query\":\"villain\"}}}", "select/except")]
    [InlineData("{\"select\":{\"except\":\"nobody\"}}", "select/except")]
    [InlineData("{\"select\":{\"area\":\"allies\"}}", "select/area")]
    public void ACombinationTheSelectorCannotEvaluateIsRefusedAtLoad(string json, string path)
    {
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Cards(Selector(json), Location));

        Assert.Contains(path, failure.Message, StringComparison.Ordinal);
    }

    [Rule("rr:ownership-and-control.2")]
    [Rule("rr:ownership-and-control.8")]
    [Fact]
    public void YouControlTheUpgradesYouOwnInPlayAndNoEncounterAttachment()
    {
        // rr:ownership-and-control.2: "Cards enter play under their owner's control. Encounter
        // cards are considered to be under the control of the scenario." .8: a card "you
        // control" is one "in play currently under that player's control".
        var (world, source) = Board();
        var minion = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var villain = world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        var attachment = world.CreateCard("01163", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), host: minion.ObjectId));
        var webbed = world.CreateCard("01009", world.AreaOf(DeckType.UpgradesArea, PlayArea.Villains, host: villain.ObjectId, cardOwner: 0));
        var own = world.CreateCard("01046", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var theirs = world.CreateCard("01046", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(1), cardOwner: 1));

        var upgrades = Select(new AbilityCardFilter([CardKind.Upgrade]) { ControlledByYou = true });

        Assert.Equal([webbed, own], [.. Evaluate(world, source).Every(upgrades).OrderBy(card => card.ObjectId)]);
        Assert.DoesNotContain(attachment, Evaluate(world, source).Every(upgrades));
        Assert.DoesNotContain(theirs, Evaluate(world, source).Every(upgrades));
        Assert.Equal([attachment], Evaluate(world, source).Every(Select(new AbilityCardFilter([CardKind.Attachment]))));
    }

    [Rule("rr:in-play-and-out-of-play.4")]
    [Rule("rr:traits.1")]
    [Fact]
    public void OnlyCardsInPlayAreKeptAndTraitsAreTheCurrentOnes()
    {
        // rr:in-play-and-out-of-play.4: "Card abilities only interact with, and can only target,
        // cards that are in play." rr:traits.1: abilities "reference cards that possess or lack
        // specific traits", including a trait a lasting effect grants.
        var (world, source) = Board();
        var inPlay = world.CreateCard("01002", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        world.CreateCard("01002", world.Seats[0].Hand);
        world.CreateCard("01002", world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0));
        world.CreateCard("01002", world.Seats[0].Deck);
        var avenger = Select(new AbilityCardFilter([CardKind.Ally]) { Trait = "SOUNDNESS" });
        var other = Select(new AbilityCardFilter([CardKind.Ally]) { NotTrait = "SOUNDNESS" });

        Assert.Equal([inPlay], Evaluate(world, source).Every(Select(new AbilityCardFilter([CardKind.Ally]))));
        Assert.Empty(Evaluate(world, source).Every(avenger));
        Assert.Equal([inPlay], Evaluate(world, source).Every(other));
        world.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect, Traits.Granted + "SOUNDNESS", 1, Affects: inPlay.ObjectId));
        Assert.Equal([inPlay], Evaluate(world, source).Every(avenger));
        Assert.Empty(Evaluate(world, source).Every(other));
    }

    [Fact]
    public void ExceptLeavesOutTheBoundCardAndTitleAndOwnerNarrow()
    {
        var (world, source) = Board();
        var mine = world.CreateCard("01091", world.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0));
        var theirs = world.CreateCard("01091", world.AreaOf(DeckType.SupportsArea, PlayArea.Of(1), cardOwner: 1));

        Assert.Equal([source, mine, theirs], Evaluate(world, source).Every(Select(new AbilityCardFilter([CardKind.Support]))));
        Assert.Equal([mine, theirs], Evaluate(world, source).Every(Select(new AbilityCardFilter([CardKind.Support]) { Except = AbilityCardBinding.This })));
        Assert.Equal([mine, theirs], Evaluate(world, source).Every(Select(new AbilityCardFilter([]) { Title = Cards.Title("01091") })));
        Assert.Equal([source, mine], Evaluate(world, source).Every(Select(new AbilityCardFilter([CardKind.Support]) { OwnedByYou = true })));
    }

    [Fact]
    public void TheOrderIsTheBoardsPhysicalOrderAndReadingChangesNothing()
    {
        // Our choice: area by area as the world holds them, each from first card to last.
        var (world, source) = Board();
        var second = world.CreateCard("01002", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(1), cardOwner: 1));
        var first = world.CreateCard("01002", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        string digest = world.Digest().Canonical();
        long words = world.Random.Generator.WordsConsumed;
        var expected = world.Areas.Where(area => area.Type == DeckType.AlliesArea).SelectMany(area => area.Cards).ToList();

        Assert.Equal(expected, Evaluate(world, source).Every(Select(new AbilityCardFilter([CardKind.Ally]))));
        Assert.Equal([first, second], Evaluate(world, source).Every(
            new AbilityCardSelection.InObjectIdOrder(Select(new AbilityCardFilter([CardKind.Ally])))).Reverse());
        Assert.Equal(digest, world.Digest().Canonical());
        Assert.Equal(words, world.Random.Generator.WordsConsumed);
    }

    [Fact]
    public void AFilterWithoutAPlayerNeedsNoResolvingPlayer()
    {
        // An encounter card's ability has no resolving player; only a filter on one asks.
        var (world, source) = Board();
        var minion = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var context = Context(world, source) with { Player = -1 };

        Assert.Equal([minion], new AbilitySelectorEvaluation(context).Every(Select(new AbilityCardFilter([CardKind.Minion]))));
        Assert.Throws<RulesNotImplementedException>(() => new AbilitySelectorEvaluation(context)
            .Every(Select(new AbilityCardFilter([CardKind.Minion]) { ControlledByYou = true })));
    }

    [Fact]
    public void AProjectedBoardKeepsWhatEnteredDropsWhatLeftAndWillNotGuessAController()
    {
        // A projection records that a card entered play but not where, so who controls it is unknown.
        var (world, source) = Board();
        var staying = world.CreateCard("01002", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        var leaving = world.CreateCard("01084", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        var entering = world.CreateCard("01002", world.Seats[0].Hand);
        var expression = new AbilityExpressionContext(Context(world, source),
            System.Collections.Immutable.ImmutableDictionary<string, long>.Empty, [], "", 0, false, null);
        var context = new AbilityAdmissionContext(AuthoredCards.Program, world.ResourceAbilities, expression, new(), null);
        var state = new AreaProjectionState(context);
        state.Departed.Add(leaving.ObjectId);
        state.Entered.Add(entering.ObjectId);

        Assert.Equal([staying, entering], AbilityProjectedStateQueries.ProjectedEvery(
            Select(new AbilityCardFilter([CardKind.Ally])), state, context));
        Assert.Empty(AbilityProjectedStateQueries.ProjectedEvery(
            Select(new AbilityCardFilter([CardKind.Support]) { ControlledByYou = true, Except = AbilityCardBinding.This }), state, context));
        Assert.Throws<RulesNotImplementedException>(() => AbilityProjectedStateQueries.ProjectedEvery(
            Select(new AbilityCardFilter([CardKind.Ally]) { ControlledByYou = true }), state, context));
    }

    [Theory]
    [InlineData("{\"kind\":\"upgrade\",\"controller\":\"you\"}", "an upgrade you control", "all upgrades you control")]
    [InlineData("{\"kind\":[\"ally\",\"support\"],\"controller\":\"you\"}", "an ally or support you control", "all allies or supports you control")]
    [InlineData("{\"kind\":\"ally\",\"except\":\"this\"}", "another ally in play", "all other allies")]
    [InlineData("{\"kind\":\"minion\",\"notTrait\":\"ELITE\"}", "a non-ELITE minion in play", "all non-ELITE minions")]
    [InlineData("{\"owner\":\"you\"}", "a card you own", "all cards you own")]
    public void ADescriptionNamesEveryCriterion(string filter, string candidate, string every)
    {
        var selection = (AbilityCardSelection.Filtered)AbilityLowering.Cards(Selector("{\"select\":" + filter + "}"), Location);

        Assert.Equal(candidate, AbilityCardFilterPhrases.Candidate(selection.Filter));
        Assert.Equal(every, AbilityCardFilterPhrases.Every(selection.Filter));
    }

    private static AbilityCardSelection.Filtered Select(AbilityCardFilter filter) => new(filter);

    private static AbilitySelectorEvaluation Evaluate(World world, Card source) => new(Context(world, source));

    private static AbilityQueryContext Context(World world, Card source) =>
        new(world, source, new Occurrence(1, []), 0, source.Incarnation, null, null, null, []);

    private static AbilityValue Selector(string json) => AbilityCatalog.Parse(
        $$"""
        { "cards": [ { "card": "01005", "abilities": [ {
          "trigger": { "event": "WhenActionTriggered", "timing": "Action", "subject": "this" },
          "effect": { "heal": { "cards": {{json}}, "amount": 1 } }
        } ] } ] }
        """).Abilities[0].Effect.Require("cards");

    private static (World World, Card Source) Board()
    {
        var world = new World(Cards, 2);
        for (int i = 0; i < 2; i++)
        {
            var seat = world.CreateSeat($"p{i}");
            seat.IdentityCard = world.CreateCard(i == 0 ? "01001a" : "01010a", seat.Hero);
        }
        return (world, world.CreateCard("01006", world.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0)));
    }
}

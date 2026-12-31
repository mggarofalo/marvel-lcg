using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>The selector's printed set and classification criteria, and its play-area criterion, in every reading.</summary>
public sealed class PrintedAndPlayAreaCriteriaTests
{
    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    private static readonly AbilityLocation Location = new("01005", 0, "effect");

    [Theory]
    [InlineData("{\"select\":{\"set\":\"\"}}", "select/set")]
    [InlineData("{\"select\":{\"set\":[\"rocket\"]}}", "select/set")]
    [InlineData("{\"select\":{\"class\":[]}}", "select/class")]
    [InlineData("{\"select\":{\"class\":[\"Hero\",\"Hero\"]}}", "select/class")]
    [InlineData("{\"select\":{\"class\":\"\"}}", "select/class")]
    [InlineData("{\"select\":{\"resource\":\"Q\"}}", "select/resource")]
    [InlineData("{\"select\":{\"resource\":[\"energy\",\"mental\"]}}", "select/resource")]
    [InlineData("{\"select\":{\"playArea\":\"nobody\"}}", "select/playArea")]
    [InlineData("{\"select\":{\"playArea\":[\"you\",\"villain\"]}}", "select/playArea")]
    [InlineData("{\"select\":{\"in\":\"yourDiscardPile\",\"playArea\":\"you\"}}", "select/playArea")]
    [InlineData("{\"select\":{\"notCopyOf\":\"revealed\"}}", "select/notCopyOf")]
    [InlineData("{\"select\":{\"top\":2}}", "select/top")]
    public void ACriterionTheSelectorCannotEvaluateIsRefusedAtLoad(string json, string path)
    {
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Cards(Selector(json), Location));

        Assert.Contains(path, failure.Message, StringComparison.Ordinal);
    }

    [Rule("rr:classifications")]
    [Fact]
    public void SetAndClassKeepCardsByWhatTheyPrint()
    {
        // rr:classifications: "Each player card belongs to one of several classifications." A
        // card's set is printed on it too; the catalog's spelling of a set is ours.
        var (world, source) = Board();
        var pistol = world.CreateCard("16038", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var daggers = world.CreateCard("01046", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var cat = world.CreateCard("01002", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        var fury = world.CreateCard("01084", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        var minion = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));

        Assert.Equal([pistol], Evaluate(world, source).Every(Select(new AbilityCardFilter([CardKind.Upgrade]) { Set = "rocket" })));
        Assert.Empty(Evaluate(world, source).Every(Select(new AbilityCardFilter([CardKind.Upgrade]) { Set = "Rocket" })));
        Assert.Equal([cat], Evaluate(world, source).Every(Select(new AbilityCardFilter([CardKind.Ally]) { Classes = ["Hero"] })));
        Assert.Equal([fury], Evaluate(world, source).Every(Select(new AbilityCardFilter([CardKind.Ally]) { Classes = ["Basic"] })));
        Assert.Equal([cat, fury], [.. Evaluate(world, source)
            .Every(Select(new AbilityCardFilter([CardKind.Ally]) { Classes = ["Basic", "Hero"] })).OrderBy(card => card.ObjectId)]);
        Assert.DoesNotContain(minion, Evaluate(world, source).Every(Select(new AbilityCardFilter([]) { Classes = ["Hero", "Basic"] })));
        Assert.Contains(daggers, Evaluate(world, source).Every(Select(new AbilityCardFilter([]) { Classes = ["Hero"] })));
    }

    [Rule("rr:resource.1")]
    [Rule("rr:wild-resource.3")]
    [Fact]
    public void ResourceKeepsCardsThatPrintThatType()
    {
        // rr:wild-resource.3: outside a cost being paid "a wild resource does not have any
        // characteristic other than 'wild resource'", so a card that prints a wild icon is
        // kept by wild alone (ruling 437680ffd6d92fb8: "it must be "spent."").
        var (world, source) = Board();
        var allies = world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0);
        var energy = world.CreateCard("01002", allies);
        var wild = world.CreateCard("01011", allies);
        var physical = world.CreateCard("01041", allies);
        var held = world.CreateCard("01050", world.Seats[0].Hand);

        AbilityCardSelection.Filtered Allies(char resource) => Select(new AbilityCardFilter([CardKind.Ally]) { Resource = resource });
        Assert.Equal([energy], Evaluate(world, source).Every(Allies(Resources.Energy)));
        Assert.Equal([wild], Evaluate(world, source).Every(Allies(Resources.Wild)));
        Assert.Equal([physical], Evaluate(world, source).Every(Allies(Resources.Physical)));
        Assert.Empty(Evaluate(world, source).Every(Allies(Resources.Mental)));
        Assert.Equal([held], Evaluate(world, source).Every(Select(
            new AbilityCardFilter([]) { Areas = [AbilitySearchArea.YourHand], Resource = Resources.Energy })));
        Assert.Equal(Resources.Mental, Assert.IsType<AbilityCardSelection.Filtered>(AbilityLowering.Cards(
            Selector("{\"select\":{\"kind\":\"ally\",\"resource\":\"mental\"}}"), Location)).Filter.Resource);
    }

    [Rule("rr:classifications.2")]
    [Theory]
    [InlineData("Aggression", true)]
    [InlineData("Justice", true)]
    [InlineData("Leadership", true)]
    [InlineData("Protection", true)]
    [InlineData("'Pool", true)]
    [InlineData("Hero", false)]
    [InlineData("Basic", false)]
    [InlineData("aggression", false)]
    [InlineData(null, false)]
    public void TheAspectsAreTheClassificationsTheRuleNames(string? printed, bool aspect) =>
        Assert.Equal(aspect, CardClassification.IsAspect(printed));

    [Rule("rr:play-area.3")]
    [Rule("rr:villain-s-play-area.2")]
    [Rule("rr:player-s-play-area.3")]
    [Fact]
    public void PlayAreaKeepsCardsInThatPlayArea()
    {
        // rr:villain-s-play-area.2: "Attachment cards attached to cards in the villain's play
        // area are in the villain's play area." rr:player-s-play-area.3: "Minion cards engaged
        // with a player are in that player's play area".
        var (world, source) = Board();
        var villain = world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        var webbed = world.CreateCard("01009", world.AreaOf(DeckType.UpgradesArea, PlayArea.Villains, host: villain.ObjectId, cardOwner: 0));
        var own = world.CreateCard("01046", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var theirs = world.CreateCard("01046", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(1), cardOwner: 1));
        var engaged = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var other = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(1)));
        AbilityCardSelection.Filtered Upgrades(AbilityCardPlayArea area) => Select(new AbilityCardFilter([CardKind.Upgrade]) { PlayArea = area });

        Assert.Equal([webbed], Evaluate(world, source).Every(Upgrades(AbilityCardPlayArea.Villain)));
        Assert.Equal([own], Evaluate(world, source).Every(Upgrades(AbilityCardPlayArea.You)));
        Assert.Equal([own, theirs], [.. Evaluate(world, source).Every(Upgrades(AbilityCardPlayArea.APlayer)).OrderBy(card => card.ObjectId)]);
        Assert.Equal([engaged], Evaluate(world, source).Every(
            Select(new AbilityCardFilter([CardKind.Minion]) { PlayArea = AbilityCardPlayArea.You })));
        Assert.DoesNotContain(other, Evaluate(world, source).Every(
            Select(new AbilityCardFilter([CardKind.Minion]) { PlayArea = AbilityCardPlayArea.You })));
    }

    [Fact]
    public void YourPlayAreaNeedsAResolvingPlayerAndTheOthersDoNot()
    {
        var (world, source) = Board();
        var own = world.CreateCard("01046", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var context = new AbilityQueryContext(world, source, new Occurrence(-1, []), -1, source.Incarnation, null, null, null, []);

        Assert.Equal([own], new AbilitySelectorEvaluation(context).Every(
            Select(new AbilityCardFilter([CardKind.Upgrade]) { PlayArea = AbilityCardPlayArea.APlayer })));
        Assert.Throws<RulesNotImplementedException>(() => new AbilitySelectorEvaluation(context).Every(
            Select(new AbilityCardFilter([CardKind.Upgrade]) { PlayArea = AbilityCardPlayArea.You })));
    }

    [Rule("rr:villain-s-play-area.2")]
    [Rule("rr:player-s-play-area.3")]
    [Fact]
    public void AProjectedBoardPlacesWhatItMovedAndWillNotGuessWhereAnEnteredCardIs()
    {
        // A projection records the card an attachment moved onto and the player a minion engaged;
        // it records that a card entered play but not where, so its play area is unknown.
        var (world, source) = Board();
        var villain = world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        var moving = world.CreateCard("01046", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var staying = world.CreateCard("01046", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var minion = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(1)));
        var entering = world.CreateCard("01046", world.Seats[0].Hand);
        var expression = new AbilityExpressionContext(Context(world, source),
            System.Collections.Immutable.ImmutableDictionary<string, long>.Empty, [], "", 0, false, null);
        var context = new AbilityAdmissionContext(AuthoredCards.Program, world.ResourceAbilities, expression, new(), null);
        var state = new AreaProjectionState(context);
        state.Hosts[moving.ObjectId] = villain.ObjectId;
        state.EngagedWith[minion.ObjectId] = 0;
        var yours = Select(new AbilityCardFilter([CardKind.Upgrade]) { PlayArea = AbilityCardPlayArea.You });
        var villains = Select(new AbilityCardFilter([CardKind.Upgrade]) { PlayArea = AbilityCardPlayArea.Villain });

        Assert.Equal([staying], AbilityProjectedStateQueries.ProjectedEvery(yours, state, context));
        Assert.Equal([moving], AbilityProjectedStateQueries.ProjectedEvery(villains, state, context));
        Assert.Equal([minion], AbilityProjectedStateQueries.ProjectedEvery(
            Select(new AbilityCardFilter([CardKind.Minion]) { PlayArea = AbilityCardPlayArea.You }), state, context));
        Assert.Equal([moving, staying], [.. Evaluate(world, source).Every(yours).OrderBy(card => card.ObjectId)]);

        state.Entered.Add(entering.ObjectId);
        Assert.Throws<RulesNotImplementedException>(() => AbilityProjectedStateQueries.ProjectedEvery(yours, state, context));
        Assert.Equal([moving, staying, entering], [.. AbilityProjectedStateQueries.ProjectedEvery(
            Select(new AbilityCardFilter([CardKind.Upgrade]) { Classes = ["Hero"] }), state, context).OrderBy(card => card.ObjectId)]);
    }

    [Rule("rr:player-s-play-area.3")]
    [Fact]
    public void ATracePlacesAMinionWithThePlayerItEngaged()
    {
        var (world, source) = Board();
        var villain = world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        var minion = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(1)));
        var expression = new AbilityExpressionContext(Context(world, source),
            System.Collections.Immutable.ImmutableDictionary<string, long>.Empty, [], "", 0, false, null);
        var scope = new AbilityAdmission.AbilityAdmissionScope(
            new AbilityAdmissionContext(AuthoredCards.Program, world.ResourceAbilities, expression, new(), null));
        var yours = Select(new AbilityCardFilter([CardKind.Minion]) { PlayArea = AbilityCardPlayArea.You });
        var players = Select(new AbilityCardFilter([CardKind.Minion]) { PlayArea = AbilityCardPlayArea.APlayer });
        var villains = Select(new AbilityCardFilter([CardKind.Minion]) { PlayArea = AbilityCardPlayArea.Villain });

        var still = new AbilitySelectorTraceContext(villain.ObjectId, scope, [], [], [], []);
        Assert.False(AbilitySelectorTrace.TraceSelectorMatches(yours, minion, still));
        Assert.True(AbilitySelectorTrace.TraceSelectorMatches(players, minion, still));
        Assert.False(AbilitySelectorTrace.TraceSelectorMatches(villains, minion, still));

        var engaged = new AbilitySelectorTraceContext(villain.ObjectId, scope, [], [], [], new() { [minion.ObjectId] = 0 });
        Assert.True(AbilitySelectorTrace.TraceSelectorMatches(yours, minion, engaged));
    }

    [Theory]
    [InlineData("{\"kind\":\"upgrade\",\"set\":\"rocket\"}", "an upgrade from the Rocket set in play", "all upgrades from the Rocket set")]
    [InlineData("{\"kind\":\"ally\",\"class\":\"Hero\"}", "a hero-specific ally in play", "all hero-specific allies")]
    [InlineData("{\"class\":[\"Aggression\",\"Justice\",\"Leadership\",\"Protection\",\"'Pool\"]}", "an aspect card in play", "all aspect cards")]
    [InlineData("{\"title\":\"Power Stone\",\"playArea\":\"villain\"}", "a card titled Power Stone in the villain's play area", "all cards titled Power Stone in the villain's play area")]
    [InlineData("{\"title\":\"Power Stone\",\"playArea\":\"you\"}", "a card titled Power Stone in your play area", "all cards titled Power Stone in your play area")]
    [InlineData("{\"title\":\"Power Stone\",\"playArea\":\"aPlayer\"}", "a card titled Power Stone in a player's play area", "all cards titled Power Stone in a player's play area")]
    public void ADescriptionNamesThePrintedAndPlayAreaCriteria(string filter, string candidate, string every)
    {
        var selection = (AbilityCardSelection.Filtered)AbilityLowering.Cards(Selector("{\"select\":" + filter + "}"), Location);

        Assert.Equal(candidate, AbilityCardFilterPhrases.Candidate(selection.Filter));
        Assert.Equal(every, AbilityCardFilterPhrases.Every(selection.Filter));
    }

    [Fact]
    public void ThePrintedAndPlayAreaCriteriaLowerToTheFilter()
    {
        var filter = ((AbilityCardSelection.Filtered)AbilityLowering.Cards(Selector(
            "{\"select\":{\"kind\":\"upgrade\",\"set\":\"rocket\",\"class\":[\"Hero\",\"Basic\"],\"playArea\":\"aPlayer\"}}"), Location)).Filter;

        Assert.Equal("rocket", filter.Set);
        Assert.Equal(["Hero", "Basic"], filter.Classes);
        Assert.Equal(AbilityCardPlayArea.APlayer, filter.PlayArea);
        Assert.True(filter.ReadsPlayArea);
        Assert.False(filter.ReadsResolver);
        Assert.True((filter with { PlayArea = AbilityCardPlayArea.You }).ReadsResolver);
        Assert.Empty(filter.Relations);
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

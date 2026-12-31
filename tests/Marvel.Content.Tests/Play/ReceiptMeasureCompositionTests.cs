using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>
/// A measure composes with costs, powers and descriptions in shapes no shipped
/// card prints. Each synthetic support pairs a receipt with a reader that was
/// written for a different receipt.
/// </summary>
public sealed class ReceiptMeasureCompositionTests
{
    private const string Note = " " + AbilityEffectPhrase.CanChange;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [Rule("rr:choose-game-element.3.1")]
    [Rule("rr:cost.1")]
    public void AnExhaustionReceiptCountsACountedAttacksEnemies(int exhausted)
    {
        // rr:choose-game-element.3.1: choose "as many as are available" up to
        // the specified number; rr:cost.1: the cost is paid before the effect.
        var runner = Runner("01006", "Action", """
            {"attack":{"target":{ "select": { "kind": ["villain", "minion"] } },"count":{"measure":{"of":"exhausted"}},"as":"hit","effect":{
              "dealDamage":{"cards":{"bound":"hit"},"amount":1}}}}
            """, cost: """{"chooseCard":{"from":{"select":{"kind":"ally","controller":"you"}},"count":"anyNumber","effect":{"exhaust":"chosen"}}}""",
            labels: """["attack"]""");
        Card? source = null;
        Card[] allies = [];
        Card? minion = null;
        var (game, world) = Playing(board =>
        {
            source = InPlay(board, "01006");
            allies = [board.CreateCard("01002", board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0)),
                board.CreateCard("01020", board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0))];
            minion = board.CreateCard("01102", board.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        }, abilities: runner);
        var action = Assert.Single(game.Pending!.Affordances, offer => offer.AnchorId == source!.ObjectId);
        Assert.Equal("Attack: 1 damage, one enemy for each card exhausted this way", action.CommitLabel);
        game.Resolve(new Decision(action.Id, [.. allies.Take(exhausted).Select(card => card.ObjectId)]));
        var choice = Assert.Single(game.Pending!.Affordances);
        Assert.Equal(exhausted, choice.Targets!.Min);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        int[] targets = exhausted == 1 ? [minion!.ObjectId] : [minion!.ObjectId, villain.ObjectId];
        game.Resolve(new Decision(choice.Id, targets));
        Assert.Equal(1, minion.Damage);
        Assert.Equal(exhausted - 1, villain.Damage);
    }

    [Fact]
    [Rule("rr:cost.1")]
    public void PrintedResourcesReadTheExhaustedCardsNotTheirNumber()
    {
        // rr:cost.1: "pay cost resolve effect". The identity prints no resource
        // and Black Cat prints one, so the measure reads one, not two.
        var runner = Runner("01006", "Action", """
            {"chooseCard":{"from":{"select": {"kind": ["villain", "minion"]}},"effect":{"dealDamage":{"cards":"chosen",
              "amount":{"measure":{"of":"exhausted","total":"printedResources"}}}}}}
            """, cost: """{"chooseCard":{"from":{"select":{"kind":["hero","alterEgo","ally"],"controller":"you"}},"count":"anyNumber","effect":{"exhaust":"chosen"}}}""");
        Card? source = null;
        Card? ally = null;
        var (game, world) = Playing(board =>
        {
            source = InPlay(board, "01006");
            ally = board.CreateCard("01002", board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        }, hero: true, abilities: runner);
        var action = Assert.Single(game.Pending!.Affordances, offer => offer.AnchorId == source!.ObjectId);
        Assert.Equal("Choose an enemy in play: deal damage equal to the printed resources on the cards exhausted this way "
            + "to the chosen enemy." + Note, action.Description);
        Assert.Equal([world.Seats[0].IdentityCard.ObjectId, ally!.ObjectId], action.Targets!.Legal.Order());
        game.Resolve(new Decision(action.Id, [world.Seats[0].IdentityCard.ObjectId, ally!.ObjectId]));
        Assert.False(world.Seats[0].IdentityCard.Ready);
        Assert.False(ally.Ready);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var choice = Assert.Single(game.Pending!.Affordances, offer => offer.AnchorId == villain.ObjectId);
        game.Resolve(new Decision(choice.Id, []));
        Assert.Equal(1, villain.Damage);
    }

    [Theory]
    [InlineData("""{"chooseCard":{"from":{"select": {"kind": ["villain", "minion"]}},"effect":{"dealDamage":{"cards":"chosen","amount":{"add":[1,{"measure":{"of":"discarded","count":"type"}}]}}}}}""",
        "Choose an enemy in play: deal damage equal to 1 plus the number of different card types among the cards discarded this way to the chosen enemy." + Note)]
    [InlineData("""{"chooseCard":{"from":{"select": {"kind": ["villain", "minion"]}},"effect":{"dealDamage":{"cards":"chosen","amount":{"measure":{"of":"discarded","total":"cost"}}}}}}""",
        "Choose an enemy in play: deal damage equal to the printed costs of the cards discarded this way to the chosen enemy." + Note)]
    [InlineData("""{"chooseCard":{"from":{"select": {"kind": ["mainScheme", "sideScheme"]}},"effect":{"removeThreat":{"scheme":"chosen","amount":{"measure":{"of":"discarded","total":"printedResources","resource":"energy"}}}}}}""",
        "Choose a scheme in play: remove threat equal to the printed energy resources on the cards discarded this way from the chosen scheme." + Note)]
    public void AnyAmountTakingInstructionPhrasesAMeasureFromItsParts(string effect, string description)
    {
        // The consumer asks for the amount's phrase; no consumer names the field.
        var runner = Runner("01006", "Action", effect, cost: """{"chooseCard":{"from":{"select":{"in":"yourHand"}},"effect":{"discard":"chosen"}}}""");
        Card? source = null;
        var (game, _) = Playing(board =>
        {
            source = InPlay(board, "01006");
            board.CreateCard("01002", board.Seats[0].Hand);
            board.TheCardIn(DeckType.MainSchemesArea)!.PlaceTokens("k_threat", 3);
        }, abilities: runner);
        var action = Assert.Single(game.Pending!.Affordances, offer => offer.AnchorId == source!.ObjectId);
        Assert.Equal(description, action.Description);
    }

    [Fact]
    public void ARepeatCountedByAPrintedFieldRaisesRatherThanGuessItsStability()
    {
        // Only a receipt's card count is known not to change after payment, so a
        // repeat counted by a printed field of those cards is not admitted yet.
        var runner = Runner("01006", "Action", """
            {"forEach":{"count":{"measure":{"of":"exhausted","total":"printedResources"}},
              "effect":{"draw":{"player":"you","count":1}}}}
            """, cost: """{"chooseCard":{"from":{"select":{"kind":"ally","controller":"you"}},"count":"anyNumber","effect":{"exhaust":"chosen"}}}""");
        var (_, world) = Playing(board => InPlay(board, "01006"), abilities: new NoCardAbilities());
        world.Abilities = runner;
        world.CreateCard("01002", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        var error = Assert.Throws<RulesNotImplementedException>(() => runner.Actions(world, 0));
        Assert.Contains("for-each count after state may change", error.Message);
    }

    [Fact]
    public void PrintedResourcesOverSeveralHandDiscardsRaiseRatherThanGuessAdmission()
    {
        // Admission projects a multi-card hand discard by count alone, so a
        // reader of the discarded cards' printed icons cannot be admitted yet.
        var runner = Runner("01006", "Action", """
            {"dealDamage":{"cards":"theVillain","amount":{"measure":{"of":"discarded","total":"printedResources"}}}}
            """, cost: """{"chooseCard":{"from":{"select":{"in":"yourHand"}},"count":"anyNumber","effect":{"discard":"chosen"}}}""");
        var (_, world) = Playing(board => InPlay(board, "01006"), abilities: new NoCardAbilities());
        world.Abilities = runner;
        world.CreateCard("01088", world.Seats[0].Hand);
        var error = Assert.Throws<RulesNotImplementedException>(() => runner.Actions(world, 0));
        Assert.Contains("reads physical receipt traits or icons", error.Message);
    }
}

using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>A number of counters the payer chooses before the arrow: "up to N" and "any number".</summary>
public sealed class ChosenCounterCostTests : CoreCardTestBase
{
    private const string Number = "test counters";
    private const string UpToFour = """{"upTo":4}""";
    private const string AnyNumber = "\"anyNumber\"";
    private const string MarkRemoved = """{"placeCounters":{"card":"you","counter":"mark","count":{"measure":{"of":"removed"}}}}""";

    [Theory]
    [InlineData(UpToFour, 2, 2)]
    [InlineData(UpToFour, 4, 4)]
    [InlineData(UpToFour, 9, 4)]
    [InlineData(AnyNumber, 1, 1)]
    [InlineData(AnyNumber, 9, 9)]
    [Rule("rr:cost.9")]
    public void TheOfferAsksForANumberFromOneToWhatTheCardHoldsAndThePrintedCeiling(string count, int held, int most)
    {
        // "If a cost requires a number of game elements equal to 'any number' or 'up to' a given
        // number, a minimum of one such game element is required to pay the cost."
        var board = Board(Cost(count), MarkRemoved, held);

        var offer = board.Runner.Describe(board.World, Action(board));
        var price = Assert.Single(offer.CostOptions);

        Assert.Equal(new VariableRequest(Number, 1, most), Assert.Single(price.VariableRequests));
        // No resource is owed: the price is nothing but the number.
        Assert.Equal("0", price.Cost);
        Assert.Empty(price.Generators);
        Assert.True(ResourcePayment.Allows(price, [], new Dictionary<string, long> { [Number] = most }, []));
    }

    [Theory]
    [InlineData(UpToFour)]
    [InlineData(AnyNumber)]
    [Rule("rr:cost.9")]
    public void ACardHoldingNoCounterCannotPayAChosenNumber(string count)
    {
        var board = Board(Cost(count), MarkRemoved, held: 0);

        Assert.DoesNotContain(board.Runner.Actions(board.World, 0), action => action.Card == board.Source.ObjectId);
    }

    [Theory]
    [InlineData(UpToFour, 5, 1)]
    [InlineData(UpToFour, 5, 3)]
    [InlineData(UpToFour, 5, 4)]
    [InlineData(AnyNumber, 5, 5)]
    [InlineData(AnyNumber, 5, 2)]
    [Rule("rr:cost-arrow-icon")]
    [Rule("rr:non-numerical-variable")]
    public void ThePaymentRemovesExactlyTheDefinedNumberAndTheEffectReadsIt(string count, int held, int chosen)
    {
        var board = Board(Cost(count), MarkRemoved, held);

        Execute(board, chosen);

        Assert.Equal(held - chosen, board.Source.Tokens.GetValueOrDefault("c_test"));
        Assert.Equal(chosen, board.World.Seats[0].IdentityCard.Tokens.GetValueOrDefault("c_mark"));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(3L)]
    [InlineData(5L)]
    [InlineData(-1L)]
    [InlineData(null)]
    [Rule("rr:cost.10")]
    public void ANumberOutsideTheOfferPaysNothing(long? chosen)
    {
        // "A player must be able to pay all of the costs of a card or ability, or none of them."
        // Two counters held under "up to 4": one and two are the only numbers.
        var board = Board(Cost(UpToFour), MarkRemoved, held: 2);
        var action = Action(board);
        string before = board.World.Digest().Canonical();

        Assert.Throws<RulesNotImplementedException>(() => board.Runner.ExecuteAction(board.World,
            new PlayerAction(action, [], [], chosen is { } number ? new Dictionary<string, long> { [Number] = number } : null)));

        Assert.Equal(before, board.World.Digest().Canonical());
        Assert.Equal(2, board.Source.Tokens.GetValueOrDefault("c_test"));
    }

    [Theory]
    [InlineData("""{"add":[{"measure":{"of":"removed"}},-1]}""", 2, 3, 1)]
    [InlineData("""{"add":[2,{"mul":[-1,{"measure":{"of":"removed"}}]}]}""", 1, 1, 2)]
    [Rule("rr:cost.6")]
    public void ANumberThatWouldLeaveTheEffectNothingToDoIsNotOfferedAndIsRefusedWhenAnswered(
        string amount, int least, int most, int refused)
    {
        // "An ability cannot initiate (and therefore its costs cannot be paid) if the resolution
        // of its effect will not change the game state." Three counters are held; the effect
        // places a number of counters that is nothing for some of the numbers one to three.
        var board = Board(Cost(UpToFour), Mark(amount), held: 3);
        var action = Action(board);

        var request = Assert.Single(Assert.Single(board.Runner.Describe(board.World, action).CostOptions).VariableRequests);

        Assert.Equal(new VariableRequest(Number, least, most), request);
        Assert.Throws<RulesNotImplementedException>(() => board.Runner.ExecuteAction(board.World,
            new PlayerAction(action, [], [], new Dictionary<string, long> { [Number] = refused })));
        Assert.Equal(3, board.Source.Tokens.GetValueOrDefault("c_test"));
        Execute(board, least);
        Assert.Equal(3 - least, board.Source.Tokens.GetValueOrDefault("c_test"));
        Assert.Equal(1, board.World.Seats[0].IdentityCard.Tokens.GetValueOrDefault("c_mark"));
    }

    [Fact]
    [Rule("rr:cost.6")]
    public void AnAbilityNoNumberAdmitsIsNotOffered()
    {
        // Two counters held, and the effect places something only when three were removed.
        var board = Board(Cost(UpToFour), Mark("""{"add":[{"measure":{"of":"removed"}},-2]}"""), held: 2);

        Assert.DoesNotContain(board.Runner.Actions(board.World, 0), action => action.Card == board.Source.ObjectId);
    }

    [Theory]
    [InlineData("Response", 1)]
    [InlineData("Interrupt", 3)]
    [Rule("rr:cost.6")]
    public void AWindowAbilityIsAdmittedAndPaidWithTheDefinedNumber(string timing, int chosen)
    {
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[{"card":"01066","abilities":[{
              "trigger":{"event":"WhenActionTriggered","timing":"TIMING"},
              "cost":{"removeCounters":{"card":"this","counter":"test","count":{"upTo":4}}},
              "effect":{"placeCounters":{"card":"you","counter":"mark","count":{"measure":{"of":"removed"}}}}}]}]}
            """.Replace("TIMING", timing, StringComparison.Ordinal)));
        var world = Hero("01001a");
        world.Abilities = runner;
        var source = world.CreateCard("01066", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        source.PlaceTokens("c_test", 3);
        var occurrence = new Occurrence(0, ["WhenActionTriggered"], Player: 0);
        var pending = new PendingAbility(source.ObjectId, timing == "Response" ? AbilityType.Response : AbilityType.Interrupt, 0);

        Assert.Throws<RulesNotImplementedException>(() => runner.ResolveWindow(world, occurrence, pending,
            new Decision(source.ObjectId, [], [], new Dictionary<string, long> { [Number] = 4 })));
        Assert.Equal(3, source.Tokens.GetValueOrDefault("c_test"));
        runner.ResolveWindow(world, occurrence, pending,
            new Decision(source.ObjectId, [], [], new Dictionary<string, long> { [Number] = chosen }));

        Assert.Equal(3 - chosen, source.Tokens.GetValueOrDefault("c_test"));
        Assert.Equal(chosen, world.Seats[0].IdentityCard.Tokens.GetValueOrDefault("c_mark"));
    }

    [Fact]
    [Rule("rr:cost.7")]
    public void InATwoHandedGameTheNumberIsAskedOfThePlayerWhoPaysAndTakenFromTheirCard()
    {
        // "that player must pay costs with cards and/or game elements they control."
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[{"card":"01066","abilities":[{
              "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
              "cost":{"removeCounters":{"card":"you","counter":"test","count":{"upTo":4}}},
              "effect":{"placeCounters":{"card":"you","counter":"mark","count":{"measure":{"of":"removed"}}}}}]}]}
            """));
        var world = Hero("01001a", players: 2);
        world.Abilities = runner;
        var source = world.CreateCard("01066", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(1), cardOwner: 1));
        world.Seats[0].IdentityCard.PlaceTokens("c_test", 4);
        world.Seats[1].IdentityCard.PlaceTokens("c_test", 2);

        Assert.DoesNotContain(runner.Actions(world, 0), option => option.Card == source.ObjectId);
        var action = Assert.Single(runner.Actions(world, 1), option => option.Card == source.ObjectId);
        var offer = runner.Describe(world, action);

        Assert.Equal(1, offer.AnchorPlayer);
        Assert.Equal(new VariableRequest(Number, 1, 2), Assert.Single(Assert.Single(offer.CostOptions).VariableRequests));
        runner.ExecuteAction(world, new PlayerAction(action, [], [], new Dictionary<string, long> { [Number] = 2 }));
        Assert.Equal(4, world.Seats[0].IdentityCard.Tokens.GetValueOrDefault("c_test"));
        Assert.Equal(0, world.Seats[1].IdentityCard.Tokens.GetValueOrDefault("c_test"));
        Assert.Equal(2, world.Seats[1].IdentityCard.Tokens.GetValueOrDefault("c_mark"));
        Assert.Equal(0, world.Seats[0].IdentityCard.Tokens.GetValueOrDefault("c_mark"));
    }

    [Theory]
    [InlineData("""{"removeCounters":{"card":"this","counter":"test","count":{"upTo":2}}}""", "", "stands only before the arrow")]
    [InlineData("""{"removeCounters":{"card":"this","counter":"test","count":"anyNumber"}}""", "", "stands only before the arrow")]
    [InlineData(MarkRemoved, """{"and":[{"removeCounters":{"card":"this","counter":"test","count":{"upTo":2}}},{"removeCounters":{"card":"you","counter":"test","count":"anyNumber"}}]}""", "chooses no other number")]
    [InlineData(MarkRemoved, """{"and":[{"removeCounters":{"card":"this","counter":"test","count":{"upTo":2}}},{"removeCounters":{"card":"this","counter":"other","count":1}}]}""", "removes no other counters")]
    [InlineData(MarkRemoved, """{"and":[{"removeCounters":{"card":"this","counter":"test","count":"anyNumber"}},{"spend":{"count":"anyNumber","resource":"energy"}}]}""", "chooses no other number")]
    [InlineData(MarkRemoved, """{"removeCounters":{"card":"this","counter":"test","count":{"upTo":0}}}""", "positive integer")]
    [InlineData(MarkRemoved, """{"removeCounters":{"card":"this","counter":"test","count":{"upTo":2,"atLeast":1}}}""", "atLeast")]
    [InlineData(MarkRemoved, """{"removeCounters":{"card":{"select":{"kind":["ally"]}},"counter":"test","count":{"upTo":2}}}""", "card")]
    public void TheLoaderRefusesAChosenNumberItCannotAsk(string effect, string cost, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => new AbilityRunner(Parse(cost.Length == 0 ? "" : "\"cost\":" + cost + ",", effect)));

        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"heal":{"card":"this","amount":1}}""")]
    [InlineData("""{"discard":"this"}""")]
    [InlineData("""{"dealDamage":{"cards":"this","amount":1}}""")]
    public void AChosenNumberBesideAPartWhoseProjectionFollowsOnlyAWrittenCountIsNotImplemented(string part)
    {
        var failure = Assert.Throws<RulesNotImplementedException>(() => new AbilityRunner(Parse(
            "\"cost\":{\"and\":[" + Remove(UpToFour) + "," + part + "]},", MarkRemoved)));

        Assert.Contains("paid alone, or beside an exhaust or a resource price", failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Resource", """{"generate":"energy"}""")]
    [InlineData("ForcedResponse", MarkRemoved)]
    public void AChosenNumberOnAnAbilityNoPaymentDecisionOffersIsNotImplemented(string timing, string effect)
    {
        var failure = Assert.Throws<RulesNotImplementedException>(() => new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[{"card":"01066","abilities":[{
              "trigger":{"event":"WhenActionTriggered","timing":"TIMING"},
              "cost":{"removeCounters":{"card":"this","counter":"test","count":"anyNumber"}},
              "effect":EFFECT}]}]}
            """.Replace("TIMING", timing, StringComparison.Ordinal).Replace("EFFECT", effect, StringComparison.Ordinal))));

        Assert.Contains("which no payment decision asks for", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    [Rule("rr:cost.5")]
    public void AChosenNumberIsPaidTogetherWithTheOtherPartsOfItsCost()
    {
        // "If multiple costs for a single card or ability require payment, those costs must be paid simultaneously."
        var board = Board("\"cost\":{\"and\":[{\"exhaust\":\"this\"}," + Remove(UpToFour) + "]},", MarkRemoved, held: 3);

        Execute(board, 2);

        Assert.False(board.Source.Ready);
        Assert.Equal(1, board.Source.Tokens.GetValueOrDefault("c_test"));
        Assert.Equal(2, board.World.Seats[0].IdentityCard.Tokens.GetValueOrDefault("c_mark"));
    }

    [Fact]
    [Rule("rr:cost.5")]
    public void AChosenNumberBesideAResourcePriceIsOneOfferWithThePriceAndTheRequest()
    {
        var board = Board("\"cost\":{\"and\":[" + Remove(UpToFour) + ",{\"spend\":{\"count\":1}}]},", MarkRemoved, held: 3);
        var paying = board.World.CreateCard("01088", board.World.Seats[0].Hand);
        var action = Action(board);
        var price = Assert.Single(board.Runner.Describe(board.World, action).CostOptions);
        var values = new Dictionary<string, long> { [Number] = 3 };

        Assert.Equal("1", price.Cost);
        Assert.Equal(new VariableRequest(Number, 1, 3), Assert.Single(price.VariableRequests));
        Assert.False(ResourcePayment.Allows(price, [], values, []));
        var allocation = ResourcePayment.Allocate(price, [paying.ObjectId], values);
        Assert.NotNull(allocation);
        Assert.True(ResourcePayment.Allows(price, [paying.ObjectId], values, allocation));
        board.Runner.ExecuteAction(board.World, new PlayerAction(action, [paying.ObjectId], [], values, allocation));

        Assert.Equal(0, board.Source.Tokens.GetValueOrDefault("c_test"));
        Assert.Equal(3, board.World.Seats[0].IdentityCard.Tokens.GetValueOrDefault("c_mark"));
        Assert.Equal(DeckType.DiscardPile, paying.Area.Type);
    }

    [Fact]
    [Rule("rr:cost.5")]
    public void AnEventPaymentThatSuspendsRemovesTheDefinedNumberOnceWhenItResumes()
    {
        // The event's resources come from an ability whose own cost defeats its card, which
        // opens an interrupt window before the counters are removed.
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[
              {"card":"06006","abilities":[{
                "trigger":{"event":"WhenActionTriggered","timing":"Action"},
                "cost":{"removeCounters":{"card":"you","counter":"test","count":{"upTo":4}}},
                "effect":{"placeCounters":{"card":"you","counter":"mark","count":{"measure":{"of":"removed"}}}}
              }]},
              {"card":"01030","abilities":[{
                "trigger":{"event":"WhenActionTriggered","timing":"Resource"},
                "cost":{"dealDamage":{"cards":"this","amount":2}},"effect":{"generate":["energy", "energy"]}
              }]},
              {"card":"01092","abilities":[{
                "trigger":{"event":"WhenCardWouldBeDefeated","timing":"Interrupt"},
                "effect":{"draw":{"player":"you","count":1}}
              }]}
            ]}
            """));
        Card? source = null;
        Card? generator = null;
        var (game, world) = Playing(board =>
        {
            source = board.CreateCard("06006", board.Seats[0].Hand);
            generator = board.CreateCard("01030", board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
            generator.TakeDamage(2);
            board.Seats[0].IdentityCard.PlaceTokens("c_test", 3);
            InPlay(board, "01092");
        }, abilities: runner);
        var identity = world.Seats[0].IdentityCard;
        var action = Assert.Single(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
        var price = Assert.Single(action.CostOptions);
        Assert.Equal(new VariableRequest(Number, 1, 3), Assert.Single(price.VariableRequests));
        var values = new Dictionary<string, long> { [Number] = 2 };
        var allocation = ResourcePayment.Allocate(price, [generator!.ObjectId], values);
        Assert.NotNull(allocation);

        game.Resolve(Decision.Take(action.Id, [], [generator.ObjectId], values, allocation));

        Assert.Equal(Question.Opportunity, game.Pending!.Asking);
        Assert.Equal(3, identity.Tokens.GetValueOrDefault("c_test"));
        game.Resolve(Decision.Decline);
        Assert.Equal(1, identity.Tokens.GetValueOrDefault("c_test"));
        Assert.Equal(2, identity.Tokens.GetValueOrDefault("c_mark"));
        Assert.Equal(DeckType.DiscardPile, source!.Area.Type);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    public void TheEngineSaysWhatIsChosen()
    {
        var self = new AbilityCardSelection.Bound(AbilityCardBinding.This);
        var upTo = new AbilityCostEffect.RemoveChosenCounters(self, "growth", new AbilityCostRange.UpTo(4));
        var any = new AbilityCostEffect.RemoveChosenCounters(self, "chi", new AbilityCostRange.Any());

        Assert.Equal("remove up to 4 growth counters from this card", AbilityTokenPhrases.RemoveChosenCounters(upTo));
        Assert.Equal("remove any number of chi counters from this card", AbilityTokenPhrases.RemoveChosenCounters(any));
        Assert.Equal(new AbilityCounterEffect.RemoveCounters(self, "growth", new AbilityNumber.Constant(3)), upTo.Of(3));
        Assert.Equal(4, upTo.Ceiling);
        Assert.Null(any.Ceiling);

        var board = Board(Cost(UpToFour), MarkRemoved, held: 1);
        Assert.Equal("Remove 1–4 test counters from Hawkeye", board.Runner.Describe(board.World, Action(board)).CostDescription);
        board = Board(Cost(AnyNumber), MarkRemoved, held: 1);
        Assert.Equal("Remove one or more test counters from Hawkeye", board.Runner.Describe(board.World, Action(board)).CostDescription);
    }

    private static string Mark(string amount) =>
        "{\"placeCounters\":{\"card\":\"you\",\"counter\":\"mark\",\"count\":" + amount + "}}";

    private static string Cost(string count) => "\"cost\":" + Remove(count) + ",";

    private static string Remove(string count) => """{"removeCounters":{"card":"this","counter":"test","count":COUNT}}"""
        .Replace("COUNT", count, StringComparison.Ordinal);

    private static AbilityBook Parse(string cost, string effect) => AbilityCatalog.Parse("""
        {"cards":[{"card":"01066","abilities":[{
          "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
          COST"effect":EFFECT}]}]}
        """.Replace("COST", cost, StringComparison.Ordinal).Replace("EFFECT", effect, StringComparison.Ordinal));

    private static (World World, AbilityRunner Runner, Card Source) Board(string cost, string effect, int held)
    {
        var runner = new AbilityRunner(Parse(cost, effect));
        var world = Hero("01001a");
        world.Abilities = runner;
        var source = world.CreateCard("01066", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        if (held > 0) source.PlaceTokens("c_test", held);
        world.CreateCard("01088", world.Seats[0].Deck);
        return (world, runner, source);
    }

    private static PendingAbility Action((World World, AbilityRunner Runner, Card Source) board) =>
        Assert.Single(board.Runner.Actions(board.World, 0), option => option.Card == board.Source.ObjectId);

    private static void Execute((World World, AbilityRunner Runner, Card Source) board, long chosen) =>
        board.Runner.ExecuteAction(board.World,
            new PlayerAction(Action(board), [], [], new Dictionary<string, long> { [Number] = chosen }));
}

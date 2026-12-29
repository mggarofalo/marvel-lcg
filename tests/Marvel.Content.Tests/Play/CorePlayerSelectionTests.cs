using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class CorePlayerSelectionTests
{
    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    [Rule("rr:choose-game-element.3.1")]
    [Fact]
    public void AncestralKnowledgeMovesThreeDifferentTitlesAndLeavesTheRest()
    {
        var world = Board("01040b");
        var card = world.CreateCard("01042", world.Seats[0].Hand);
        var payment = world.CreateCard("01044", world.Seats[0].Hand);
        world.CreateCard("01045", world.Seats[0].Deck);
        var discard = world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0);
        var first = world.CreateCard("01046", discard);
        var second = world.CreateCard("01047", discard);
        var third = world.CreateCard("01048", discard);
        var left = world.CreateCard("01049", discard);
        var runner = AuthoredCards.Runner();

        runner.ExecuteAction(world, new PlayerAction(new PendingAbility(card.ObjectId, AbilityType.Action, 0), [payment.ObjectId], []));
        var choice = Assert.Single(world.Agenda.Outstanding);
        runner.Chose(world, choice, Decision.Take(card.ObjectId,
                [first.ObjectId, second.ObjectId, third.ObjectId], []));

        Assert.Contains(left, discard.Cards);
        Assert.Contains(first, world.Seats[0].Deck.Cards);
        Assert.Contains(second, world.Seats[0].Deck.Cards);
        Assert.Contains(third, world.Seats[0].Deck.Cards);
    }

    [Rule("rr:initiating-abilities.step.2")]
    [Fact]
    public void AncestralKnowledgeNeedsACardInTheDiscardPile()
    {
        // rr:initiating-abilities.step.2: "If the card or ability does not have at least
        // one valid target, it cannot be played or initiated." The discarded cards it
        // shuffles are its targets.
        var world = Board("01040b");
        var card = world.CreateCard("01042", world.Seats[0].Hand);
        world.CreateCard("01044", world.Seats[0].Hand);
        var runner = AuthoredCards.Runner();
        Assert.DoesNotContain(runner.Actions(world, 0), action => action.Card == card.ObjectId);

        world.CreateCard("01046", world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0));
        Assert.Contains(runner.Actions(world, 0), action => action.Card == card.ObjectId);
    }

    [Rule("rr:traits")]
    [Rule("rr:threat")]
    [Rule("rr:ability.4")]
    [Fact]
    public void AerialCrisisInterdictionChoosesADifferentSchemeAfterTheFirstRemoval()
    {
        // 01012: "Remove 2 threat from a scheme. Then, if you have the Aerial trait, remove 2
        // threat from a different scheme." rr:ability.4: "resolve the ability one sentence at a
        // time", so the different scheme is chosen once the first removal is done.
        var world = Board("01010a");
        var aerial = world.CreateCard(
            "01017", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var card = world.CreateCard("01012", world.Seats[0].Hand);
        var payment = world.CreateCard("01044", world.Seats[0].Hand);
        world.CreateCard("01045", world.Seats[0].Deck);
        var main = world.CreateCard("01116a", world.AreaOf(DeckType.MainSchemesArea));
        var side = world.CreateCard("01127", world.AreaOf(DeckType.SideSchemesArea));
        main.PlaceTokens("k_threat", 4);
        side.PlaceTokens("k_threat", 3);
        var runner = AuthoredCards.Runner();
        world.Abilities = runner;

        runner.ExecuteAction(world, new PlayerAction(new PendingAbility(card.ObjectId, AbilityType.Action, 0), [payment.ObjectId], []));
        var first = Sequence.Work(world, Cards, runner, [])!;
        Assert.Equal([main.ObjectId, side.ObjectId], first.Affordances.Select(offer => offer.AnchorId).Order());
        Sequence.Answer(world, Cards, runner, first, Decision.Take(first.Affordances.Single(offer => offer.AnchorId == side.ObjectId).Id), []);
        var second = Sequence.Work(world, Cards, runner, [])!;
        Assert.Equal(1, side.Tokens["k_threat"]);
        Assert.Equal(4, main.Tokens["k_threat"]);
        Assert.Equal(main.ObjectId, Assert.Single(second.Affordances).AnchorId);
        Sequence.Answer(world, Cards, runner, second, Decision.Take(Assert.Single(second.Affordances).Id), []);
        Sequence.Finish(world, Cards, runner, []);

        Assert.Equal(2, main.Tokens["k_threat"]);
        Assert.Equal(1, side.Tokens["k_threat"]);
        Assert.True(DeckTypes.IsInPlay(aerial.Area.Type));
    }

    [Rule("rr:traits")]
    [Fact]
    public void CrisisInterdictionWithoutTheAerialTraitThwartsOneChosenScheme()
    {
        // 01012: "Remove 2 threat from a scheme. Then, if you have the Aerial trait, remove 2
        // threat from a different scheme." Without the trait no different scheme is asked for.
        var world = Board("01010a");
        var card = world.CreateCard("01012", world.Seats[0].Hand);
        var payment = world.CreateCard("01044", world.Seats[0].Hand);
        var (main, side) = TwoSchemes(world, 4, 3);
        var runner = AuthoredCards.Runner();
        world.Abilities = runner;

        runner.ExecuteAction(world, new PlayerAction(new PendingAbility(card.ObjectId, AbilityType.Action, 0), [payment.ObjectId], []));
        Answer(world, runner, prompt => Decision.Take(prompt.Affordances.Single(offer => offer.AnchorId == side.ObjectId).Id));

        Assert.Equal(4, main.Tokens["k_threat"]);
        Assert.Equal(1, side.Tokens["k_threat"]);
    }

    [Rule("rr:then.2")]
    [Fact]
    public void AerialCrisisInterdictionLeavesTheSecondSchemeWhenTheFirstRemovalFellShort()
    {
        // rr:then.2: "If the pre-'then' text of an effect does not fully resolve, the
        // post-'then' text does not attempt to resolve." The first scheme holds 1 threat, so
        // removing 2 from it does not fully resolve.
        var world = Board("01010a");
        world.CreateCard("01017", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var card = world.CreateCard("01012", world.Seats[0].Hand);
        var payment = world.CreateCard("01044", world.Seats[0].Hand);
        var (main, side) = TwoSchemes(world, 4, 1);
        var runner = AuthoredCards.Runner();
        world.Abilities = runner;

        runner.ExecuteAction(world, new PlayerAction(new PendingAbility(card.ObjectId, AbilityType.Action, 0), [payment.ObjectId], []));
        Answer(world, runner, prompt => Decision.Take(prompt.Affordances.Single(offer => offer.AnchorId == side.ObjectId).Id));

        Assert.False(world.Agenda.IsBusy);
        Assert.Equal(0, side.Tokens.GetValueOrDefault("k_threat"));
        Assert.Equal(4, main.Tokens["k_threat"]);
    }

    [Theory]
    [InlineData("01089", 2, 1)]
    [InlineData("01012", 4, 1)]
    [Rule("rr:choose-game-element.3.1")]
    public void MultitaskingPaidWithAMentalResourceThwartsADifferentSchemeForAnyHero(string paidWith, int mainLeft, int sideLeft)
    {
        // 15013: "Remove 2 threat from a scheme. If you paid for this card using a mental
        // resource, remove 2 threat from a different scheme." No trait is printed: Captain
        // Marvel here has no Aerial card. rr:choose-game-element.3.1: "The same target cannot
        // be chosen multiple times this way." Genius (01089) is mental; Crisis Interdiction (01012) as a resource is not.
        var world = Board("01010a");
        var card = world.CreateCard("15013", world.Seats[0].Hand);
        var payment = world.CreateCard(paidWith, world.Seats[0].Hand);
        var (main, side) = TwoSchemes(world, 4, 3);
        var runner = AuthoredCards.Runner();
        world.Abilities = runner;

        runner.ExecuteAction(world, new PlayerAction(new PendingAbility(card.ObjectId, AbilityType.Action, 0), [payment.ObjectId], []));
        var first = Sequence.Work(world, Cards, runner, [])!;
        Sequence.Answer(world, Cards, runner, first, Decision.Take(first.Affordances.Single(offer => offer.AnchorId == side.ObjectId).Id), []);
        // The different scheme is asked for only where a mental resource paid, and never the first again.
        var second = Sequence.Work(world, Cards, runner, []);
        Assert.Equal(mainLeft == 2, second is not null);
        if (second is not null)
            Sequence.Answer(world, Cards, runner, second, Decision.Take(Assert.Single(second.Affordances, offer => offer.AnchorId == main.ObjectId).Id), []);
        Sequence.Finish(world, Cards, runner, []);

        Assert.Equal(mainLeft, main.Tokens["k_threat"]);
        Assert.Equal(sideLeft, side.Tokens["k_threat"]);
    }

    private static (Card Main, Card Side) TwoSchemes(World world, int mainThreat, int sideThreat)
    {
        world.CreateCard("01045", world.Seats[0].Deck);
        var main = world.CreateCard("01116a", world.AreaOf(DeckType.MainSchemesArea));
        var side = world.CreateCard("01127", world.AreaOf(DeckType.SideSchemesArea));
        main.PlaceTokens("k_threat", mainThreat);
        side.PlaceTokens("k_threat", sideThreat);
        return (main, side);
    }

    private static void Answer(World world, Marvel.Cards.Run.AbilityRunner runner, Func<Prompt, Decision> decision)
    {
        var prompt = Sequence.Work(world, Cards, runner, [])!;
        Sequence.Answer(world, Cards, runner, prompt, decision(prompt), []);
        Sequence.Finish(world, Cards, runner, []);
    }

    [Rule("rr:appendix-ii-setup.step.16")]
    [Rule("rr:search.1")]
    [Rule("rr:search.3")]
    [Rule("rr:you-your.9")]
    [Fact]
    public void ForesightChoosesABlackPantherUpgradeAfterTheMulligan()
    {
        // If an ability searches "your" deck, the resolving player searches
        // their own deck. Foresight therefore offers this seat's upgrades.
        var world = Board("01040a,01040b");
        world.Seats[0].IdentityCard.TurnTo("01040b");
        var chosen = world.CreateCard("01046", world.Seats[0].Deck);
        var other = world.CreateCard("01047", world.Seats[0].Deck);
        for (int card = 0; card < 6; card++)
        {
            world.CreateCard("01044", world.Seats[0].Deck);
        }
        var runner = AuthoredCards.Runner();
        Assert.Single(runner.PlayerSetupCards(world, 0));
        var game = Game.Begin(world, Cards, runner);

        var setup = game.Resolve(Decision.Take(game.Pending!.Affordances.Single(option => option.Verb == Game.ResolveMulligans).Id));

        Assert.Equal(GamePhase.PlayerSetup, game.Phase);
        Assert.Equal(Question.Element, setup.Prompt!.Asking);
        Assert.True(setup.Prompt.ExposesConcealedCandidates);
        Assert.Contains(
            setup.Information,
            signal => signal.Kind == InformationKind.Search);
        Assert.Equal(
            [chosen.ObjectId, other.ObjectId],
            setup.Prompt.Affordances.Select(option => option.AnchorId).Order());

        game.Resolve(Decision.Take(chosen.ObjectId));

        Assert.Equal(GamePhase.PlayerTurn, game.Phase);
        Assert.Contains(chosen, world.Seats[0].Hand.Cards);
        Assert.Contains(other, world.Seats[0].Deck.Cards);
    }

    [Rule("rr:initiating-abilities.step.5")]
    [Rule("rr:non-numerical-variable.1")]
    [Rule("rr:player-turn.5")]
    [Fact]
    public void EnergyChannelsTwoActionsRemainDistinctAndSpendTheChosenX()
    {
        var world = Board("01010a");
        var channel = world.CreateCard(
            "01018", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        world.CreateCard("01116b", world.AreaOf(DeckType.MainSchemesArea));
        world.CreateCard("01044", world.Seats[0].Deck);
        var first = world.CreateCard("01014", world.Seats[0].Hand);
        var second = world.CreateCard("01014", world.Seats[0].Hand);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var runner = AuthoredCards.Runner();
        var game = Game.Begin(world, Cards, runner);
        game.Resolve(Decision.Take(game.Pending!.Affordances.Single(option => option.Verb == Game.ResolveMulligans).Id));

        world.CreateCard("01087", world.Seats[0].Deck);
        Assert.Single(world.Seats[0].Deck.Cards);
        var actions = game.Pending!.Affordances
            .Where(option => option.AnchorId == channel.ObjectId)
            .ToList();
        var charge = Assert.Single(actions);
        Assert.Equal("Channel Energy", charge.Label);
        var variable = Assert.Single(Assert.Single(charge.CostOptions).VariableRequests);
        Assert.Equal("X", variable.Name);
        Assert.Equal(1, variable.Min);
        Assert.Equal(8, variable.Max);

        var pending = runner.Actions(world, 0).ToList();
        runner.ExecuteAction(world, new PlayerAction(pending.Single(action => action.Ordinal == 0), [first.ObjectId, second.ObjectId], [], new Dictionary<string, long>(StringComparer.Ordinal) { ["X"] = 4 }));

        // Both generators produce six energy in total. X was defined as four
        // before payment, so the other two are overpaid and do not change X.
        Assert.Equal(Outcome.Unfinished, world.Result);
        Assert.Equal(4, channel.Tokens["c_energy"]);
        var charged = runner.Actions(world, 0)
            .Where(action => action.Card == channel.ObjectId)
            .ToList();
        Assert.Equal(2, charged.Count);
        Assert.NotEqual(charged[0].Ordinal, charged[1].Ordinal);
        runner.ExecuteAction(world, new PlayerAction(charged.Single(action => action.Ordinal == 1), [], []));
        var step = Assert.Single(world.Agenda.Outstanding);
        var target = runner.Choosing(world, step)!;
        Assert.Equal(Question.Element, target.Asking);
        var answer = Sequence.Work(world, Cards, runner, [])!;
        Sequence.Answer(world, Cards, runner, answer, Decision.Take(villain.ObjectId), []);
        Sequence.Finish(world, Cards, runner, []);

        Assert.Equal(Outcome.Unfinished, world.Result);
        Assert.Equal(8, villain.Damage);
        Assert.False(DeckTypes.IsInPlay(channel.Area.Type));
    }

    [Rule("rr:non-numerical-variable.1")]
    [Rule("rr:initiating-abilities.step.5")]
    [Fact]
    public void EnergyChannelOfferAndExecutionRequireEnergyForEveryChosenX()
    {
        // rr:non-numerical-variable.1: "the value of X is defined by card ability
        // or player choice". Energy Channel's printed cost is X energy resources.
        // rr:initiating-abilities.step.5: "If this step is reached and the cost(s)
        // cannot be paid, abort this process without paying any costs."
        var world = Board("01010a");
        var channel = world.CreateCard("01018", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        world.CreateCard("01116b", world.AreaOf(DeckType.MainSchemesArea));
        world.CreateCard("01044", world.Seats[0].Deck);
        var energy = world.CreateCard("01012", world.Seats[0].Hand);
        var mental = world.CreateCard("01015", world.Seats[0].Hand);
        var reserve = world.CreateCard("01014", world.Seats[0].Hand);
        var game = Game.Begin(world, Cards, AuthoredCards.Runner());
        game.Resolve(Decision.Take(game.Pending!.Affordances.Single(option => option.Verb == Game.ResolveMulligans).Id));
        world.CreateCard("01087", world.Seats[0].Deck);
        Assert.Single(world.Seats[0].Deck.Cards);
        var offer = Assert.Single(game.Pending!.Affordances, option => option.AnchorId == channel.ObjectId);
        var cost = Assert.Single(offer.CostOptions);
        var values = new Dictionary<string, long> { ["X"] = 2 };

        Assert.Equal("YY", ResourcePayment.RequiredResources(Assert.Single(cost.ResourceCosts), values));
        Assert.Null(ResourcePayment.Allocate(cost, [energy.ObjectId, mental.ObjectId], values));
        string before = world.Digest().Canonical();
        Assert.Throws<ArgumentException>(() => game.Resolve(
            Decision.Take(offer.Id, [], [energy.ObjectId, mental.ObjectId], values)));
        Assert.Equal(before, world.Digest().Canonical());
        var allocation = ResourcePayment.Allocate(cost, [reserve.ObjectId], values);
        Assert.NotNull(allocation);
        game.Resolve(Decision.Take(offer.Id, [], [reserve.ObjectId], values, allocation));
        Assert.Equal(Outcome.Unfinished, world.Result);
        Assert.Equal(2, channel.Tokens["c_energy"]);
        Assert.DoesNotContain(reserve, world.Seats[0].Hand.Cards);
        Assert.Contains(mental, world.Seats[0].Hand.Cards);
    }

    [Rule("rr:non-numerical-variable.1")]
    [Rule("rr:initiating-abilities.step.5")]
    [Fact]
    public void EnergyChannelRejectsAPaymentThatDoesNotDefineX()
    {
        // A generator selection is not the definition of X. Reject the forged
        // command before discarding the generator or placing any counters.
        var world = Board("01010a");
        var channel = world.CreateCard(
            "01018", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var energy = world.CreateCard("01014", world.Seats[0].Hand);
        var runner = AuthoredCards.Runner();
        var charge = Assert.Single(
            runner.Actions(world, 0),
            ability => ability.Card == channel.ObjectId && ability.Ordinal == 0);

        var thrown = Assert.Throws<RulesNotImplementedException>(() => runner.ExecuteAction(world, new PlayerAction(charge, [energy.ObjectId], [])));

        Assert.Contains("explicit value for X", thrown.Message, StringComparison.Ordinal);
        Assert.Same(world.Seats[0].Hand, energy.Area);
        Assert.False(channel.Tokens.ContainsKey("c_energy"));
    }

    [Rule("rr:target.2")]
    [Rule("rr:target.3")]
    [Fact]
    public void GammaSlamRequiresDamageOnSheHulkBeforeItIsOffered()
    {
        var world = Board("01019a,01019b");
        var hero = world.Seats[0].IdentityCard;
        hero.TurnTo("01019a");
        var slam = world.CreateCard("01021", world.Seats[0].Hand);
        world.CreateCard("01014", world.Seats[0].Hand);
        world.CreateCard("01088", world.Seats[0].Hand);
        var runner = AuthoredCards.Runner();

        Assert.DoesNotContain(
            runner.Actions(world, 0), ability => ability.Card == slam.ObjectId);

        hero.TakeDamage(1);

        Assert.Contains(
            runner.Actions(world, 0), ability => ability.Card == slam.ObjectId);
    }

    private static World Board(string identity)
    {
        var world = new World(Cards, players: 1);
        var seat = world.CreateSeat("p0");
        seat.IdentityCard = world.CreateCard(identity, seat.Hero);
        world.CreateCard("01113", world.AreaOf(DeckType.VillainArea));
        return world;
    }
}

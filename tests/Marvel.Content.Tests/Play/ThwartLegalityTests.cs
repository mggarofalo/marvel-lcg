using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>What a thwart may target, and what threat removal that is not a thwart may reach.</summary>
public sealed class ThwartLegalityTests
{
    private const string PatrolMinion = "16119";
    private const string CrisisScheme = "01108";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Rule("rr:patrol.1")]
    public void AgentThirteenRemovesThreatFromTheMainSchemeUnderPatrol(bool patrol)
    {
        // "The engaged player cannot thwart the main scheme." Agent 13's response reads "remove 2
        // threat from a scheme" and carries no thwart label, so it is not a thwart and patrol
        // does not bind it.
        Card? agent = null;
        Card? main = null;
        int[] payment = [];
        var (game, world) = CaptainAmericaFixture.PlayingCaptain(board =>
        {
            agent = board.CreateCard("03002", board.Seats[0].Hand);
            payment = [board.CreateCard("01088", board.Seats[0].Hand).ObjectId,
                board.CreateCard("01093", board.Seats[0].Hand).ObjectId];
            main = board.TheCardIn(DeckType.MainSchemesArea)!;
            main.PlaceTokens("k_threat", 4 - main.Tokens.GetValueOrDefault("k_threat"));
            if (patrol) board.CreateCard(PatrolMinion, board.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        });
        Assert.Equal(patrol, BasicPowers.Thwartable(world, world.Facts, 0).Count == 0);

        var play = Assert.Single(game.Pending!.Affordances, item => item.AnchorId == agent!.ObjectId && item.PlaysCard);
        game.Resolve(new Decision(play.Id, [world.Seats[0].IdentityCard.ObjectId], payment,
            Allocations: ResourcePayment.Allocate(play.CostOptions[0], payment)));
        var response = Assert.Single(game.Pending!.Affordances, item => item.AnchorId == agent!.ObjectId);
        game.Resolve(Decision.Take(response.Id));
        var target = Assert.Single(game.Pending!.Affordances, item => item.AnchorId == main!.ObjectId);
        game.Resolve(Decision.Take(target.Id));

        Assert.Equal(2, main!.Tokens["k_threat"]);
    }

    [Fact]
    [Rule("rr:crisis-icon.1")]
    public void AgentThirteenCannotRemoveThreatFromTheMainSchemeUnderACrisisIcon()
    {
        // "Player cards cannot remove threat from the main scheme." The crisis icon binds every
        // player card's removal, a thwart or not, so only the side scheme is offered.
        Card? agent = null;
        Card? main = null;
        Card? side = null;
        int[] payment = [];
        var (game, world) = CaptainAmericaFixture.PlayingCaptain(board =>
        {
            agent = board.CreateCard("03002", board.Seats[0].Hand);
            payment = [board.CreateCard("01088", board.Seats[0].Hand).ObjectId,
                board.CreateCard("01093", board.Seats[0].Hand).ObjectId];
            main = board.TheCardIn(DeckType.MainSchemesArea)!;
            main.PlaceTokens("k_threat", 4 - main.Tokens.GetValueOrDefault("k_threat"));
            side = board.CreateCard(CrisisScheme, board.AreaOf(DeckType.SideSchemesArea));
            side.PlaceTokens("k_threat", 3);
        });

        var play = Assert.Single(game.Pending!.Affordances, item => item.AnchorId == agent!.ObjectId && item.PlaysCard);
        game.Resolve(new Decision(play.Id, [world.Seats[0].IdentityCard.ObjectId], payment,
            Allocations: ResourcePayment.Allocate(play.CostOptions[0], payment)));
        var response = Assert.Single(game.Pending!.Affordances, item => item.AnchorId == agent!.ObjectId);
        game.Resolve(Decision.Take(response.Id));

        Assert.DoesNotContain(game.Pending!.Affordances, item => item.AnchorId == main!.ObjectId);
        var target = Assert.Single(game.Pending!.Affordances, item => item.AnchorId == side!.ObjectId);
        game.Resolve(Decision.Take(target.Id));
        Assert.Equal(4, main!.Tokens["k_threat"]);
        Assert.Equal(1, side!.Tokens["k_threat"]);
    }

    [Fact]
    [Rule("rr:patrol.1")]
    public void BrawnRemovesThreatFromTheMainSchemeUnderPatrol()
    {
        // "After Brawn attacks, remove 1 threat from a scheme": threat removal, not a thwart.
        var f = new HulkStarterFixture();
        var ally = f.World.CreateCard("10011", f.World.AreaOf(DeckType.AlliesArea, PlayArea.Of(1), cardOwner: 0));
        f.World.CreateCard(PatrolMinion, f.World.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(1)));
        long threat = f.Scheme.Tokens["k_threat"];
        Assert.Empty(BasicPowers.Thwartable(f.World, f.World.Facts, 1));

        AllyBasicPowers.AllyPower(f.World, f.World.Facts, ally, f.Villain, BasicPowers.AttackVerb, f.Events);
        f.Finish(prompt => prompt.Affordances.SingleOrDefault(a => a.AnchorId == ally.ObjectId) is { } offer
            ? new Decision(offer.Id, [f.Scheme.ObjectId], []) : null);

        Assert.Equal(threat - 1, f.Scheme.Tokens["k_threat"]);
    }

    // 01060 For Justice! chooses a scheme and thwarts it.
    [Theory]
    [InlineData("01060", false, false)]
    [InlineData("01060", true, false)]
    [InlineData("01060", false, true)]
    [Rule("rr:patrol.1")]
    [Rule("rr:crisis-icon.1")]
    public void AThwartOffersOnlyTheSchemesItMayTarget(string face, bool patrol, bool crisis)
    {
        // A thwart is bound by both: "The engaged player cannot thwart the main scheme", and
        // "Player cards cannot remove threat from the main scheme."
        var world = Board();
        var main = world.TheCardIn(DeckType.MainSchemesArea)!;
        main.PlaceTokens("k_threat", 5);
        var side = world.CreateCard(crisis ? CrisisScheme : "01109", world.AreaOf(DeckType.SideSchemesArea));
        side.PlaceTokens("k_threat", 3);
        if (patrol) world.CreateCard(PatrolMinion, world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var source = world.CreateCard(face, world.Seats[0].Hand);
        foreach (string resource in new[] { "01088", "01089", "01090" })
            world.CreateCard(resource, world.Seats[0].Hand);
        var runner = AuthoredCards.Runner();
        world.Abilities = runner;

        var action = Assert.Single(runner.Actions(world, 0), ability => ability.Card == source.ObjectId);
        Affordance offered = runner.Describe(world, action);

        Assert.Equal(patrol || crisis ? [side.ObjectId] : new[] { main.ObjectId, side.ObjectId }, offered.Targets!.Legal);
    }

    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    private static World Board()
    {
        var world = new World(Cards, players: 1);
        var seat = world.CreateSeat("p0");
        seat.IdentityCard = world.CreateCard("01010a", seat.Hero);
        world.CreateCard("01087", seat.Deck);
        world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        world.CreateCard("01097a", world.AreaOf(DeckType.MainSchemesArea));
        return world;
    }
}

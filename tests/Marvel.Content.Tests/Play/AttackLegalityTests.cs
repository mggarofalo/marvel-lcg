using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>A choice of enemy for an attack offers the enemies that attack may target, and no others.</summary>
public sealed class AttackLegalityTests
{
    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    // 01005 attacks its chosen enemy outright. 13032 All for One and 15005 Molecular Decay
    // resolve a step before the attack, and 16005 Root Stomp one after it.
    [Theory]
    [InlineData("01005")]
    [InlineData("13032")]
    [InlineData("15005")]
    [InlineData("16005")]
    [Rule("rr:guard.1")]
    [Rule("rr:attack-player-ability-type.4")]
    public void AGuardEngagedWithThePlayerLeavesTheVillainOutOfTheChoice(string face)
    {
        // "The engaged player cannot attack any villain." "Hero and ally attacks can target any
        // enemy, unless a card ability (such as guard) is preventing that enemy from being attacked."
        Assert.Equal(["Hydra Mercenary"], Offered(face, players: 1, guardSeat: 0));

        // rr:guard.1 binds while the minion "is engaged with a player": with none engaged, the villain is a target.
        Assert.Equal(["Rhino"], Offered(face, players: 1, guardSeat: null));
    }

    [Theory]
    [InlineData("01005")]
    [InlineData("13032")]
    [Rule("rr:guard.1")]
    public void AGuardEngagedWithAnotherPlayerBindsOnlyThatPlayer(string face)
    {
        // "The engaged player cannot attack any villain": one person playing two hands may
        // attack the villain with the hand the guard is not engaged with.
        Assert.Equal(["Hydra Mercenary", "Rhino"], Offered(face, players: 2, guardSeat: 1));
    }

    // The titles of the enemies the first player may choose, sorted. An ability whose choice
    // comes before anything else names them on its offer; any other asks once it is paid for.
    private static string[] Offered(string face, int players, int? guardSeat)
    {
        var (world, runner, source) = Board(face, players);
        if (guardSeat is { } seat)
            world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(seat)));
        var action = Assert.Single(runner.Actions(world, 0), ability => ability.Card == source.ObjectId);
        Affordance offered = runner.Describe(world, action);
        IEnumerable<int> ids;
        if (offered.Targets is { } targets) ids = targets.Legal;
        else
        {
            int[] hand = [.. world.Seats[0].Hand.Cards.Where(card => card != source).Select(card => card.ObjectId)];
            var cost = Assert.Single(offered.CostOptions);
            int[] paid = Enumerable.Range(0, hand.Length + 1).Select(count => hand[..count])
                .First(payment => ResourcePayment.Allocate(cost, payment) is not null);
            var events = runner.ExecuteAction(world, new PlayerAction(
                action, paid, [], Allocations: ResourcePayment.Allocate(cost, paid))).Events.ToList();
            ids = Sequence.Work(world, world.Facts, runner, events)!.Affordances.Select(choice => choice.AnchorId);
        }
        return [.. ids.Select(id => EffectiveCards.Title(world.Cards[id], world.Facts)).Order(StringComparer.Ordinal)];
    }

    private static (World World, ICardAbilities Runner, Card Source) Board(string face, int players)
    {
        var world = new World(Cards, players: players);
        for (int player = 0; player < players; player++)
        {
            var seat = world.CreateSeat("p" + player);
            seat.IdentityCard = world.CreateCard(player == 0 ? "01001a" : "01010a", seat.Hero);
            world.CreateCard("01087", seat.Deck);
        }
        world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        world.CreateCard("01097a", world.AreaOf(DeckType.MainSchemesArea));
        // Two encounter cards for Molecular Decay to discard.
        world.CreateCard("01101", world.AreaOf(DeckType.EncounterDeck));
        world.CreateCard("01101", world.AreaOf(DeckType.EncounterDeck));
        var source = world.CreateCard(face, world.Seats[0].Hand);
        foreach (string resource in new[] { "01088", "01089", "01090" })
            world.CreateCard(resource, world.Seats[0].Hand);
        var runner = AuthoredCards.Runner();
        world.Abilities = runner;
        return (world, runner, source);
    }
}

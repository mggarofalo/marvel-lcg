using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

// "The villain" and "the main scheme" on a prepared stage-II split: a central main scheme in no
// game area, and a main scheme and a Kang in each player's game area. Nonpublic composition.
public sealed class KangSingularReferenceTests : CoreCardTestBase
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void ACardInAGameAreaMeansThatAreasVillainAndMainScheme(int player)
    {
        // pack:mc11:game-areas: "Cards and components in one game area cannot affect another game area", so a card
        // there names its own area's Kang, and its own area's main scheme before the central one.
        var (world, _, schemes, villains) = Split();
        var source = world.Seats[player].IdentityCard;

        Assert.Same(villains[player], EncounterRouting.ReferencedVillain(world, source));
        Assert.Same(schemes[player], CardReferences.TheCardIn(world, DeckType.MainSchemesArea, source));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [Rule("rr:boost-boost-icon")]
    public void AFaceupBoostCardRefersFromItsActivatingEnemysGameArea(int player)
    {
        // A boost card lies in the villain's play area, in no game area; "each boost card on the
        // enemy is turned face up", so the activating enemy's place stands for it. Without that
        // it would reach both Kangs and every main scheme.
        var (world, _, schemes, villains) = Split();
        var boost = world.CreateCard("01104", world.AreaOf(DeckType.BoostingArea));
        Assert.Null(Places.GameAreaOf(world, boost));
        world.Activity.Restore(new EnemyActivationState(new EnemyActivation(villains[player].ObjectId, player, Attacking: false)));

        Assert.Same(villains[player], CardReferences.Referrer(world, boost));
        Assert.Same(villains[player], EncounterRouting.ReferencedVillain(world, boost));
        Assert.Same(schemes[player], CardReferences.TheCardIn(world, DeckType.MainSchemesArea, boost));
    }

    [Fact]
    public void ACardInNoGameAreaCannotChooseAmongTheCardsItReaches()
    {
        // pack:mc11:areas: stage 2B "remains in play in a central location" and reaches every game area. Which
        // Kang or which main scheme its text would mean no rule settles, so both references raise.
        var (world, central, _, _) = Split();
        Assert.Null(Places.GameAreaOf(world, central));

        var villain = Assert.Throws<RulesNotImplementedException>(() => EncounterRouting.ReferencedVillain(world, central));
        var scheme = Assert.Throws<RulesNotImplementedException>(
            () => CardReferences.TheCardIn(world, DeckType.MainSchemesArea, central));

        Assert.Contains(central.FaceId, villain.Message, StringComparison.Ordinal);
        Assert.Contains(central.FaceId, scheme.Message, StringComparison.Ordinal);
        Assert.Contains("3 are in reach", scheme.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WithOnlyTheCentralMainSchemeACardInNoGameAreaMeansIt()
    {
        var (world, central, schemes, _) = Split();
        foreach (var scheme in schemes) World.MoveToTop(scheme, world.AreaOf(DeckType.RemovedArea));

        Assert.Same(central, CardReferences.TheCardIn(world, DeckType.MainSchemesArea, central));
        Assert.Same(central, CardReferences.TheCardIn(world, DeckType.MainSchemesArea, world.Seats[0].IdentityCard));
    }

    [Fact]
    [Rule("rr:choose-game-element.1")]
    public void SeveralVillainsWithNoneActiveAreNotOneVillain()
    {
        // Without an active villain or game areas, naming one of two villains would be a
        // choice; a reference does not ask, so it raises. With one villain it names it.
        var (world, _) = KangTemporalFixture.Board(players: 1);
        var source = world.Seats[0].IdentityCard;
        var first = world.TheCardIn(DeckType.VillainArea)!;
        Assert.Same(first, EncounterRouting.ReferencedVillain(world, source));

        world.CreateCard("01136", world.AreaOf(DeckType.VillainArea));

        var thrown = Assert.Throws<RulesNotImplementedException>(() => EncounterRouting.ReferencedVillain(world, source));
        Assert.Contains(source.FaceId, thrown.Message, StringComparison.Ordinal);
    }

    private static (World World, Card Central, Card[] Schemes, Card[] Villains) Split()
    {
        var world = new World(Cards, 2, 42);
        for (int player = 0; player < 2; player++)
        {
            var seat = world.CreateSeat($"p{player}");
            seat.IdentityCard = world.CreateCard("01001a,01001b", seat.Hero);
            world.Join(PlayArea.Of(player), world.CreateGameArea(), "prepared split", []);
        }
        var central = world.CreateCard("11008a,11008b", world.AreaOf(DeckType.MainSchemesArea));
        central.TurnTo("11008b");
        world.Detach(PlayArea.Villains, "prepared split", []);
        var schemes = new Card[2];
        var villains = new Card[2];
        for (int player = 0; player < 2; player++)
        {
            var local = PlayArea.Of(player);
            schemes[player] = world.CreateCard(player == 0 ? "11009b" : "11010b", world.AreaOf(DeckType.MainSchemesArea, local));
            villains[player] = world.CreateCard(player == 0 ? "11002" : "11003", world.AreaOf(DeckType.VillainArea, local));
        }
        return (world, central, schemes, villains);
    }
}

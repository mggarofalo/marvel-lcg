using Marvel.Rules.Play;
using Marvel.Rules.State;
using Xunit;

namespace Marvel.Rules.Tests.Play;

/// <summary>Where a card discarded beside a declared deck goes when no declared pile takes it.</summary>
public sealed class DeclaredDeckDiscardTests
{
    private static readonly AreaDeclaration Weapons = new("weapon_deck", "weapon deck", AreaKind.Deck, AreaScope.Shared);

    [Fact]
    public void ACardFromADeckDeclaredWithoutAPileIsDiscardedToItsOrdinaryPileAndNeverReturns()
    {
        // pack:mc10:experimental-weapons-deck: "When that card is discarded,
        // it is placed in the encounter deck discard pile."
        var world = Board(new BroughtArea(Weapons));
        var weapon = world.CreateCard("weapon", world.AreaOf(DeckType.AsideDeck));
        DeclaredAreaMoves.Enter(world, weapon, "weapon_deck", "setup", "Shuffle_Into", []);
        Assert.False(weapon.FaceUp);
        Assert.True(DeckTypes.IsConcealedPile(weapon.Area.Type));

        Assert.Same(weapon, DeclaredAreaMoves.TakeTop(world, "weapon_deck", "reveal", []));
        World.MoveToTop(weapon, world.AreaOf(DeckType.UpgradesArea));
        Discard.Card(world, weapon, "discard", []);

        Assert.Equal([weapon], world.AreaOf(DeckType.EncounterDiscardPile).Cards);
        Assert.Null(DeclaredAreaMoves.TakeTop(world, "weapon_deck", "reveal", []));
        Assert.Equal(Outcome.Unfinished, world.Result);
        Assert.Empty(world.TheCardIn(DeckType.MainSchemesArea)!.Tokens);
    }

    [Fact]
    public void AGameThatBringsNoDeclaredPileDiscardsASideSchemeToTheEncounterDiscardPile()
    {
        var world = Board();
        var scheme = world.CreateCard("side", world.AreaOf(DeckType.SideSchemesArea));

        Discard.Card(world, scheme, "defeat", []);

        Assert.Equal([scheme], world.AreaOf(DeckType.EncounterDiscardPile).Cards);
        Assert.DoesNotContain(world.Areas, area => DeckTypes.IsDeclared(area.Type));
    }

    private static World Board(params BroughtArea[] brought)
    {
        var world = new World(new Printed(), 1);
        world.CreateSeat("player");
        world.Seats[0].IdentityCard = world.CreateCard("hero", world.Seats[0].Hero);
        world.CreateCard("main", world.AreaOf(DeckType.MainSchemesArea));
        world.BringAreas(new AreaDeclarations([.. brought]));
        return world;
    }

    private sealed class Printed : ICardFacts
    {
        public CardKind Kind(string faceId) => faceId switch
        {
            "hero" => CardKind.Hero,
            "main" => CardKind.MainScheme,
            "side" => CardKind.EncounterSideScheme,
            _ => CardKind.Attachment,
        };

        public IReadOnlyList<string> Traits(string faceId) => [];

        public IReadOnlyDictionary<string, string> Attributes(string faceId) =>
            new Dictionary<string, string>();

        public long PrintedValue(string faceId, string attribute, int players, long fallback = 0) => fallback;
    }
}

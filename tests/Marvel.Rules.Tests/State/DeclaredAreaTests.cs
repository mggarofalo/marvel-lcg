using Marvel.Rules.Play;
using Marvel.Rules.State;
using Xunit;

namespace Marvel.Rules.Tests.State;

/// <summary>
/// A place setup data declares is found by its id, and the state digest spells
/// it by kind and id.
/// </summary>
/// <remarks>
/// The id's spelling, the zone grammar, which play area holds a shared area and
/// the order the area objects are made in are the engine's choices: the rules
/// define the places and are silent on their bookkeeping.
/// </remarks>
public sealed class DeclaredAreaTests
{
    private static readonly AreaDeclaration Deck = new("stone_deck", "stone deck", AreaKind.Deck, AreaScope.Shared)
    {
        Article = "the",
        DiscardPile = new DeclaredDiscardPile("stone_discard_pile", "stone discard pile", new DiscardReceives([CardKind.EncounterSideScheme]), "the"),
    };

    private static readonly AreaDeclaration Vault = new("the_vault", "The Vault", AreaKind.Pile, AreaScope.Shared);
    private static readonly AreaDeclaration Cellar = new("the_cellar", "The Cellar", AreaKind.Pile, AreaScope.Shared);
    private static readonly AreaDeclaration Spells = new("spell_deck", "spell deck", AreaKind.Deck, AreaScope.Identity);

    [Fact]
    public void AWorldBringsNoDeclaredAreaUnlessSetupGivesItOne()
    {
        var world = new World(new CardValueFacts(), players: 1);

        Assert.Empty(world.AreaDeclarations().All);
        Assert.Throws<InvalidOperationException>(() => world.DeclaredArea("the_vault"));
    }

    [Fact]
    public void AGameIsGivenItsDeclaredAreasOnce()
    {
        var world = Board();

        Assert.Throws<InvalidOperationException>(
            () => world.BringAreas(new AreaDeclarations([new BroughtArea(Vault)])));
    }

    [Theory]
    [InlineData("stone_deck", DeckType.DeclaredDeck)]
    [InlineData("stone_discard_pile", DeckType.DeclaredDiscardPile)]
    [InlineData("the_vault", DeckType.DeclaredPile)]
    public void ASharedDeclaredAreaSitsInTheVillainsPlayAreaAndItsCardsAreTheScenarios(string id, DeckType type)
    {
        var world = Board();

        var area = world.DeclaredArea(id);

        Assert.Equal(type, area.Type);
        Assert.Equal(id, area.DeclaredId);
        Assert.Equal(PlayArea.Villains, area.PlayArea);
        Assert.Equal(World.Scenario, area.CardOwner);
        Assert.Equal(-1, area.Host);
        Assert.Same(area, world.DeclaredArea(id));
    }

    [Fact]
    public void AnIdentityDeclaredAreaSitsInItsSeatsPlayAreaAndItsCardsAreThatPlayers()
    {
        var world = Board();

        var area = world.DeclaredArea("spell_deck");

        Assert.Equal(PlayArea.Of(1), area.PlayArea);
        Assert.Equal(1, area.CardOwner);
    }

    [Theory]
    [InlineData("stone_deck")]
    [InlineData("stone_discard_pile")]
    public void ADeckIsMadeWithItsDiscardPileDeckFirstWhicheverIsReachedFirst(string reached)
    {
        var world = Board();
        int made = world.Areas.Count;

        world.DeclaredArea(reached);

        Assert.Equal(made + 2, world.Areas.Count);
        Assert.Equal(made, world.DeclaredArea("stone_deck").Id);
        Assert.Equal(made + 1, world.DeclaredArea("stone_discard_pile").Id);
    }

    [Fact]
    public void AReadAnswersADeclaredAreaNotYetMadeAsTheSameEmptyPlaceAndMakesNothing()
    {
        var world = Board();
        int made = world.Areas.Count;

        using (world.BeginRead())
        {
            var vault = world.DeclaredArea("the_vault");

            Assert.Same(vault, world.DeclaredArea("the_vault"));
            Assert.NotSame(vault, world.DeclaredArea("the_cellar"));
            Assert.Equal(-1, vault.Id);
            Assert.Equal("the_vault", vault.DeclaredId);
            Assert.Empty(vault.Cards);
        }

        Assert.Equal(made, world.Areas.Count);
    }

    [Fact]
    public void AReadFindsADeclaredAreaTheWorldHasMade()
    {
        var world = Board();
        var vault = world.DeclaredArea("the_vault");

        using var read = world.BeginRead();

        Assert.Same(vault, world.DeclaredArea("the_vault"));
    }

    [Theory]
    [InlineData(DeckType.DeclaredDeck)]
    [InlineData(DeckType.DeclaredDiscardPile)]
    [InlineData(DeckType.DeclaredPile)]
    public void ADeclaredKindIsNeverMadeWithoutItsDeclaration(DeckType type)
    {
        var world = Board();

        Assert.Throws<ArgumentException>(() => world.CreateArea(type));
        Assert.Throws<ArgumentException>(() => world.AreaOf(type));
    }

    [Fact]
    public void AMadeDeclaredAreaIsStillNotFoundByItsKindAlone()
    {
        var world = Board();
        world.DeclaredArea("the_vault");
        world.DeclaredArea("the_cellar");

        Assert.Null(world.FindArea(DeckType.DeclaredPile));
        Assert.Throws<ArgumentException>(() => world.AreaOf(DeckType.DeclaredPile));
    }

    [Fact]
    public void AnIdentityAreaIsBroughtByASeatInTheGame()
    {
        var world = new World(new CardValueFacts(), players: 1);

        Assert.Throws<ArgumentException>(
            () => world.BringAreas(new AreaDeclarations([new BroughtArea(Spells, Seat: 1)])));
        Assert.Empty(world.AreaDeclarations().All);
    }

    [Fact]
    public void TheDigestSpellsADeclaredAreaByKindAndId()

    {
        var world = Board();
        var hand = world.Seats[0].Hand;
        var card = world.CreateCard("a", hand);

        World.MoveToTop(card, world.DeclaredArea("the_vault"));

        Assert.Contains(
            "\"card\":\"a\",\"zone\":\"DeclaredPile:the_vault\",\"owner\":0,\"index\":0,\"host\":-1,\"face_up\":true",
            Canonical(world), StringComparison.Ordinal);
    }

    [Fact]
    public void TheDigestTellsTwoDeclaredAreasOfOneKindApart()
    {
        var world = Board();
        var card = world.CreateCard("a", world.DeclaredArea("the_vault"));
        string inVault = Canonical(world);

        World.MoveToTop(card, world.DeclaredArea("the_cellar"));

        Assert.NotEqual(inVault, Canonical(world));
        Assert.Contains("\"zone\":\"DeclaredPile:the_cellar\"", Canonical(world), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("stone_deck", "DeclaredDeck:stone_deck", false)]
    [InlineData("stone_discard_pile", "DeclaredDiscardPile:stone_discard_pile", true)]
    [InlineData("the_vault", "DeclaredPile:the_vault", true)]
    public void ACardEnteringADeclaredAreaTakesTheFaceOfItsKindAndIsOutOfPlay(string id, string zone, bool faceUp)
    {
        var world = Board();
        var card = world.CreateCard("a", world.Seats[0].Hand);

        World.MoveToTop(card, world.DeclaredArea(id));

        Assert.Equal(faceUp, card.FaceUp);
        Assert.False(DeckTypes.IsInPlay(card.Area.Type));
        Assert.False(DeckTypes.GrantsTokenPool(card.Area.Type));
        Assert.Equal(!faceUp, DeckTypes.IsConcealedPile(card.Area.Type));
        Assert.Contains(
            "\"zone\":\"" + zone + "\",\"owner\":0,\"index\":0,\"host\":-1,\"face_up\":" + (faceUp ? "true" : "false"),
            Canonical(world), StringComparison.Ordinal);
    }

    [Fact]
    public void AnEmptyDeclaredAreaIsNotInTheDigest()
    {
        var world = Board();
        string before = Canonical(world);

        world.DeclaredArea("stone_deck");

        Assert.Equal(before, Canonical(world));
    }

    private static string Canonical(World world) => world.Digest().Canonical();

    private static World Board()
    {
        var world = new World(new CardValueFacts(), players: 2);
        for (int seat = 0; seat < 2; seat++)
        {
            var made = world.CreateSeat("p" + seat);
            made.IdentityCard = world.CreateCard("hero", made.Hero);
        }

        world.Abilities = new NoCardAbilities();
        world.BringAreas(new AreaDeclarations(
        [
            new BroughtArea(Deck), new BroughtArea(Vault), new BroughtArea(Cellar), new BroughtArea(Spells, Seat: 1),
        ]));
        return world;
    }
}

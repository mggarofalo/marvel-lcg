using Marvel.Rules.State;
using Xunit;
using static Marvel.View.Tests.VisibilityFixture;

namespace Marvel.View.Tests;

/// <summary>A game's declared places are described to every seat, with the printed name a client titles them by.</summary>
/// <remarks>The declaration is setup data and public; the descriptor's shape is the engine's choice.</remarks>
public sealed class DeclaredAreaProjectionTests
{
    private static readonly AreaDeclaration Stones = new("stone_deck", "stone deck", AreaKind.Deck, AreaScope.Shared)
    {
        Article = "the",
        DiscardPile = new DeclaredDiscardPile(
            "stone_discard_pile", "stone discard pile", new DiscardReceives([CardKind.Environment]), "the"),
    };

    private static readonly AreaDeclaration Vault = new("the_vault", "The Vault", AreaKind.Pile, AreaScope.Shared);
    private static readonly AreaDeclaration Spells = new("spell_deck", "spell deck", AreaKind.Deck, AreaScope.Identity);

    [Fact]
    public void AGameWithNoDeclarationDescribesNone()
    {
        var world = WorldProjection.For(
            Board(), null, [], new RestrictedVisibilityPolicy(0).Authorize(null, 2)).World;

        Assert.Empty(world.DeclaredAreas);
        Assert.All(world.Areas, area => Assert.Null(area.DeclaredId));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EverySeatIsToldEachDeclaredPlaceItsNameAndWhetherItExistsYet(bool permissive)
    {
        var board = Declaring();
        var vault = board.DeclaredArea("the_vault");
        var card = board.CreateCard("a", vault);
        var spells = board.DeclaredArea("spell_deck");
        ViewScope scope = permissive
            ? new PermissiveVisibilityPolicy().Authorize(null, board.Players)
            : new RestrictedVisibilityPolicy(0).Authorize(null, board.Players);

        var world = WorldProjection.For(board, null, [], scope).World;

        Assert.Equal(
        [
            new("stone_deck", "stone deck", "the", DeclaredAreaDescriptor.Deck, -1, null, "stone_discard_pile"),
            new("stone_discard_pile", "stone discard pile", "the", DeclaredAreaDescriptor.DiscardPile, -1, null, "stone_deck"),
            new("the_vault", "The Vault", null, DeclaredAreaDescriptor.Pile, -1, vault.Id, null),
            new DeclaredAreaDescriptor("spell_deck", "spell deck", null, DeclaredAreaDescriptor.Deck, 1, spells.Id, null),
        ], world.DeclaredAreas);
        var described = Assert.Single(world.Areas, area => area.Id == vault.Id);
        Assert.Equal(("DeclaredPile", "the_vault", -1), (described.Zone, described.DeclaredId, described.Owner));
        Assert.Equal(card.ObjectId, Assert.Single(described.Cards).Id);
        Assert.Equal("spell_deck", Assert.Single(world.Areas, area => area.Id == spells.Id).DeclaredId);
    }

    [Fact]
    public void ADeclaredPlaceIsTitledByItsPrintedName()
    {
        var board = Declaring();
        var vault = board.DeclaredArea("the_vault");
        var deck = board.DeclaredArea("stone_deck");
        board.CreateCard("a", vault);
        board.CreateCard("a", deck);

        var presented = BoardPresentation.From(WorldProjection.For(
            board, null, [], new PermissiveVisibilityPolicy().Authorize(null, board.Players)).World);

        Assert.Equal("THE VAULT", Assert.Single(presented.Areas, area => area.Id == vault.Id).Title);
        Assert.Equal("STONE DECK", Assert.Single(presented.Areas, area => area.Id == deck.Id).Title);
    }

    [Fact]
    public void ACardInADeclaredDeckIsConcealedAndOneInADeclaredPileIsReadable()
    {
        var board = Declaring();
        var hidden = board.CreateCard("a", board.DeclaredArea("stone_deck"));
        var open = board.CreateCard("a", board.DeclaredArea("the_vault"));

        var world = WorldProjection.For(
            board, null, [], new RestrictedVisibilityPolicy(0).Authorize(null, board.Players)).World;
        var cards = world.Areas.SelectMany(area => area.Cards).ToList();

        Assert.DoesNotContain(cards, card => card.Id == hidden.ObjectId && card.Face is not null);
        Assert.Contains(cards, card => card.Id == open.ObjectId && card.Face is not null);
    }

    private static World Declaring()
    {
        var board = Board();
        board.BringAreas(new AreaDeclarations(
            [new BroughtArea(Stones), new BroughtArea(Vault), new BroughtArea(Spells, Seat: 1)]));
        return board;
    }
}

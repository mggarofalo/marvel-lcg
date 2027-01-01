using Marvel.Rules.State;
using Xunit;

namespace Marvel.Rules.Tests.State;

/// <summary>The declared areas one game brings are addressed by ids that name one place each.</summary>
/// <remarks>The id's spelling is the engine's choice; it is part of the digest's zone grammar.</remarks>
public sealed class AreaDeclarationsTests
{
    private static readonly AreaDeclaration Deck = new("stone_deck", "stone deck", AreaKind.Deck, AreaScope.Shared)
    {
        DiscardPile = new DeclaredDiscardPile("stone_discard_pile", "stone discard pile", new DiscardReceives([CardKind.EncounterSideScheme])),
    };

    [Fact]
    public void ADeckAndItsDiscardPileAreFoundByTheirOwnIds()
    {
        var areas = new AreaDeclarations([new BroughtArea(Deck)]);

        Assert.Same(Deck, areas.Find("stone_deck")?.Declaration);
        Assert.Same(Deck, areas.Find("stone_discard_pile")?.Declaration);
        Assert.Null(areas.Find("stone"));
        Assert.Equal(DeckType.DeclaredDeck, Deck.TypeOf("stone_deck"));
        Assert.Equal(DeckType.DeclaredDiscardPile, Deck.TypeOf("stone_discard_pile"));
        Assert.Throws<ArgumentException>(() => Deck.TypeOf("stone"));
    }

    [Theory]
    [InlineData("Stone")]
    [InlineData("stone deck")]
    [InlineData("stone:deck")]
    [InlineData("stone/removed")]
    [InlineData("1stone")]
    [InlineData("_stone")]
    [InlineData("stone\n")]
    [InlineData("")]
    public void AnIdOutsideTheZoneGrammarIsRefused(string id)
    {
        var pile = new AreaDeclaration(id, "Stone", AreaKind.Pile, AreaScope.Shared);
        var deck = Deck with { DiscardPile = new DeclaredDiscardPile(id, "Stone", new DiscardReceives([CardKind.EncounterSideScheme])) };

        Assert.Throws<ArgumentException>(() => new AreaDeclarations([new BroughtArea(pile)]));
        Assert.Throws<ArgumentException>(() => new AreaDeclarations([new BroughtArea(deck)]));
    }

    [Theory]
    [InlineData("stone_deck")]
    [InlineData("stone_discard_pile")]
    public void AnIdNamesOnePlace(string repeated)
    {
        var pile = new AreaDeclaration(repeated, "Stone", AreaKind.Pile, AreaScope.Shared);

        Assert.Throws<ArgumentException>(() => new AreaDeclarations([new BroughtArea(Deck), new BroughtArea(pile)]));
    }

    [Fact]
    public void ADeckCannotBeItsOwnDiscardPile()
    {
        var deck = Deck with { DiscardPile = new DeclaredDiscardPile("stone_deck", "stone deck", new DiscardReceives([CardKind.EncounterSideScheme])) };

        Assert.Throws<ArgumentException>(() => new AreaDeclarations([new BroughtArea(deck)]));
    }

    [Fact]
    public void ASharedAreaHasNoSeatAndAnIdentityAreaHasOne()
    {
        var spells = new AreaDeclaration("spell_deck", "spell deck", AreaKind.Deck, AreaScope.Identity);

        Assert.Throws<ArgumentException>(() => new AreaDeclarations([new BroughtArea(Deck, Seat: 0)]));
        Assert.Throws<ArgumentException>(() => new AreaDeclarations([new BroughtArea(Deck, Seat: -2)]));
        Assert.Throws<ArgumentException>(() => new AreaDeclarations([new BroughtArea(Deck with { Id = null! })]));
        Assert.Throws<ArgumentException>(() => new AreaDeclarations([new BroughtArea(spells)]));
        Assert.Equal(PlayArea.Of(0), new AreaDeclarations([new BroughtArea(spells, Seat: 0)]).All[0].PlayArea);
    }

    [Fact]
    public void ADiscardPileStatesWhichCardsItReceives()
    {
        var deck = Deck with
        {
            DiscardPile = new DeclaredDiscardPile("stone_discard_pile", "stone discard pile", new DiscardReceives([])),
        };

        Assert.Throws<ArgumentException>(() => new AreaDeclarations([new BroughtArea(deck)]));
    }

    [Fact]
    public void AnIdentitysDiscardPileCannotAskForTheScenariosCards()
    {
        var spells = new AreaDeclaration("spell_deck", "spell deck", AreaKind.Deck, AreaScope.Identity)
        {
            DiscardPile = new DeclaredDiscardPile("spell_discard_pile", "spell discard pile",
                new DiscardReceives([CardKind.Event], ScenarioOwned: true)),
        };

        Assert.Throws<ArgumentException>(() => new AreaDeclarations([new BroughtArea(spells, Seat: 0)]));
    }

    [Fact]
    public void APileHasNoDiscardPile()
    {
        var pile = new AreaDeclaration("the_vault", "The Vault", AreaKind.Pile, AreaScope.Shared)
        {
            DiscardPile = new DeclaredDiscardPile("vault_discard_pile", "Vault discard pile", new DiscardReceives([CardKind.EncounterSideScheme])),
        };

        Assert.Throws<ArgumentException>(() => new AreaDeclarations([new BroughtArea(pile)]));
    }
}

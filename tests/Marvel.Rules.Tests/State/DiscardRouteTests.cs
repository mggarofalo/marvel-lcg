using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Rules.Tests.State;

/// <summary>A card in play reaches a discard pile by one route.</summary>
public sealed class DiscardRouteTests
{
    [Rule("rr:discard")]
    [Fact]
    public void AMoveFromPlayIntoADiscardPileIsRefusedUnlessItIsADiscard()
    {
        // "Discarding is the act of attempting to move a card from a
        // non-discard-pile play area to a discard pile." The refusal is the
        // engine's: it names no rule a game can break, only a route no game path takes.
        var (world, card, pile) = Board();
        string before = world.Digest().Canonical();

        var refused = Assert.Throws<InvalidOperationException>(() => World.MoveToTop(card, pile));

        Assert.Contains("only by being discarded", refused.Message, StringComparison.Ordinal);
        Assert.Equal(DeckType.SupportsArea, card.Area.Type);
        Assert.Equal(before, world.Digest().Canonical());
    }

    [Fact]
    public void ABottomPlacementFromPlayIntoADiscardPileIsRefusedToo()
    {
        var (_, card, pile) = Board();

        Assert.Throws<InvalidOperationException>(() => CardPlacement.MoveToBottom(card, pile));

        Assert.Equal(DeckType.SupportsArea, card.Area.Type);
    }

    [Rule("rr:discard.1")]
    [Fact]
    public void ADiscardMakesTheMove()
    {
        // "If a player card is discarded, it is placed faceup on top of the
        // owning player's discard pile."
        var (world, card, pile) = Board();
        var events = new List<GameEvent>();

        Discard.Card(world, card, "test", events);

        Assert.Same(pile, card.Area);
        Assert.Same(card, pile.Cards[^1]);
        Assert.Single(events.OfType<CardsMoved>());
    }

    [Fact]
    public void ArrangingABoardMayLayACardFromPlayIntoADiscardPile()
    {
        var (_, card, pile) = Board();

        CardPlacement.Arrange(card, pile);

        Assert.Same(pile, card.Area);
    }

    [Theory]
    [InlineData(DeckType.HandsArea)]
    [InlineData(DeckType.PlayerDeck)]
    [InlineData(DeckType.AsideDeck)]
    public void AMoveFromPlayToAnotherOutOfPlayAreaIsNotADiscard(DeckType type)
    {
        var (world, card, _) = Board();
        var destination = type == DeckType.AsideDeck
            ? world.CreateArea(type, 0, PlayArea.Of(0))
            : world.AreaOf(type, PlayArea.Of(0), cardOwner: 0);

        World.MoveToTop(card, destination);

        Assert.Same(destination, card.Area);
    }

    [Fact]
    public void AMoveFromOutOfPlayIntoADiscardPileIsNotRefused()
    {
        var (world, card, pile) = Board();
        World.MoveToTop(card, world.AreaOf(DeckType.HandsArea, PlayArea.Of(0), cardOwner: 0));

        World.MoveToTop(card, pile);

        Assert.Same(pile, card.Area);
    }

    [Theory]
    [InlineData(DeckType.DiscardPile, true)]
    [InlineData(DeckType.AdditionalDiscardPile, true)]
    [InlineData(DeckType.EncounterDiscardPile, true)]
    [InlineData(DeckType.SideSchemeDiscardPile, true)]
    [InlineData(DeckType.DeclaredDiscardPile, true)]
    [InlineData(DeckType.DeclaredPile, false)]
    [InlineData(DeckType.RemovedArea, false)]
    [InlineData(DeckType.VictoryDisplay, false)]
    [InlineData(DeckType.BeneathCardsPile, false)]
    [InlineData(DeckType.PlayerDeck, false)]
    [InlineData(DeckType.HandsArea, false)]
    public void TheDiscardPileKindsAreTheOnesTheEngineGivesADeck(DeckType type, bool expected) =>
        Assert.Equal(expected, DeckTypes.IsDiscardPile(type));

    private static (World World, Card Card, Area Pile) Board()
    {
        var world = new World(new Printed(), 1, 5489);
        var seat = world.CreateSeat("Strange");
        seat.IdentityCard = world.CreateCard("09001b,09001a", seat.Hero);
        var play = world.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0);
        var card = world.CreateCard("09032", play);
        // A deck with a card in it, so a discard does not reset the deck from the pile.
        world.CreateCard("09033", world.AreaOf(DeckType.PlayerDeck, PlayArea.Of(0), cardOwner: 0));
        return (world, card, world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0));
    }

    private sealed class Printed : ICardFacts
    {
        public CardKind Kind(string faceId) => faceId == "09001b" ? CardKind.AlterEgo : CardKind.Support;
        public IReadOnlyList<string> Traits(string faceId) => [];
        public IReadOnlyDictionary<string, string> Attributes(string faceId) =>
            new Dictionary<string, string>();
        public long PrintedValue(string faceId, string attribute, int players, long fallback = 0) => fallback;
    }
}

using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

// The general game-area primitives of pack:mc11:areas, on actual Kang faces but
// outside any Kang procedure. [Rule] cites only Rules Reference ids, so the pack
// rule is quoted in each test instead.
public sealed class GameAreaSetupTests : CoreCardTestBase
{
    [Fact]
    public void CreatingAGameAreaMovesOnlyThatPlayerAndPlacesTheSchemeInFrontOfThem()
    {
        // pack:mc11:areas: "create your own game area and place this scheme in it.
        // To do this, place your stage 3A on the table directly in front of your play area."
        var world = new World(Cards, 2, 42);
        var shared = Assert.Single(world.GameAreas);
        var scheme = world.CreateCard("11009a,11009b", world.AreaOf(DeckType.AsideDeck));
        var events = new List<GameEvent>();

        GameAreaSetup.Create(world, 1, scheme, "11009a", events);

        var own = world.GameAreaOf(PlayArea.Of(1));
        Assert.NotNull(own);
        Assert.NotSame(shared, own);
        Assert.Equal(2, world.GameAreas.Count);
        Assert.Same(shared, world.GameAreaOf(PlayArea.Of(0)));
        Assert.Same(world.AreaOf(DeckType.MainSchemesArea, PlayArea.Of(1)), scheme.Area);
        Assert.Same(own, Places.GameAreaOf(world, scheme));
        Assert.Equal("11009a", scheme.FaceId);
        var joined = Assert.IsType<PlayAreaJoined>(events[0]);
        Assert.Equal(1, joined.PlayArea);
        Assert.Equal(own!.Id, joined.GameArea);
        var moved = Assert.IsType<CardsMoved>(events[1]);
        Assert.Equal([scheme.ObjectId], moved.Cards.Select(landing => landing.Card));
        Assert.Equal("11009a", moved.Trigger);
        Assert.Equal(2, events.Count);
    }

    [Theory]
    [InlineData("11009a,11009b", DeckType.MainSchemesArea)]
    [InlineData("01098", DeckType.AsideDeck)]
    public void CreatingAGameAreaRefusesAnythingButAnOutOfPlayMainScheme(string face, DeckType where)
    {
        // pack:mc11:areas places "this scheme", the stage 3A being revealed; a card
        // in play or of another kind has no placement the rule gives, so it raises.
        var world = new World(Cards, 2, 42);
        var card = world.CreateCard(face, world.AreaOf(where));
        var events = new List<GameEvent>();

        Assert.Throws<RulesNotImplementedException>(() => GameAreaSetup.Create(world, 0, card, "test", events));

        Assert.Single(world.GameAreas);
        Assert.Same(world.AreaOf(where), card.Area);
        Assert.Empty(events);
    }

    [Fact]
    [Rule("rr:toughness.1")]
    public void AnAddedVillainEntersPlayInThePlayersOwnGameArea()
    {
        // pack:mc11:areas: "adding the specified version of Kang (II) to your game area".
        var world = new World(Cards, 2, 42);
        GameAreaSetup.Create(world, 1, world.CreateCard("11009a,11009b", world.AreaOf(DeckType.AsideDeck)), "11009a", []);
        var villain = world.CreateCard("11002", world.AreaOf(DeckType.AsideDeck));
        var events = new List<GameEvent>();

        GameAreaSetup.AddVillain(world, 1, villain, "11009a", events);

        Assert.Same(world.AreaOf(DeckType.VillainArea, PlayArea.Of(1)), villain.Area);
        Assert.Same(world.GameAreaOf(PlayArea.Of(1)), Places.GameAreaOf(world, villain));
        Assert.NotSame(world.GameAreaOf(PlayArea.Of(0)), Places.GameAreaOf(world, villain));
        // rr:toughness.1: "after this character enters play, give it a tough status card."
        Assert.True(Statuses.Has(world, villain, Statuses.Tough));
        var moved = Assert.IsType<CardsMoved>(events[0]);
        Assert.Equal("Put_Into_Play", moved.Verb);
    }

    [Theory]
    [InlineData("01101", DeckType.AsideDeck)]
    [InlineData("11002", DeckType.VillainArea)]
    public void OnlyAnOutOfPlayVillainIsAddedToAGameArea(string face, DeckType where)
    {
        // pack:mc11:areas adds "the specified version of Kang (II)"; no rule says where
        // another kind, or a villain already in play, would go.
        var world = new World(Cards, 2, 42);
        var card = world.CreateCard(face, world.AreaOf(where));
        var events = new List<GameEvent>();

        Assert.Throws<RulesNotImplementedException>(() => GameAreaSetup.AddVillain(world, 0, card, "test", events));

        Assert.Same(world.AreaOf(where), card.Area);
        Assert.Empty(events);
    }
}

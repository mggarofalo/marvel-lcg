using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>Every <c>moveCard</c> source with every destination: each pair runs or is refused at load.</summary>
public sealed class MoveCardCompositionTests
{
    private const string Mover = "09013";

    private static readonly string[] Sources =
    [
        "\"card\":\"this\"",
        "\"card\":{\"topOf\":\"yourDeck\"}",
        "\"card\":{\"topOf\":\"encounterDeck\"}",
        "\"cards\":{\"atRandom\":{\"player\":\"you\",\"count\":1}}",
    ];

    private static readonly (string To, string? Position, DeckType Area)[] Destinations =
    [
        ("removedFromGame", null, DeckType.RemovedArea),
        ("yourHand", null, DeckType.HandsArea),
        ("ownerHand", null, DeckType.HandsArea),
        ("ownerDiscardPile", null, DeckType.DiscardPile),
        ("yourDeck", "top", DeckType.PlayerDeck),
        ("yourDeck", "bottom", DeckType.PlayerDeck),
        ("yourDeck", "shuffled", DeckType.PlayerDeck),
        ("ownerDeck", "shuffled", DeckType.PlayerDeck),
        ("encounterDeck", "shuffled", DeckType.EncounterDeck),
    ];

    // The pairs refused when the book loads, each by a rule the lowering cites or a choice it states.
    private static readonly Dictionary<(int Source, string To, string? Position), string> Refused = new()
    {
        // rr:ownership-and-control: the scenario owns each encounter card.
        [(2, "yourHand", null)] = "an encounter card moves only out of the game or into the encounter deck",
        [(2, "ownerHand", null)] = "an encounter card moves only out of the game or into the encounter deck",
        [(2, "ownerDiscardPile", null)] = "an encounter card moves only out of the game or into the encounter deck",
        [(2, "yourDeck", "top")] = "an encounter card moves only out of the game or into the encounter deck",
        [(2, "yourDeck", "bottom")] = "an encounter card moves only out of the game or into the encounter deck",
        [(2, "yourDeck", "shuffled")] = "an encounter card moves only out of the game or into the encounter deck",
        [(2, "ownerDeck", "shuffled")] = "an encounter card moves only out of the game or into the encounter deck",
        // rr:move.1: a card cannot move to its current placement.
        [(1, "yourDeck", "top")] = "the top card of your deck cannot move to the top of your deck",
        [(3, "yourHand", null)] = "a random hand card does not move into a hand",
        [(3, "ownerHand", null)] = "a random hand card does not move into a hand",
    };

    [Rule("rr:move")]
    [Rule("rr:move.1")]
    [Rule("rr:ownership-and-control")]
    [Fact]
    public void EverySourceAndDestinationRunsOrIsRefusedWhenTheBookLoads()
    {
        // rr:move: "Some abilities allow players to move game elements, such as cards".
        int ran = 0;
        for (int source = 0; source < Sources.Length; source++)
        {
            foreach (var (to, position, area) in Destinations)
            {
                if (Refused.TryGetValue((source, to, position), out var reason))
                {
                    var error = Assert.Throws<AbilityException>(() => Runner(Sources[source], to, position));
                    Assert.Contains(reason, error.Message, StringComparison.Ordinal);
                    continue;
                }
                var (world, mover, moved) = Board(Runner(Sources[source], to, position), source);
                Execute(world, mover);
                Assert.True(area == moved.Area.Type, $"{Sources[source]} to {to} {position}: {moved.Area.Type}");
                ran++;
            }
        }
        Assert.Equal(Sources.Length * Destinations.Length - Refused.Count, ran);
    }

    [Rule("rr:removed-from-the-game")]
    [Rule("rr:encounter-deck.1")]
    [Fact]
    public void TheTopOfTheEncounterDeckIsRemovedFromTheGameAndAnEmptiedDeckResets()
    {
        // rr:encounter-deck.1: "If the encounter deck is empty, the encounter discard pile is
        // immediately shuffled to create a new encounter deck."
        var runner = Runner("\"card\":{\"topOf\":\"encounterDeck\"}", "removedFromGame", null);
        var (world, mover, top) = Board(runner, source: 2);
        var deck = world.AreaOf(DeckType.EncounterDeck);
        var pile = world.AreaOf(DeckType.EncounterDiscardPile);
        while (deck.Cards.Count > 1) World.MoveToTop(deck.Cards[0], pile);
        var discarded = pile.Cards.ToList();

        Execute(world, mover);

        Assert.Equal(DeckType.RemovedArea, top.Area.Type);
        Assert.All(discarded, card => Assert.Same(deck, card.Area));
        Assert.Empty(pile.Cards);
    }

    [Rule("rr:ownership-and-control")]
    [Fact]
    public void ARandomHandCardGoesToItsOwnersDiscardPileDrawnFromTheSeededStream()
    {
        // rr:ownership-and-control: "A card's owner is the player whose deck contained the card at
        // the start of setup." The card is the stream's one Choice over the hand.
        var runner = Runner("\"cards\":{\"atRandom\":{\"player\":\"you\",\"count\":1}}", "ownerDiscardPile", null);
        var (world, mover, _) = Board(runner, source: 3);
        var hand = world.Seats[0].Hand;
        foreach (string face in new[] { "01003", "01004", "01006", "01011" }) world.CreateCard(face, hand);
        var cards = hand.Cards.ToList();
        var before = world.Random.Generator.GetState();
        var expected = world.Random.Choice(cards);
        world.Random.Generator.SetState(before);

        Execute(world, mover);

        Assert.Equal([expected], cards.Where(card => card.Area.Type == DeckType.DiscardPile));
        Assert.Same(world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0), expected.Area);
        Assert.Equal(cards.Count - 1, hand.Cards.Count);
    }

    [Rule("rr:player-deck.1")]
    [Fact]
    public void TheTopOfYourDeckGoesToYourHandAndAnEmptiedDeckResets()
    {
        // rr:player-deck.1: "If a player deck empties, the player shuffles their discard pile to
        // make a new deck. That player immediately deals themself one facedown encounter card."
        var runner = Runner("\"card\":{\"topOf\":\"yourDeck\"}", "yourHand", null);
        var (world, mover, top) = Board(runner, source: 1);
        var deck = world.Seats[0].Deck;
        var pile = world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0);
        while (deck.Cards.Count > 1) World.MoveToTop(deck.Cards[0], pile);

        Execute(world, mover);

        Assert.Same(world.Seats[0].Hand, top.Area);
        Assert.Empty(pile.Cards);
        Assert.Equal(11, deck.Cards.Count);
        Assert.Single(world.AreaOf(DeckType.DealtEncounterCardsDeck, PlayArea.Of(0)).Cards);
    }

    private static AbilityRunner Runner(string source, string to, string? position)
    {
        string at = position is null ? "" : ",\"position\":\"" + position + "\"";
        return new(AbilityCatalog.Parse("{\"cards\":[{\"card\":\"" + Mover + "\",\"abilities\":[{"
            + "\"trigger\":{\"event\":\"WhenActionTriggered\",\"timing\":\"Action\",\"subject\":\"this\"},"
            + "\"effect\":{\"moveCard\":{" + source + ",\"to\":\"" + to + "\"" + at + "}}}]}]}"));
    }

    // The card the source takes: the mover itself, your deck's top, the encounter deck's top,
    // or the one card in your hand.
    private static (World World, Card Mover, Card Moved) Board(AbilityRunner runner, int source)
    {
        var world = ThorActualFixture.Board("06001a");
        world.Abilities = runner;
        var mover = world.CreateCard(Mover, world.CreateArea(DeckType.AlliesArea, cardOwner: 0, playArea: PlayArea.Of(0)));
        var encounter = world.CreateCard("01101", world.AreaOf(DeckType.EncounterDeck));
        var held = world.CreateCard("01003", world.Seats[0].Hand);
        var moved = source switch
        {
            0 => mover,
            1 => world.Seats[0].Deck.Cards[^1],
            2 => encounter,
            _ => held,
        };
        return (world, mover, moved);
    }

    private static void Execute(World world, Card mover)
    {
        var runner = (AbilityRunner)world.Abilities;
        var action = Assert.Single(runner.Actions(world, 0), item => item.Card == mover.ObjectId);
        runner.ExecuteAction(world, new PlayerAction(action, [], []));
        Sequence.Finish(world, world.Facts, runner, []);
    }
}

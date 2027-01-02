using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>Every card source with every action that takes cards: each pair runs or is refused at load.</summary>
/// <remarks>
/// <c>moveCard</c> to each destination, <c>discard</c> and <c>reveal</c> take their
/// cards through one take. A pair runs with no code of its own, or the book refuses
/// it when it loads, citing a rule or saying the refusal is ours.
/// </remarks>
public sealed class MoveCardCompositionTests
{
    private const string Mover = "09013";

    private const int This = 0, YourDeck = 1, Encounter = 2, Declared = 3, Villain = 4, Random = 5;

    // The card each source names, as a moveCard field; discard and reveal take the selection alone.
    private static readonly (string Field, string Selection)[] Sources =
    [
        ("card", "\"this\""),
        ("card", "{\"topOf\":\"yourDeck\"}"),
        ("card", "{\"topOf\":\"encounterDeck\"}"),
        ("card", "{\"topOf\":{\"area\":\"experimental_weapons_deck\"}}"),
        ("card", "{\"topOf\":{\"villainDeckOf\":\"theVillain\"}}"),
        ("cards", "{\"atRandom\":{\"player\":\"you\",\"count\":1}}"),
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
        // A destination on another card names its host: here the mover's hero.
        (Beneath, null, DeckType.BeneathCardsPile),
        (AttachedTo, null, DeckType.UpgradesArea),
    ];

    private const string Beneath = "{\"beneath\":\"you\"}", AttachedTo = "{\"attachedTo\":\"you\"}";

    private const string EncounterOnly = "an encounter card does not move into a player's hand, deck or discard pile";

    private const string OwnersOnly = "a card from a declared area does not move into your hand or deck; its owner's are named instead";

    // rr:ownership-and-control: "The scenario is considered to be the owner of the encounter deck and
    // each encounter card." Who owns the top card of a declared deck is not known when the book
    // loads, so a move of it to its owner's hand, deck or discard pile loads, and raises when the
    // card turns out to be the scenario's.
    private static readonly HashSet<(int Source, string To, string? Position)> UnownedMoves =
    [
        (Declared, "ownerHand", null), (Declared, "ownerDiscardPile", null), (Declared, "ownerDeck", "shuffled"),
    ];

    // The moves refused when the book loads, each by a rule the lowering cites or a choice it states.
    private static readonly Dictionary<(int Source, string To, string? Position), string> RefusedMoves = new()
    {
        // rr:ownership-and-control: the scenario owns each encounter card, in any of its decks.
        [(Encounter, "yourHand", null)] = EncounterOnly,
        [(Encounter, "ownerHand", null)] = EncounterOnly,
        [(Encounter, "ownerDiscardPile", null)] = EncounterOnly,
        [(Encounter, "yourDeck", "top")] = EncounterOnly,
        [(Encounter, "yourDeck", "bottom")] = EncounterOnly,
        [(Encounter, "yourDeck", "shuffled")] = EncounterOnly,
        [(Encounter, "ownerDeck", "shuffled")] = EncounterOnly,
        // Our choice: a declared area may hold any player's cards, so a card from one goes to its owner's.
        [(Declared, "yourHand", null)] = OwnersOnly,
        [(Declared, "yourDeck", "top")] = OwnersOnly,
        [(Declared, "yourDeck", "bottom")] = OwnersOnly,
        [(Declared, "yourDeck", "shuffled")] = OwnersOnly,
        [(Villain, "yourHand", null)] = EncounterOnly,
        [(Villain, "ownerHand", null)] = EncounterOnly,
        [(Villain, "ownerDiscardPile", null)] = EncounterOnly,
        [(Villain, "yourDeck", "top")] = EncounterOnly,
        [(Villain, "yourDeck", "bottom")] = EncounterOnly,
        [(Villain, "yourDeck", "shuffled")] = EncounterOnly,
        [(Villain, "ownerDeck", "shuffled")] = EncounterOnly,
        // Our choice: which encounter deck a villain's own card shuffles into is not stated.
        [(Villain, "encounterDeck", "shuffled")] = "a card from a villain's own deck moves only out of the game",
        // rr:move.1: a card cannot move to its current placement.
        [(YourDeck, "yourDeck", "top")] = "the top card of your deck cannot move to the top of your deck",
        [(Random, "yourHand", null)] = "a random hand card does not move into a hand",
        [(Random, "ownerHand", null)] = "a random hand card does not move into a hand",
    };

    private static readonly Dictionary<int, string> RefusedDiscards = new()
    {
        // rr:encounter-deck.2: an encounter deck resets after the discard, not as the card is taken.
        [Encounter] = "a discard does not take an encounter deck's top, which resets after the discard",
        [Villain] = "a discard does not take an encounter deck's top, which resets after the discard",
        // Our choice: pack:mc10:experimental-weapons-deck does not say where such a discard goes.
        [Declared] = "a discard does not take a declared deck's top",
    };

    private static readonly Dictionary<int, string> RefusedReveals = new()
    {
        // rr:reveal.step.4: the reveal procedure is for an encounter card.
        [YourDeck] = "a reveal takes the top of an encounter, villain or declared deck",
        // Our reading: a hand holds no encounter card.
        [Random] = "a reveal takes an encounter card, and a hand holds none",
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
                string effect = Move(source, to, position);
                if (RefusedMoves.TryGetValue((source, to, position), out var reason))
                {
                    AssertRefused(effect, reason);
                    continue;
                }
                var (world, mover, moved) = Board(Runner(effect), source);
                if (UnownedMoves.Contains((source, to, position)))
                {
                    Assert.Throws<RulesNotImplementedException>(() => Execute(world, mover));
                    Assert.Equal(DeckType.DeclaredDeck, moved.Area.Type);
                    continue;
                }
                Execute(world, mover);
                Assert.True(area == moved.Area.Type, $"{Sources[source].Selection} to {to} {position}: {moved.Area.Type}");
                ran++;
            }
        }
        Assert.Equal(Sources.Length * Destinations.Length - RefusedMoves.Count - UnownedMoves.Count, ran);
    }

    [Rule("rr:discard.1")]
    [Rule("rr:encounter-deck.2")]
    [Fact]
    public void EverySourceIsDiscardedOrRefusedWhenTheBookLoads()
    {
        // rr:discard.1: "If a player card is discarded, it is placed faceup on top of the owning
        // player's discard pile."
        int ran = 0;
        for (int source = 0; source < Sources.Length; source++)
        {
            string effect = "{\"discard\":" + Sources[source].Selection + "}";
            if (RefusedDiscards.TryGetValue(source, out var reason))
            {
                AssertRefused(effect, reason);
                continue;
            }
            var (world, mover, discarded) = Board(Runner(effect), source);
            Execute(world, mover);
            Assert.Same(world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0), discarded.Area);
            Assert.True(discarded.FaceUp);
            ran++;
        }
        Assert.Equal(Sources.Length - RefusedDiscards.Count, ran);
    }

    [Rule("rr:reveal.step.4")]
    [Rule("rr:reveal.3")]
    [Fact]
    public void EveryHiddenSourceIsRevealedOrRefusedWhenTheBookLoads()
    {
        // rr:reveal.step.4: "If a player is instructed by card text to reveal an encounter card from
        // the encounter deck or any other game area, this same resolution procedure applies."
        // rr:reveal.3: a minion "enters play in the play area of the player revealing it".
        int ran = 0;
        for (int source = YourDeck; source < Sources.Length; source++)
        {
            string effect = "{\"reveal\":" + Sources[source].Selection + "}";
            if (RefusedReveals.TryGetValue(source, out var reason))
            {
                AssertRefused(effect, reason);
                continue;
            }
            // Thor's alter ego has no response to a minion entering play.
            var (world, mover, revealed) = Board(Runner(effect, shipped: true), source, face: "06001b");
            Execute(world, mover);
            Assert.Same(world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)), revealed.Area);
            ran++;
        }
        Assert.Equal(Sources.Length - 1 - RefusedReveals.Count, ran);
    }

    [Rule("rr:player-deck.1")]
    [Fact]
    public void TheTopOfYourDeckIsDiscardedAndAnEmptiedDeckResets()
    {
        // rr:player-deck.1: "If a player deck empties, the player shuffles their discard pile to
        // make a new deck. That player immediately deals themself one facedown encounter card."
        var (world, mover, top) = Board(Runner("{\"discard\":{\"topOf\":\"yourDeck\"}}"), YourDeck);
        var deck = world.Seats[0].Deck;
        var pile = world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0);
        while (deck.Cards.Count > 1) World.MoveToTop(deck.Cards[0], pile);

        Execute(world, mover);

        Assert.Same(deck, top.Area);
        Assert.Empty(pile.Cards);
        Assert.Equal(12, deck.Cards.Count);
        Assert.Single(world.AreaOf(DeckType.DealtEncounterCardsDeck, PlayArea.Of(0)).Cards);
    }

    [Rule("rr:removed-from-the-game")]
    [Rule("rr:encounter-deck.1")]
    [Fact]
    public void TheTopOfTheEncounterDeckIsRemovedFromTheGameAndAnEmptiedDeckResets()
    {
        // rr:encounter-deck.1: "If the encounter deck is empty, the encounter discard pile is
        // immediately shuffled to create a new encounter deck."
        var (world, mover, top) = Board(Runner(Move(Encounter, "removedFromGame", null)), Encounter);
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
        var (world, mover, _) = Board(Runner(Move(Random, "ownerDiscardPile", null)), Random);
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
        var (world, mover, top) = Board(Runner(Move(YourDeck, "yourHand", null)), YourDeck);
        var deck = world.Seats[0].Deck;
        var pile = world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0);
        while (deck.Cards.Count > 1) World.MoveToTop(deck.Cards[0], pile);

        Execute(world, mover);

        Assert.Same(world.Seats[0].Hand, top.Area);
        Assert.Empty(pile.Cards);
        Assert.Equal(11, deck.Cards.Count);
        Assert.Single(world.AreaOf(DeckType.DealtEncounterCardsDeck, PlayArea.Of(0)).Cards);
    }

    [Fact]
    public void AnEmptySideSchemeDeckIsResetBeforeItsTopIsMoved()
    {
        // pack:mc10:side-scheme-deck: "If the side-scheme deck is ever empty, shuffle the
        // side-scheme discard pile into the side-scheme deck."
        var effect = "{\"moveCard\":{\"card\":{\"topOf\":{\"area\":\"side_scheme_deck\"}},\"to\":\"removedFromGame\"}}";
        var (world, mover, _) = Board(Runner(effect), Declared);
        var deck = world.DeclaredArea("side_scheme_deck");
        var scheme = world.CreateCard(AuthoredCards.BombScare, world.DeclaredArea("side_scheme_discard_pile"));

        Execute(world, mover);

        Assert.Equal(DeckType.RemovedArea, scheme.Area.Type);
        Assert.Empty(deck.Cards);
    }

    [Fact]
    public void AnEmptyDeclaredDeckOffersNoMove()
    {
        var (world, mover, top) = Board(Runner(Move(Declared, "removedFromGame", null)), Declared);
        World.MoveToTop(top, world.AreaOf(DeckType.AsideDeck));

        var runner = (AbilityRunner)world.Abilities;
        Assert.DoesNotContain(runner.Actions(world, 0), item => item.Card == mover.ObjectId);
    }

    [Rule("rr:move.2")]
    [Fact]
    public void ACardIsNotOfferedAMoveBeneathOrOntoItself()
    {
        // rr:move.2: "If there is no valid source or destination for a move, the move cannot be made."
        foreach (string to in new[] { "{\"beneath\":\"this\"}", "{\"attachedTo\":\"this\"}" })
        {
            var (world, mover, _) = Board(Runner("{\"moveCard\":{\"card\":\"this\",\"to\":" + to + "}}"), This);

            var runner = (AbilityRunner)world.Abilities;
            Assert.DoesNotContain(runner.Actions(world, 0), item => item.Card == mover.ObjectId);
        }
    }

    [Rule("rr:in-play-and-out-of-play.10")]
    [Fact]
    public void AnAllyMovedOntoItsHeroLeavesPlayFacedown()
    {
        // rr:in-play-and-out-of-play.10: "Facedown cards attached to in-play cards are out of play."
        foreach (string to in new[] { Beneath, AttachedTo })
        {
            var (world, mover, _) = Board(Runner(Move(This, to, null)), This);
            var upgrade = world.CreateCard("01003", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), mover.ObjectId, 0));

            Execute(world, mover);

            Assert.False(mover.FaceUp);
            Assert.Equal(world.Seats[0].IdentityCard!.ObjectId, mover.Area.Host);
            Assert.Equal(DeckType.DiscardPile, upgrade.Area.Type);
        }
    }

    private static string Move(int source, string to, string? position)
    {
        string at = position is null ? "" : ",\"position\":\"" + position + "\"";
        var (field, selection) = Sources[source];
        string destination = to.StartsWith('{') ? to : "\"" + to + "\"";
        return "{\"moveCard\":{\"" + field + "\":" + selection + ",\"to\":" + destination + at + "}}";
    }

    private static void AssertRefused(string effect, string reason)
    {
        var error = Assert.Throws<AbilityException>(() => Runner(effect));
        Assert.Contains(reason, error.Message, StringComparison.Ordinal);
    }

    // A revealed card resolves its own abilities, so a reveal runs beside the shipped book.
    private static AbilityRunner Runner(string effect, bool shipped = false)
    {
        var local = AbilityCatalog.Parse("{\"cards\":[{\"card\":\"" + Mover + "\",\"abilities\":[{"
            + "\"trigger\":{\"event\":\"WhenActionTriggered\",\"timing\":\"Action\",\"subject\":\"this\"},"
            + "\"effect\":" + effect + "}]}]}");
        if (!shipped) return new(ShippedAreas.Lower(local));
        var book = AuthoredCards.Book;
        return new(ShippedAreas.Lower(new AbilityBook([.. book.Abilities, .. local.Abilities],
            book.Authored.Concat(local.Authored).ToHashSet(StringComparer.Ordinal), book.AttachTo) { Macros = book.Macros }));
    }

    // The card the source takes: the mover itself, your deck's top, the top of the encounter
    // deck, of the Experimental Weapons deck or of the villain's own deck, or the one card in
    // your hand. A villain's own deck needs a scenario of villain decks (pack:mc03:additional-setup).
    private static (World World, Card Mover, Card Moved) Board(AbilityRunner runner, int source, string face = "06001a")
    {
        var world = ThorActualFixture.Board(face, villain: source == Villain ? "07002" : "01094");
        world.Abilities = runner;
        ShippedAreas.Bring(world);
        var mover = world.CreateCard(Mover, world.CreateArea(DeckType.AlliesArea, cardOwner: 0, playArea: PlayArea.Of(0)));
        var encounter = world.CreateCard("01101", world.AreaOf(DeckType.EncounterDeck));
        var weapon = world.CreateCard("01101", world.DeclaredArea("experimental_weapons_deck"));
        var held = world.CreateCard("01003", world.Seats[0].Hand);
        if (source == Villain) BindVillainDecks(world);
        var moved = source switch
        {
            This => mover,
            YourDeck => world.Seats[0].Deck.Cards[^1],
            Encounter or Villain => encounter,
            Declared => weapon,
            _ => held,
        };
        return (world, mover, moved);
    }

    // Wrecker's deck is the board's encounter deck; Thunderball has a deck of his own.
    private static void BindVillainDecks(World world)
    {
        var wrecker = Assert.Single(world.AreaOf(DeckType.VillainArea).Cards);
        var deck = world.AreaOf(DeckType.EncounterDeck);
        var active = new EncounterDeckGroup(wrecker, world.CreateCard("07004", world.AreaOf(DeckType.SideSchemesArea)),
            deck, world.AreaOf(DeckType.EncounterDiscardPile), [.. deck.Cards]);
        var other = world.CreateArea(DeckType.EncounterDeck);
        var thunderball = new EncounterDeckGroup(world.CreateCard("07017", world.AreaOf(DeckType.VillainArea)),
            world.CreateCard("07019", world.AreaOf(DeckType.SideSchemesArea)), other,
            world.CreateArea(DeckType.EncounterDiscardPile), [world.CreateCard("07037", other)]);
        world.BindEncounterTopology(new EncounterTopology(world, [active, thunderball], wrecker));
    }

    private static void Execute(World world, Card mover)
    {
        var runner = (AbilityRunner)world.Abilities;
        var action = Assert.Single(runner.Actions(world, 0), item => item.Card == mover.ObjectId);
        runner.ExecuteAction(world, new PlayerAction(action, [], []));
        Sequence.Finish(world, world.Facts, runner, []);
    }
}

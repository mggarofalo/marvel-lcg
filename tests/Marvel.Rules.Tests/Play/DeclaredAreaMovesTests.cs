using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Rules.Tests.Play;

/// <summary>What happens to a card at a place setup data declares, on declarations no product ships.</summary>
/// <remarks>
/// The declarations here are synthetic. Each behaviour is decided by a
/// declaration's facts; the event verbs are the engine's choice.
/// </remarks>
public sealed class DeclaredAreaMovesTests
{
    private static readonly AreaDeclaration Schemes = new("scheme_deck", "scheme deck", AreaKind.Deck, AreaScope.Shared)
    {
        DiscardPile = new DeclaredDiscardPile("scheme_discard_pile", "scheme discard pile",
            new DiscardReceives([CardKind.EncounterSideScheme], ScenarioOwned: true)),
    };

    private static readonly AreaDeclaration Weapons = new("weapon_deck", "weapon deck", AreaKind.Deck, AreaScope.Shared);
    private static readonly AreaDeclaration Vault = new("the_vault", "The Vault", AreaKind.Pile, AreaScope.Shared);

    private static readonly AreaDeclaration Spells = new("spell_deck", "spell deck", AreaKind.Deck, AreaScope.Identity)
    {
        DiscardPile = new DeclaredDiscardPile("spell_discard_pile", "spell discard pile", new DiscardReceives([], Set: "spells")),
    };

    [Fact]
    [Rule("rr:leaves-play.1")]
    public void ACardEnteringFromPlayLeavesPlayWithNoMemoryOfItsState()
    {
        // "When a card leaves play, there is no memory of its previous state."
        var world = Board();
        var ally = world.CreateCard("ally", Allies(world));
        ally.Exhaust();
        int incarnation = ally.Incarnation;
        var events = new List<GameEvent>();

        DeclaredAreaMoves.Enter(world, ally, "the_vault", "text", "Place", events);

        Assert.Equal([ally], world.DeclaredArea("the_vault").Cards);
        Assert.True(ally.Ready);
        Assert.True(ally.FaceUp);
        Assert.Equal(0, ally.Owner);
        Assert.Equal(incarnation, ally.Incarnation);
        var moved = Assert.Single(events.OfType<CardsMoved>());
        Assert.Equal("AlliesArea", moved.From.Zone);
        Assert.Equal("DeclaredPile", moved.To.Zone);
        Assert.Equal(Places.Reference(world.DeclaredArea("the_vault")), moved.To);
        Assert.Equal("Place", moved.Verb);
    }

    [Fact]
    [Rule("rr:leaves-play.2.1")]
    public void OnlyTheCardEntersAndItsAttachmentsAreDiscardedToTheirOwnPiles()
    {
        // "Discard each card attached to or tucked under that card."
        var world = Board();
        var ally = world.CreateCard("ally", Allies(world));
        var attached = world.CreateCard(
            "upgrade", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), ally.ObjectId, cardOwner: 0));

        DeclaredAreaMoves.Enter(world, ally, "the_vault", "text", "Place", []);

        Assert.Equal([ally], world.DeclaredArea("the_vault").Cards);
        Assert.Equal([attached], Pile(world).Cards);
    }

    [Fact]
    public void ASideSchemeThatCannotLeavePlayDoesNotEnter()
    {
        var world = Board();
        var scheme = world.CreateCard("side", world.AreaOf(DeckType.SideSchemesArea));
        world.Effects.Register(new ContinuousEffect(
            EffectSource.LastingEffect, SideSchemeDeparture.Prohibited, Affects: scheme.ObjectId));
        var events = new List<GameEvent>();

        Assert.False(DeclaredAreaMoves.Enter(world, scheme, "the_vault", "text", "Place", events));

        Assert.Equal(DeckType.SideSchemesArea, scheme.Area.Type);
        Assert.Empty(events);
    }

    [Fact]
    public void ADeckEmptiedByAMoveOutOfItIsRefilledFromItsPile()
    {
        var world = Board();
        var last = world.CreateCard("side", world.DeclaredArea("scheme_deck"));
        var waiting = world.CreateCard("side", world.DeclaredArea("scheme_discard_pile"));

        Assert.True(DeclaredAreaMoves.Enter(world, last, "the_vault", "text", "Place", []));

        Assert.Equal([waiting], world.DeclaredArea("scheme_deck").Cards);
    }

    [Fact]
    public void ACardEnteringFromOutOfPlayChangesOnlyItsFace()
    {
        var world = Board();
        var card = world.CreateCard("ally", world.Seats[0].Deck);
        Assert.False(card.FaceUp);
        int incarnation = card.Incarnation;

        DeclaredAreaMoves.Enter(world, card, "the_vault", "text", "Place", []);

        Assert.True(card.FaceUp);
        Assert.Equal(incarnation, card.Incarnation);
        Assert.Equal(0, card.Owner);
    }

    [Fact]
    public void ACardEnteringADeckTurnsFacedownAndIsNotShuffledUntilTheDeckIs()
    {
        var world = Board(seed: 7);
        var aside = world.AreaOf(DeckType.AsideDeck);
        var cards = Enumerable.Range(0, 5).Select(_ => world.CreateCard("weapon", aside)).ToArray();
        var expected = cards.ToList();
        var control = new Marvel.Core.Random.EngineRandom(7);
        control.Shuffle(expected);
        var events = new List<GameEvent>();

        foreach (var card in cards)
        {
            DeclaredAreaMoves.Enter(world, card, "weapon_deck", "setup", "Shuffle_Into", events);
        }

        Assert.Equal(cards, world.DeclaredArea("weapon_deck").Cards);
        Assert.All(cards, card => Assert.False(card.FaceUp));
        Assert.Empty(events.OfType<AreaReordered>());

        DeclaredAreaMoves.Shuffle(world, "weapon_deck", "setup", events);

        Assert.Equal(expected, world.DeclaredArea("weapon_deck").Cards);
        Assert.Equal(control.Generator.NextUInt32(), world.Random.Generator.NextUInt32());
        var reordered = Assert.Single(events.OfType<AreaReordered>());
        Assert.Equal("Shuffle", reordered.Verb);
        Assert.Equal("DeclaredDeck", reordered.Area.Zone);
        Assert.Equal(expected.Select(card => card.ObjectId), reordered.Order);
    }

    [Fact]
    public void OnlyADeckIsShuffledOrGivesItsTop()
    {
        var world = Board();

        Assert.Throws<ArgumentException>(() => DeclaredAreaMoves.Shuffle(world, "the_vault", "text", []));
        Assert.Throws<ArgumentException>(() => DeclaredAreaMoves.TakeTop(world, "scheme_discard_pile", "text", []));
    }

    [Fact]
    public void ADiscardedCardThePileReceivesGoesToItInsteadOfItsOrdinaryPile()
    {
        // "When a side-scheme is defeated or otherwise discarded, place it in
        // the side-scheme discard pile."
        var world = Board();
        var kept = world.CreateCard("side", world.DeclaredArea("scheme_deck"));
        var scheme = world.CreateCard("side", world.AreaOf(DeckType.SideSchemesArea));
        var minion = world.CreateCard("minion", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));

        Discard.Card(world, scheme, "defeat", []);
        Discard.Card(world, minion, "defeat", []);

        Assert.Equal([scheme], world.DeclaredArea("scheme_discard_pile").Cards);
        Assert.True(scheme.FaceUp);
        Assert.Equal([minion], world.AreaOf(DeckType.EncounterDiscardPile).Cards);
        Assert.Equal([kept], world.DeclaredArea("scheme_deck").Cards);
    }

    [Fact]
    public void ThePileReceivesItsCardsBeforeItsDeckIsEverReached()
    {
        var world = Board();
        var scheme = world.CreateCard("side", world.AreaOf(DeckType.SideSchemesArea));
        Assert.DoesNotContain(world.Areas, area => area.Type == DeckType.DeclaredDeck);

        Discard.Card(world, scheme, "defeat", []);

        // The deck was empty, so the one card is shuffled straight back into it.
        Assert.Equal([scheme], world.DeclaredArea("scheme_deck").Cards);
    }

    [Fact]
    public void ACardMeetingOnlySomeOfThePilesCriteriaUsesItsOrdinaryPile()
    {
        var world = Board();
        var players = world.CreateCard("side", world.AreaOf(DeckType.SideSchemesArea, PlayArea.Of(0), cardOwner: 0));

        Discard.Card(world, players, "defeat", []);

        Assert.Equal([players], Pile(world).Cards);
    }

    [Fact]
    public void AnIdentitysPileTakesOnlyThatPlayersCards()
    {
        var world = Board();
        var mine = world.CreateCard("spell", world.Seats[1].Hand);
        var theirs = world.CreateCard("spell", world.Seats[0].Hand);
        world.CreateCard("spell", world.DeclaredArea("spell_deck"));

        Discard.Card(world, mine, "text", []);
        Discard.Card(world, theirs, "text", []);

        Assert.Equal([mine], world.DeclaredArea("spell_discard_pile").Cards);
        Assert.Equal([theirs], Pile(world).Cards);
    }

    [Fact]
    public void TakingTheLastCardRefillsTheDeckFromItsPileWithoutPenalty()
    {
        // "If the side-scheme deck is ever empty, shuffle the side-scheme
        // discard pile into the side-scheme deck. There is no penalty for doing this."
        var world = Board();
        var top = world.CreateCard("side", world.DeclaredArea("scheme_deck"));
        var first = world.CreateCard("side", world.DeclaredArea("scheme_discard_pile"));
        var second = world.CreateCard("side", world.DeclaredArea("scheme_discard_pile"));
        var events = new List<GameEvent>();

        Assert.Same(top, DeclaredAreaMoves.TakeTop(world, "scheme_deck", "reveal", events));

        Assert.Equal(new[] { first, second }.OrderBy(card => card.ObjectId),
            world.DeclaredArea("scheme_deck").Cards.OrderBy(card => card.ObjectId));
        Assert.Empty(world.DeclaredArea("scheme_discard_pile").Cards);
        Assert.All(world.DeclaredArea("scheme_deck").Cards, card => Assert.False(card.FaceUp));
        Assert.Equal([first.ObjectId, second.ObjectId],
            events.OfType<CardsMoved>().Where(moved => moved.Verb == "Reset").Select(moved => moved.Cards[0].Card));
        Assert.Single(events.OfType<AreaReordered>());
        Assert.DoesNotContain(events, happened => happened.Verb == "Accelerate");
        Assert.Equal(Outcome.Unfinished, world.Result);
    }

    [Fact]
    public void AnEmptyDeckIsRefilledBeforeItsTopIsTaken()
    {
        var world = Board();
        world.DeclaredArea("scheme_deck");
        var waiting = world.CreateCard("side", world.DeclaredArea("scheme_discard_pile"));

        Assert.Same(waiting, DeclaredAreaMoves.TakeTop(world, "scheme_deck", "reveal", []));
    }

    [Fact]
    public void AnEmptyDeckWithAnEmptyPileOrNoPileGivesNoCard()
    {
        var world = Board();

        Assert.Null(DeclaredAreaMoves.TakeTop(world, "scheme_deck", "reveal", []));
        Assert.Null(DeclaredAreaMoves.TakeTop(world, "weapon_deck", "reveal", []));
        Assert.False(DeclaredAreaMoves.Refill(world, world.DeclaredArea("weapon_deck"), "reveal", []));
        Assert.False(DeclaredAreaMoves.Refill(world, world.AreaOf(DeckType.EncounterDiscardPile), "reveal", []));
    }

    [Fact]
    public void ADeckThatStillHoldsACardIsNotRefilled()
    {
        var world = Board();
        world.CreateCard("side", world.DeclaredArea("scheme_deck"));
        var waiting = world.CreateCard("side", world.DeclaredArea("scheme_discard_pile"));

        Assert.False(DeclaredAreaMoves.Refill(world, world.DeclaredArea("scheme_discard_pile"), "text", []));
        Assert.Equal([waiting], world.DeclaredArea("scheme_discard_pile").Cards);
    }

    [Fact]
    [Rule("rr:player-elimination.step.5")]
    public void AnEliminatedPlayersIdentityAreasLeaveTheGameWithTheirPlayArea()
    {
        // "Remove the eliminated player's play area and each other game element
        // within it (hand, deck, discard pile, cards in play, hit point dial,
        // etc.) from the game."
        var world = Board();
        var inDeck = world.CreateCard("spell", world.DeclaredArea("spell_deck"));
        var inPile = world.CreateCard("spell", world.DeclaredArea("spell_discard_pile"));
        var shared = world.CreateCard("weapon", world.DeclaredArea("weapon_deck"));

        Elimination.Eliminate(world, world.Facts, 1, "test", []);

        Assert.Equal(DeckType.RemovedArea, inDeck.Area.Type);
        Assert.Equal(DeckType.RemovedArea, inPile.Area.Type);
        Assert.Empty(world.DeclaredArea("spell_deck").Cards);
        Assert.Equal([shared], world.DeclaredArea("weapon_deck").Cards);
    }

    [Fact]
    [Rule("rr:double-sided-card.1")]
    public void ADoubleSidedCardEnteringADeclaredAreaIsNotImplemented()
    {
        // "When a double-sided card would enter an out-of-play area other than
        // the victory display or set-aside area, it is removed from the game."
        // Ruling 132025e1a22ea4f0 lets card text naming the place take precedence;
        // neither names a declared area, so the move raises.
        var world = Board();
        var card = world.CreateCard("ally,minion", Allies(world));

        var raised = Assert.Throws<RulesNotImplementedException>(
            () => DeclaredAreaMoves.Enter(world, card, "the_vault", "text", "Place", []));

        Assert.Contains("rr:double-sided-card.1", raised.Message, StringComparison.Ordinal);
        Assert.Equal(DeckType.AlliesArea, card.Area.Type);
        Assert.DoesNotContain(world.Areas, area => area.Type == DeckType.DeclaredPile);
    }

    [Theory]
    [InlineData("hero")]
    [InlineData("villain")]
    [InlineData("main")]
    public void AnIdentityVillainOrMainSchemeEnteringADeclaredAreaIsNotImplemented(string face)
    {
        var world = Board();
        var card = face == "hero" ? world.Seats[0].IdentityCard : world.CreateCard(face, world.AreaOf(DeckType.AsideDeck));

        Assert.Throws<RulesNotImplementedException>(
            () => DeclaredAreaMoves.Enter(world, card, "the_vault", "text", "Place", []));
    }

    private static Area Allies(World world) =>
        world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0);

    private static Area Pile(World world) =>
        world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0);

    private static World Board(uint seed = 0)
    {
        var world = new World(new Printed(), 2, seed);
        for (int seat = 0; seat < 2; seat++)
        {
            var made = world.CreateSeat("p" + seat);
            made.IdentityCard = world.CreateCard("hero", made.Hero);

            // A deck that is not empty, so a discard is only a discard (`rr:player-deck.1`).
            world.CreateCard("ally", made.Deck);
        }

        world.Abilities = new NoCardAbilities();
        world.CreateCard("main", world.AreaOf(DeckType.MainSchemesArea));
        world.BringAreas(new AreaDeclarations(
        [
            new BroughtArea(Schemes), new BroughtArea(Weapons), new BroughtArea(Vault), new BroughtArea(Spells, Seat: 1),
        ]));
        return world;
    }

    private sealed class Printed : ICardFacts
    {
        public CardKind Kind(string faceId) => faceId switch
        {
            "hero" => CardKind.Hero,
            "main" => CardKind.MainScheme,
            "villain" => CardKind.EncounterVillain,
            "side" => CardKind.EncounterSideScheme,
            "minion" => CardKind.Minion,
            "ally" => CardKind.Ally,
            "spell" => CardKind.Event,
            "upgrade" => CardKind.Upgrade,
            _ => CardKind.Attachment,
        };

        public string EncounterSet(string faceId) => faceId == "spell" ? "spells" : string.Empty;

        public IReadOnlyList<string> Traits(string faceId) => [];

        public IReadOnlyDictionary<string, string> Attributes(string faceId) =>
            new Dictionary<string, string>();

        public long PrintedValue(string faceId, string attribute, int players, long fallback = 0) => fallback;
    }
}

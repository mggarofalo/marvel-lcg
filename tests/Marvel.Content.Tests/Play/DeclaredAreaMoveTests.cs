using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Content.Tests.Soundness;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>What a row that names a declared area does to the board, on the declared-area family's test boards.</summary>
public sealed class DeclaredAreaMoveTests
{
    private const string ToPile = "\"to\":{\"area\":\"the_vault\"}";
    private const string Top = "{\"topOf\":{\"area\":\"vault_deck\"}}";

    private static World Resolve(string scene, string effect)
    {
        var runner = new AbilityRunner(SoundnessBook.Program(effect));
        var board = SoundnessScenes.Deal(scene, runner);
        return Resolve(board, runner);
    }

    private static World Resolve(CanonicalCoreScene board, AbilityRunner runner)
    {
        var failures = new List<SoundnessFailure>();
        var (offer, _) = SoundnessProbe.Offer(board, runner, failures, out bool raised);
        Assert.False(raised);
        Assert.True(SoundnessProbe.Execute(board, runner, offer!.Value, failures));
        Assert.Empty(failures);
        return board.World;
    }

    private static IReadOnlyList<Card> In(World world, string id) => world.DeclaredArea(id).Cards;

    [Fact]
    [Rule("rr:leaves-play.1")]
    [Rule("rr:in-play-and-out-of-play.4")]
    public void ACardMovedFromPlayIntoADeclaredPileLeavesPlayAndLiesFaceup()
    {
        // rr:leaves-play.1: "When a card leaves play, there is no memory of its previous state."
        var runner = new AbilityRunner(SoundnessBook.Program("{\"moveCard\":{\"card\":\"this\"," + ToPile + "}}"));
        var board = SoundnessScenes.Deal("bare", runner);
        var mover = board.Find(new SceneCard(SoundnessBook.Mover));
        mover.Exhaust();

        var world = Resolve(board, runner);

        Assert.Equal([mover], In(world, SoundnessDeclaredAreas.Pile));
        Assert.Equal(DeckType.DeclaredPile, mover.Area.Type);
        Assert.True(mover.FaceUp);
        Assert.True(mover.Ready);
        Assert.Equal(0, mover.Owner);
        Assert.Equal(0L, world.Random.Generator.WordsConsumed - Drawn("bare"));
    }

    [Fact]
    [Rule("rr:deck.1")]
    public void TheTopOfADeckEntersThePileFaceupAndTheDeclaredDeckGivesItsTopCard()
    {
        var before = SoundnessScenes.Deal("stocked", new AbilityRunner(SoundnessBook.Program("{\"gainSurge\":1}"))).World;
        var top = In(before, SoundnessDeclaredAreas.Deck)[^1];

        var world = Resolve("stocked", "{\"moveCard\":{\"card\":" + Top + "," + ToPile + "}}");

        Assert.Equal(2, In(world, SoundnessDeclaredAreas.Deck).Count);
        var entered = In(world, SoundnessDeclaredAreas.Pile)[^1];
        Assert.Equal((top.ObjectId, true), (entered.ObjectId, entered.FaceUp));
        Assert.All(In(world, SoundnessDeclaredAreas.Deck), card => Assert.False(card.FaceUp));

        var mine = Resolve("stocked", "{\"moveCard\":{\"card\":{\"topOf\":\"yourDeck\"}," + ToPile + "}}");
        Assert.Equal(before.Seats[0].Deck.Cards[^1].ObjectId, In(mine, SoundnessDeclaredAreas.Pile)[^1].ObjectId);
        Assert.True(In(mine, SoundnessDeclaredAreas.Pile)[^1].FaceUp);
        Assert.Equal(before.Seats[0].Deck.Cards.Count - 1, mine.Seats[0].Deck.Cards.Count);
    }

    [Fact]
    public void AnEmptyDeclaredDeckIsRefilledFromItsDiscardPileWhenItsTopIsTaken()
    {
        // The insert of a deck with a discard pile refills it with no penalty; the refill is one
        // shuffle of two cards, so one word of the stream.
        var world = Resolve("drained", "{\"moveCard\":{\"card\":" + Top + "," + ToPile + "}}");

        Assert.Single(In(world, SoundnessDeclaredAreas.Pile));
        Assert.Single(In(world, SoundnessDeclaredAreas.Deck));
        Assert.Empty(In(world, SoundnessDeclaredAreas.DiscardPile));
        Assert.Equal(1L, world.Random.Generator.WordsConsumed - Drawn("drained"));
    }

    [Fact]
    [Rule("rr:shuffle")]
    public void CardsShuffledIntoADeclaredDeckEnterFacedownAndTheDeckIsShuffledOnce()
    {
        // "Shuffling is the game function of randomizing the contents of a deck."
        var world = Resolve("stocked",
            "{\"moveCard\":{\"cards\":{\"select\":{\"in\":{\"area\":\"the_vault\"}}},\"to\":{\"area\":\"vault_deck\"},\"position\":\"shuffled\"}}");

        Assert.Empty(In(world, SoundnessDeclaredAreas.Pile));
        Assert.Equal(5, In(world, SoundnessDeclaredAreas.Deck).Count);
        Assert.All(In(world, SoundnessDeclaredAreas.Deck), card => Assert.False(card.FaceUp));
        // One Fisher-Yates pass over five cards.
        Assert.Equal(4L, world.Random.Generator.WordsConsumed - Drawn("stocked"));
    }

    [Fact]
    public void ALaterStepCountsThePileAsTheEarlierStepLeftIt()
    {
        string counted = "{\"dealDamage\":{\"cards\":\"theVillain\",\"amount\":{\"count\":{\"select\":{\"in\":{\"area\":\"the_vault\"}}}}}}";

        var world = Resolve("stocked", "{\"seq\":[{\"moveCard\":{\"card\":\"this\"," + ToPile + "}}," + counted + "]}");

        Assert.Equal(3, In(world, SoundnessDeclaredAreas.Pile).Count);
        Assert.Equal(3, world.AreaOf(DeckType.VillainArea).Cards[0].Damage);
    }

    [Fact]
    [Rule("rr:ownership-and-control")]
    public void ACardLeavesThePileForItsOwnersDiscardPile()
    {
        // "A card's owner is the player whose deck contained the card at the start of setup."
        var world = Resolve("stocked",
            "{\"moveCard\":{\"cards\":{\"select\":{\"in\":{\"area\":\"the_vault\"},\"owner\":\"you\"}},\"to\":\"ownerDiscardPile\"}}");

        var kept = Assert.Single(In(world, SoundnessDeclaredAreas.Pile));
        Assert.True(kept.Owner < 0);
        Assert.Contains(world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0).Cards, card => card.Owner == 0);
    }

    [Fact]
    public void TheDeckPeekOffersADeclaredDeckByItsPrintedName()
    {
        var world = SoundnessScenes.Deal("stocked", new AbilityRunner(SoundnessBook.Program("{\"gainSurge\":1}"))).World;

        var deck = Assert.Single(AbilityDeckPeek.Decks(world), area => area.Type == DeckType.DeclaredDeck);
        Assert.Equal("vault deck", AbilityDeckPeek.Name(world, deck));
        Assert.DoesNotContain(AbilityDeckPeek.Decks(world), area => area.Type is DeckType.DeclaredPile or DeckType.DeclaredDiscardPile);
    }

    [Fact]
    public void ABoardThatBringsNoSuchAreaIsAnInvariantFailureNotAGuess()
    {
        var runner = new AbilityRunner(SoundnessBook.Program("{\"moveCard\":{\"cards\":{\"select\":{\"in\":{\"area\":\"the_vault\"}}},\"to\":\"removedFromGame\"}}"));
        var board = SoundnessScenes.Deal("dealt", runner);

        Assert.Throws<InvalidOperationException>(() => runner.Actions(board.World, 0).ToList());
    }

    [Fact]
    public void ADeckDeclaredWithoutADiscardPileReadsAndChangesItselfAlone()
    {
        // Only a deck that has a discard pile is refilled, so only its take and its entry touch a pile.
        var alone = new AbilityDeclaredArea("relic_deck", new AreaDeclaration("relic_deck", "relic deck", AreaKind.Deck, AreaScope.Shared));
        var paired = new AbilityDeclaredArea(SoundnessDeclaredAreas.Deck, SoundnessDeclaredAreas.Declarations[0]);
        var move = new AbilityEffect.MoveCard(new AbilityCardSelection.Bound(AbilityCardBinding.This),
            AbilityMoveDestination.Declared, AbilityDeckPosition.Shuffled, false) { DeclaredArea = alone };

        Assert.Equal([DeckType.DeclaredDeck], AbilityDeclaredAreas.TakenTypes(alone));
        Assert.Equal([DeckType.DeclaredDeck, DeckType.DeclaredDiscardPile], AbilityDeclaredAreas.TakenTypes(paired));
        Assert.Equal([DeckType.DeclaredDeck], AbilityCardMovementAdmission.Destinations(move));
        Assert.Equal([DeckType.DeclaredDeck, DeckType.DeclaredDiscardPile],
            AbilityCardMovementAdmission.Destinations(move with { DeclaredArea = paired }));
    }

    // The words a scene's own arrangement draws before the ability resolves.
    private static long Drawn(string scene) =>
        SoundnessScenes.Deal(scene, new AbilityRunner(SoundnessBook.Program("{\"gainSurge\":1}"))).World.Random.Generator.WordsConsumed;
}

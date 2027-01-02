using System.Text.Json;
using Marvel.Content.Behavior;
using Marvel.Content.Setup;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;

namespace Marvel.Content.Tests.Soundness;

/// <summary>The three canonical Core scenes every generated program runs on.</summary>
/// <remarks>
/// Each is a legal Rhino and Spider-Man deal with Black Cat in play, so a scene is a
/// recipe shared by every cell, never a fixture written for one. <c>dealt</c> is the deal
/// itself; <c>worn</c> adds damage to Spider-Man, Black Cat and the villain; <c>spent</c>
/// leaves one card in each deck and none in hand. Which three scenes is our choice: between
/// them each token and each source has a board where it is present and one where it is not.
/// </remarks>
internal static class SoundnessScenes
{
    internal static readonly string[] Names = ["dealt", "worn", "spent"];

    private const uint Seed = 302;

    private static readonly SetupCatalog Setup = SetupCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json")));
    private static readonly CardCatalog Cards = CardCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    internal static CanonicalCoreScene Deal(string name, ICardAbilities abilities)
    {
        var scene = CanonicalCoreScene.Deal(new CoreSceneRequest(
            "behavior:soundness:" + name, "rhino", ["spider_man"], Seed), Setup, Cards, abilities);
        scene.Apply(new MoveSceneCard(new SceneCard(SoundnessBook.Mover), new SceneDestination(SceneZone.Ally, 0)));
        switch (name)
        {
            case "worn":
                scene.Apply(new SetSceneDamage(new SceneCard("01001a"), 2));
                scene.Apply(new SetSceneDamage(new SceneCard(SoundnessBook.Mover), 1));
                scene.Apply(new SetSceneDamage(Reference(scene, scene.World.AreaOf(DeckType.VillainArea).Cards[0]), 3));
                break;
            case "spent":
                scene.Apply(new StackPlayerDeck(0, [Reference(scene, scene.World.Seats[0].Deck.Cards[^1])], PlayerDeckRemainder.Discard));
                scene.Apply(new SetPlayerHand(0, []));
                scene.Apply(new StackEncounterDeck([Reference(scene, scene.World.AreaOf(DeckType.EncounterDeck).Cards[^1])],
                    EncounterDeckRemainder.Discard));
                break;
            case "guarded" or "crisis":
                SoundnessLegality.Arrange(name, scene);
                break;
            case "threatened" or "patrolled" or "beset":
                SoundnessThwartIgnores.Arrange(name, scene);
                break;
            case "heroic" or "formed" or "masked":
                SoundnessForms.Arrange(name, scene);
                break;
            case "stocked" or "drained" or "bare":
                SoundnessDeclaredAreas.Arrange(name, scene);
                break;
            case "energised" or "dormant":
                SoundnessFlips.Arrange(name, scene);
                break;
        }
        return scene;
    }

    /// <summary>Reverses the order of every deck, which no player may look through.</summary>
    /// <remarks>
    /// rr:deck: a deck is facedown and its order is hidden, so nothing decided before a card
    /// is taken may depend on that order. Reversing changes each deck's top card while
    /// leaving every public fact alone.
    /// </remarks>
    internal static void ReverseHiddenOrder(World world)
    {
        foreach (var deck in HiddenDecks(world).Concat(SoundnessDeclaredAreas.HiddenDecks(world)))
        {
            foreach (var card in Enumerable.Reverse(deck.Cards.ToList()))
            {
                World.MoveToTop(card, deck);
            }
        }
    }

    /// <summary>The face every card of the player's deck is replaced with: another hero's resource, which no scene deals.</summary>
    internal const string PlayerReplacement = "01044";

    /// <summary>The face every card of the encounter deck is replaced with: another hero's obligation.</summary>
    internal const string EncounterReplacement = "01155";

    /// <summary>The decks no player may look through: the player's deck and the encounter deck.</summary>
    internal static Area[] HiddenDecks(World world) => [world.Seats[0].Deck, world.AreaOf(DeckType.EncounterDeck)];

    /// <summary>Replaces every card of every hidden deck with another card, keeping each deck's size.</summary>
    /// <remarks>
    /// rr:deck: a deck is facedown, so what it holds is hidden; only how many cards it holds
    /// is public. Nothing decided before a card is taken may depend on which cards a deck
    /// holds, so the offers and their descriptions must not change. Each deck is filled with
    /// copies of one face its scene never deals, so a match the original deck held is gone:
    /// an ally, an event, a trait or a title. The originals are put in the removed-from-game
    /// area, which no card DSL area names, so they cannot be read where they went.
    /// <para>
    /// This makes cards after the deal, which a <see cref="CanonicalCoreScene"/> operation never
    /// does. The twin is ours, a probe of what admission reads, not a legal game: a deck of
    /// one repeated face is not a deck a player could build, and the property holds only
    /// for what the replacement removes, not for a match it adds.
    /// </para>
    /// </remarks>
    internal static void ReplaceHiddenMembership(World world)
    {
        var removed = world.AreaOf(DeckType.RemovedArea);
        foreach (var (deck, face) in HiddenDecks(world).Zip([PlayerReplacement, EncounterReplacement]))
        {
            int size = deck.Cards.Count;
            foreach (var card in deck.Cards.ToList())
            {
                World.MoveToTop(card, removed);
            }
            for (int made = 0; made < size; made++)
            {
                world.CreateCard(face, deck);
            }
        }

        // A declared deck is hidden as the encounter deck is, and is refilled the same way.
        foreach (var deck in SoundnessDeclaredAreas.HiddenDecks(world))
        {
            int size = deck.Cards.Count;
            foreach (var card in deck.Cards.ToList())
            {
                World.MoveToTop(card, removed);
            }
            for (int made = 0; made < size; made++)
            {
                world.CreateCard(EncounterReplacement, deck).TurnFaceDown();
            }
        }
    }

    // Every printed face of the kinds each hidden deck is built from, in card id order.
    private static readonly Lazy<string[][]> Printed = new(() =>
    {
        using var printed = JsonDocument.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));
        var cards = printed.RootElement.GetProperty("cards").EnumerateArray()
            .Select(card => (Id: card.GetProperty("card_id").GetString()!, Type: card.GetProperty("type").GetString()!))
            .OrderBy(card => card.Id, StringComparer.Ordinal).ToList();
        string[] Of(params string[] types) => [.. cards.Where(card => types.Contains(card.Type)).Select(card => card.Id)];
        return [Of("Ally", "Event", "Resource", "Support", "Upgrade", "PlayerSideScheme"),
            Of("Minion", "Treachery", "Attachment", "SideScheme", "Environment", "Obligation")];
    });

    /// <summary>Fills each hidden deck with one card of every printed face of its kinds, or with as many copies of one face.</summary>
    /// <remarks>
    /// Two boards filled this way differ only in what their decks hold: each deck has the same
    /// size on both, and every public fact is the dealt one. One deck matches every printed
    /// filter a player or encounter card can meet, the other matches none, so an offer that
    /// reads a deck's membership differs between them whichever way it reads it. The deck
    /// sizes are not the dealt ones, which <see cref="ReplaceHiddenMembership"/> keeps.
    /// The originals go to the removed-from-game area, as there.
    /// </remarks>
    internal static void FillHiddenDecks(World world, bool everyFace)
    {
        var removed = world.AreaOf(DeckType.RemovedArea);
        var decks = HiddenDecks(world);
        string[] single = [PlayerReplacement, EncounterReplacement];
        for (int index = 0; index < decks.Length; index++)
        {
            foreach (var card in decks[index].Cards.ToList())
            {
                World.MoveToTop(card, removed);
            }
            foreach (string face in Printed.Value[index])
            {
                world.CreateCard(everyFace ? face : single[index], decks[index]);
            }
        }
    }

    private static SceneCard Reference(CanonicalCoreScene scene, Card card) =>
        new(card.FaceId, scene.World.Cards
            .Where(other => other.Faces.Contains(card.FaceId, StringComparer.Ordinal))
            .OrderBy(other => other.ObjectId)
            .TakeWhile(other => other.ObjectId != card.ObjectId)
            .Count());
}

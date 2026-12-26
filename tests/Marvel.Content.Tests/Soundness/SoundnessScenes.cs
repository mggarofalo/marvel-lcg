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
        foreach (var deck in new[] { world.Seats[0].Deck, world.AreaOf(DeckType.EncounterDeck) })
        {
            foreach (var card in Enumerable.Reverse(deck.Cards.ToList()))
            {
                World.MoveToTop(card, deck);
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

using System.Text.Json.Nodes;
using Marvel.Protocol;
using Marvel.Rules.State;
using Marvel.Tests;
using Marvel.View;
using Xunit;

namespace Marvel.Server.Tests;

/// <summary>A game created from datasets brings the declared areas its participants list.</summary>
/// <remarks>The declaration here is written into a temporary copy of the shipped setup dataset, beside the areas it declares.</remarks>
public sealed class DeclaredAreaGameCreationTests
{
    [Fact]
    public void AGameBringsItsScenariosDeclaredAreaAndAnotherScenarioDoesNot()
    {
        string root = Path.Combine(Path.GetTempPath(), $"marvel-declared-areas-{Guid.NewGuid():N}");
        try
        {
            foreach (string file in new[] { "cards/cards.json", "cards/search.json", "abilities/abilities.json" })
            {
                string target = Path.Combine(root, "datasets", file);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(Path.Combine(RepositoryPaths.Root, "datasets", file), target);
            }

            var setup = JsonNode.Parse(File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json")))!.AsObject();
            setup["areas"]!["the_vault"] = JsonNode.Parse("""
                {"name": "The Vault", "rule": "rr:deck", "kind": "pile", "scope": "shared"}
                """);
            setup["campaigns"]!["rhino"]!["areas"] = new JsonArray("the_vault");
            Directory.CreateDirectory(Path.Combine(root, "datasets", "setup"));
            File.WriteAllText(Path.Combine(root, "datasets", "setup", "setup.json"), setup.ToJsonString());
            var factory = DatasetGameFactory.Load(root);

            var rhino = factory.Create(new GameSpecification("rhino", ["spider_man"], null, 7)).Game.State;
            var klaw = factory.Create(new GameSpecification("klaw", ["spider_man"], null, 7)).Game.State;

            Assert.Equal(["the_vault"], rhino.AreaDeclarations().All.Select(area => area.Declaration.Id));
            Assert.Equal(DeckType.DeclaredPile, rhino.DeclaredArea("the_vault").Type);
            Assert.Empty(klaw.AreaDeclarations().All);

            // What a client is told names the place before and after the game makes it.
            var scope = new PermissiveVisibilityPolicy().Authorize(null, rhino.Players);
            var described = WorldProjection.For(rhino, null, [], scope).World;
            Assert.True(DeclaredAreaContract.IsValid(described));
            Assert.Equal(
                new DeclaredAreaDescriptor("the_vault", "The Vault", null, DeclaredAreaDescriptor.Pile, -1, rhino.DeclaredArea("the_vault").Id, null),
                Assert.Single(described.DeclaredAreas));
            Assert.True(DeclaredAreaContract.IsValid(WorldProjection.For(klaw, null, [], scope).World));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void TheRiseOfRedSkullDecksReachAClientUnderTheirPrintedNames()
    {
        // pack:mc10:experimental-weapons-deck: "shuffle the four Experimental Weapon attachments into their own deck".
        // pack:mc10:side-scheme-deck names "the side-scheme deck" and "the side-scheme discard pile".
        var factory = DatasetGameFactory.Load(RepositoryPaths.Root);
        var crossbones = factory.Create(new GameSpecification("crossbones", ["spider_man"], null, 7)).Game.State;
        var redSkull = factory.Create(new GameSpecification("red_skull", ["spider_man"], null, 7)).Game.State;
        var scope = new PermissiveVisibilityPolicy().Authorize(null, 1);

        var weapons = WorldProjection.For(crossbones, null, [], scope).World;
        var schemes = WorldProjection.For(redSkull, null, [], scope).World;

        int weaponDeck = crossbones.DeclaredArea("experimental_weapons_deck").Id;
        Assert.Equal(
            new DeclaredAreaDescriptor("experimental_weapons_deck", "Experimental Weapons deck", "the", DeclaredAreaDescriptor.Deck, -1, weaponDeck, null),
            Assert.Single(weapons.DeclaredAreas));
        var weaponTile = Assert.Single(BoardPresentation.From(weapons).Areas, area => area.Id == weaponDeck);
        Assert.Equal(("EXPERIMENTAL WEAPONS DECK", "DeclaredDeck", 4), (weaponTile.Title, weaponTile.Zone, weaponTile.Cards.Sum(card => card.Count)));

        int schemeDeck = redSkull.DeclaredArea("side_scheme_deck").Id, schemePile = redSkull.DeclaredArea("side_scheme_discard_pile").Id;
        Assert.Equal(
        [
            new("side_scheme_deck", "side-scheme deck", "the", DeclaredAreaDescriptor.Deck, -1, schemeDeck, "side_scheme_discard_pile"),
            new DeclaredAreaDescriptor("side_scheme_discard_pile", "side-scheme discard pile", "the", DeclaredAreaDescriptor.DiscardPile, -1, schemePile, "side_scheme_deck"),
        ], schemes.DeclaredAreas);
        var board = BoardPresentation.From(schemes);
        Assert.Equal("SIDE-SCHEME DECK", Assert.Single(board.Areas, area => area.Id == schemeDeck).Title);
        Assert.Equal("SIDE-SCHEME DISCARD PILE", Assert.Single(board.Areas, area => area.Id == schemePile).Title);
        Assert.True(DeclaredAreaContract.IsValid(weapons) && DeclaredAreaContract.IsValid(schemes));

        // docs/state-digest-v5.md, "Version 5": the kind, then the declared id. The spelling is the engine's.
        Assert.Equal(4, crossbones.Digest().Cards.Count(card => card.Zone == "DeclaredDeck:experimental_weapons_deck"));
        Assert.Equal(redSkull.DeclaredArea("side_scheme_deck").Cards.Count,
            redSkull.Digest().Cards.Count(card => card.Zone == "DeclaredDeck:side_scheme_deck"));
        Assert.StartsWith("{\"v\":5,", crossbones.Digest().Canonical());
    }
}

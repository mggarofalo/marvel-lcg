using System.Text.Json.Nodes;
using Marvel.Protocol;
using Marvel.Rules.State;
using Marvel.Tests;
using Marvel.View;
using Xunit;

namespace Marvel.Server.Tests;

/// <summary>A game created from datasets brings the declared areas its participants list.</summary>
/// <remarks>The shipped setup dataset declares none; the declaration here is written into a temporary copy.</remarks>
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
            setup["areas"] = JsonNode.Parse("""
                {"the_vault": {"name": "The Vault", "rule": "rr:deck", "kind": "pile", "scope": "shared"}}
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
}

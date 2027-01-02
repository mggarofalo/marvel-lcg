using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

// Galactic Artifacts, Kree Militants, Menagerie Medley and Space Pirates are modular sets of
// The Galaxy's Most Wanted (ruling 408decdf6cd8c4b5), each admitted on its own.
public sealed class GalaxyModularSetAdmissionTests
{
    private static readonly string SetupJson = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly string CardJson = File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json"));
    private static readonly CardCatalog Cards = CardCatalog.Parse(CardJson);

    public static TheoryData<string> Admitted => new() { "galactic_artifacts", "kree_militant", "menagerie_medley", "space_pirates" };

    [Theory]
    [MemberData(nameof(Admitted))]
    public void TheCompleteSetOpensAsAModular(string key)
    {
        var setup = SetupCatalog.Parse(SetupJson);
        var result = ProductAdmission.Admit(setup, Cards, AuthoredCards.Book.Authored);

        Assert.Equal(EncounterSetRole.Modular, setup.EncounterRole(key));
        Assert.Contains(key, result.Setup.EncounterSetNames);
        Assert.All(setup.EncounterSet(key).Distinct(StringComparer.Ordinal), face => Assert.Contains(face, result.Playable));
    }

    [Fact]
    public void TheRecipesHoldTheSnapshotsPhysicalQuantities()
    {
        var setup = SetupCatalog.Parse(SetupJson);
        Assert.Equal(["16131", "16132", "16132", "16132", "16133", "16133", "16134", "16134", "16134"], setup.EncounterSet("kree_militant"));
        Assert.Equal(["16135", "16135", "16135", "16135", "16136", "16136", "16136", "16137", "16137"], setup.EncounterSet("menagerie_medley"));
        Assert.Equal(["16138", "16139", "16139", "16139", "16139", "16140", "16141", "16141"], setup.EncounterSet("space_pirates"));
        Assert.Equal([.. Enumerable.Range(16122, 9).Select(code => code.ToString(System.Globalization.CultureInfo.InvariantCulture))],
            setup.EncounterSet("galactic_artifacts"));
    }
}

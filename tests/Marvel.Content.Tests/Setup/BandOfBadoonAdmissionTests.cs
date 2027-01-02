using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

// Band of Badoon (16117–16121) is a modular set within The Galaxy's Most Wanted (ruling
// 408decdf6cd8c4b5). The Brotherhood of Badoon scenario's faces stay closed, so its recipes,
// which name them, leave discovery. It waits for the withheld Ship Command set, and Drang (III)
// is unauthored.
public sealed class BandOfBadoonAdmissionTests
{
    private static readonly string[] Faces = ["16117", "16118", "16119", "16120", "16121"];
    private static readonly string[] Scenario =
        ["16058", "16059", "16061a", "16061b", "16062a", "16062b", "16063", "16064", "16065", "16066", "16067", "16068", "16069"];
    private static readonly string SetupJson = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly string CardJson = File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json"));
    private static readonly CardCatalog Cards = CardCatalog.Parse(CardJson);

    [Fact]
    public void TheBandOfBadoonSetOpensAsAModularAndTheScenarioStaysClosed()
    {
        var setup = SetupCatalog.Parse(SetupJson);
        Assert.Equal(EncounterSetRole.Modular, setup.EncounterRole("band_of_badoon"));
        Assert.Equal(["16117", "16117", "16118", "16118", "16118", "16119", "16120", "16120", "16121", "16121"],
            setup.EncounterSet("band_of_badoon"));
        var result = ProductAdmission.Admit(setup, Cards, AuthoredCards.Book.Authored);
        Assert.All(Faces, face => Assert.Contains(face, result.Playable));
        Assert.Contains("band_of_badoon", result.Setup.EncounterSetNames);
        Assert.All(Scenario, face => Assert.Contains(face, AuthoredCards.Book.Authored));
        Assert.All(Scenario, face => Assert.DoesNotContain(face, result.Playable));
        Assert.DoesNotContain("16060", AuthoredCards.Book.Authored);
        Assert.DoesNotContain("brotherhood_of_badoon", result.Setup.CampaignNames);
        Assert.DoesNotContain("brotherhood_of_badoon_expert", result.Setup.CampaignNames);
    }
}

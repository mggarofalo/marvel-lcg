using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

public sealed class GreenGoblinAdmissionTests
{
    private static readonly string SetupJson = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly string CardJson = File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json"));
    private static readonly CardCatalog Cards = CardCatalog.Parse(CardJson);
    private static readonly string[] Scenarios = ["risky_business", "risky_business_expert", "mutagen_formula", "mutagen_formula_expert"];
    private static readonly string[] Modulars = ["goblin_gimmicks", "a_mess_of_things", "power_drain", "running_interference"];

    [Fact]
    public void CompleteReviewedInventoryAdmitsOnlyTheCompleteProduct()
    {
        var result = Discover(JsonNode.Parse(SetupJson)!);
        Assert.Equal(57, result.Playable.Count(face => Cards.Pack(face) == "gob"));
        Assert.All(Scenarios, key => Assert.Contains(key, result.Setup.CampaignNames));
        Assert.All(Modulars, key => Assert.Contains(key, result.Setup.EncounterSetNames));
        Assert.Contains("ms_marvel", result.Setup.HeroNames);
        // Groot, Rocket Raccoon (16001a–16057) and the Power Stone (16149), Band of Badoon
        // (16117–16121), Galactic Artifacts, Kree Militants, Menagerie Medley and Space Pirates
        // (16122–16141) modular sets are the only open parts of The Galaxy's Most Wanted.
        Assert.DoesNotContain(result.Playable, face => Cards.Pack(face) == "gmw" && string.CompareOrdinal(face, "16058") >= 0 && face != "16149"
            && (string.CompareOrdinal(face, "16117") < 0 || string.CompareOrdinal(face, "16121") > 0)
            && (string.CompareOrdinal(face, "16122") < 0 || string.CompareOrdinal(face, "16141") > 0));
    }

    private static AdmittedProducts Discover(JsonNode json) =>
        ProductAdmission.Admit(SetupCatalog.Parse(json.ToJsonString()), Cards, AuthoredCards.Book.Authored);
}

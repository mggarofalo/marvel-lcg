using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Setup;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

public sealed class GrootAdmissionTests
{
    private static readonly string CardJson = File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json"));
    private static readonly string SetupJson = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly CardCatalog Cards = CardCatalog.Parse(CardJson);

    // Reviewed against the generated catalog; both identity faces count.
    private static readonly string[] Faces =
        ["16001a", "16001b", .. Enumerable.Range(2, 27).Select(number => $"16{number:000}")];

    public static TheoryData<string> PrintedFaces => new(Faces);

    [Fact]
    public void TheCompleteInventoryAndStarterAdmitGroot()
    {
        var result = ProductAdmission.Admit(SetupCatalog.Parse(SetupJson), Cards, AuthoredCards.Book.Authored);
        Assert.Contains("groot", result.Setup.HeroNames);
        Assert.All(Faces, face => Assert.Contains(face, result.Playable));
        var hero = result.Setup.Hero("groot");
        Assert.Equal(40, hero.HeroDeck.Count + hero.PlayerDeck.Count);
    }

    [Fact]
    public void GrootAndRocketRaccoonOpenOnlyTheirOwnFacesOfTheBox()
    {
        // Drang (III) (16060) is outside the boundary even when a row exists for it. Beside the
        // two heroes, the Power Stone (16149), Band of Badoon (16117–16121), Galactic Artifacts,
        // Kree Militants, Menagerie Medley and Space Pirates (16122–16141) modular sets are the
        // box's other open parts.
        var authored = AuthoredCards.Book.Authored.Append("16060").ToHashSet(StringComparer.Ordinal);
        var result = ProductAdmission.Admit(SetupCatalog.Parse(SetupJson), Cards, authored);
        string[] rocket = ["16029a", "16029b", .. Enumerable.Range(30, 28).Select(number => $"16{number:000}")];
        string[] modular = [.. Enumerable.Range(16117, 5).Select(number => $"{number}"),
            .. Enumerable.Range(16122, 20).Select(number => $"{number}"), "16149"];
        Assert.Equal(Faces.Concat(rocket).Concat(modular).Order(StringComparer.Ordinal),
            result.Playable.Where(face => Cards.Pack(face) == "gmw").Order(StringComparer.Ordinal));
    }

    [Fact]
    public void ARecipeNamingAClosedFaceOfTheBoxIsWithheld()
    {
        // An encounter set naming Drang, authored, still names a closed face of
        // The Galaxy's Most Wanted.
        var json = JsonNode.Parse(SetupJson)!;
        json["encounter_sets"]!["closed_badoon"] = JsonNode.Parse(
            """{"name": "Closed Badoon", "role": "modular", "encounters": ["16058"]}""");
        var authored = AuthoredCards.Book.Authored.Append("16058").ToHashSet(StringComparer.Ordinal);
        var result = ProductAdmission.Admit(SetupCatalog.Parse(json.ToJsonString()), Cards, authored);
        Assert.Contains("groot", result.Setup.HeroNames);
        Assert.DoesNotContain("closed_badoon", result.Setup.EncounterSetNames);
        Assert.DoesNotContain("16058", result.Playable);
    }
}

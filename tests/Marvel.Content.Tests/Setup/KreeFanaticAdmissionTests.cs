using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

public sealed class KreeFanaticAdmissionTests
{
    private static readonly string SetupJson = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly string CardJson = File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json"));
    private static readonly CardCatalog Cards = CardCatalog.Parse(CardJson);
    private static readonly string[] Faces = ["90001", "90002", "90003", "90004", "90005"];

    [Fact]
    public void CompletePrintedSetAdmitsExactlySevenPhysicalCards()
    {
        // Authority: pinned FFG ronan_modular_set.pdf, numbered cards 1–7;
        // 90001–90003 have one copy each and 90004–90005 have two each.
        var setup = SetupCatalog.Parse(SetupJson);
        Assert.Equal("Kree Fanatic", setup.EncounterSetDisplayName("kree_fanatic"));
        Assert.Equal(EncounterSetRole.Modular, setup.EncounterRole("kree_fanatic"));
        Assert.Equal(["90001", "90002", "90003", "90004", "90004", "90005", "90005"], setup.EncounterSet("kree_fanatic"));
        var result = ProductAdmission.Admit(setup, Cards, AuthoredCards.Book.Authored);
        Assert.Equal(Faces, result.Playable.Where(face => Cards.Pack(face) == "ron").Order(StringComparer.Ordinal));
        Assert.All(Faces, face => Assert.Equal("kree_fanatic", Cards.EncounterSet(face)));
        Assert.Contains("kree_fanatic", result.Setup.EncounterSetNames);
        Assert.DoesNotContain("ronan", result.Setup.CampaignNames);
        // Groot, Rocket Raccoon (16001a–16057) and the Power Stone (16149), Band of Badoon
        // (16117–16121), Galactic Artifacts, Kree Militants, Menagerie Medley and Space Pirates
        // (16122–16141) modular sets are the only open parts of The Galaxy's Most Wanted.
        Assert.DoesNotContain(result.Playable, face => Cards.Pack(face) == "gmw" && string.CompareOrdinal(face, "16058") >= 0 && face != "16149"
            && (string.CompareOrdinal(face, "16117") < 0 || string.CompareOrdinal(face, "16121") > 0)
            && (string.CompareOrdinal(face, "16122") < 0 || string.CompareOrdinal(face, "16141") > 0));
    }
}

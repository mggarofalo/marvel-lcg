using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Setup;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

public sealed class WaspAdmissionTests
{
    private static readonly string CardJson = File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json"));
    private static readonly string SetupJson = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly CardCatalog Cards = CardCatalog.Parse(CardJson);

    // Reviewed against the generated catalog; all three identity faces count.
    public static TheoryData<string> PrintedFaces => new(
        ["13001a", "13001b", "13001c", .. Enumerable.Range(2, 33).Select(number => $"13{number:000}")]);

    [Fact]
    public void TheCompleteInventoryAndStarterAdmitWasp()
    {
        var result = ProductAdmission.Admit(SetupCatalog.Parse(SetupJson), Cards, AuthoredCards.Book.Authored);
        Assert.Contains("wasp", result.Setup.HeroNames);
        Assert.Equal(36, result.Playable.Count(face => Cards.Pack(face) == "wsp"));
        var hero = result.Setup.Hero("wasp");
        Assert.Equal(40, hero.HeroDeck.Count + hero.PlayerDeck.Count);
    }
}

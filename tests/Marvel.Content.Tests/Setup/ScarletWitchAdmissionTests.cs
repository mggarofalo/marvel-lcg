using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Setup;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

public sealed class ScarletWitchAdmissionTests
{
    private static readonly string CardJson = File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json"));
    private static readonly string SetupJson = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly CardCatalog Cards = CardCatalog.Parse(CardJson);

    // Reviewed against the generated catalog; both identity faces count.
    public static TheoryData<string> PrintedFaces => new(
        ["15001a", "15001b", .. Enumerable.Range(2, 30).Select(number => $"15{number:000}")]);

    [Fact]
    public void TheCompleteInventoryAndStarterAdmitScarletWitch()
    {
        var result = ProductAdmission.Admit(SetupCatalog.Parse(SetupJson), Cards, AuthoredCards.Book.Authored);
        Assert.Contains("scarlet_witch", result.Setup.HeroNames);
        Assert.Equal(32, result.Playable.Count(face => Cards.Pack(face) == "scw"));
        var hero = result.Setup.Hero("scarlet_witch");
        Assert.Equal(40, hero.HeroDeck.Count + hero.PlayerDeck.Count);
    }
}

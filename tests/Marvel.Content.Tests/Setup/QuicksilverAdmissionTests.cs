using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Setup;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

public sealed class QuicksilverAdmissionTests
{
    private static readonly string CardJson = File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json"));
    private static readonly string SetupJson = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly CardCatalog Cards = CardCatalog.Parse(CardJson);

    // Reviewed against the generated catalog; both identity faces count.
    public static TheoryData<string> PrintedFaces => new(
        ["14001a", "14001b", .. Enumerable.Range(2, 31).Select(number => $"14{number:000}")]);

    [Fact]
    public void TheCompleteInventoryAndStarterAdmitQuicksilver()
    {
        var result = ProductAdmission.Admit(SetupCatalog.Parse(SetupJson), Cards, AuthoredCards.Book.Authored);
        Assert.Contains("quicksilver", result.Setup.HeroNames);
        Assert.Equal(33, result.Playable.Count(face => Cards.Pack(face) == "qsv"));
        var hero = result.Setup.Hero("quicksilver");
        Assert.Equal(40, hero.HeroDeck.Count + hero.PlayerDeck.Count);
    }
}

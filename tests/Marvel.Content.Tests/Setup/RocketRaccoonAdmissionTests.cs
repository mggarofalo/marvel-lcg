using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Setup;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

public sealed class RocketRaccoonAdmissionTests
{
    private static readonly string CardJson = File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json"));
    private static readonly string SetupJson = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly CardCatalog Cards = CardCatalog.Parse(CardJson);

    // Reviewed against the generated catalog; both identity faces count.
    private static readonly string[] Faces =
        ["16029a", "16029b", .. Enumerable.Range(30, 28).Select(number => $"16{number:000}")];

    public static TheoryData<string> PrintedFaces => new(Faces);

    [Fact]
    public void TheCompleteInventoryAndStarterAdmitRocketRaccoon()
    {
        var result = ProductAdmission.Admit(SetupCatalog.Parse(SetupJson), Cards, AuthoredCards.Book.Authored);
        Assert.Contains("rocket_raccoon", result.Setup.HeroNames);
        Assert.All(Faces, face => Assert.Contains(face, result.Playable));
        var hero = result.Setup.Hero("rocket_raccoon");
        Assert.Equal(15, hero.HeroDeck.Count);
        Assert.Equal(25, hero.PlayerDeck.Count);
        Assert.Equal(["16053"], hero.Obligations);
        Assert.Equal(["16054", "16055", "16056", "16057", "16057"], hero.NemesisSet);
    }

    [Fact]
    public void TheStarterIsSeventeenAggressionAndEightBasic()
    {
        // MarvelSDB quantities: Bug, Chase Them Down ×2, Into the Fray ×3, Looking for
        // Trouble ×3, Relentless Assault ×2, Follow Through ×3 and Hand Cannon ×3 are
        // Aggression; Groot, Flora and Fauna, Energy, Genius, Strength and Booster
        // Boots ×3 are Basic.
        var hero = SetupCatalog.Parse(SetupJson).Hero("rocket_raccoon");
        string[] aggression = ["16040", "16041", "16042", "16043", "16044", "16045", "16046"];
        Assert.Equal(17, hero.PlayerDeck.Count(aggression.Contains));
        Assert.Equal(8, hero.PlayerDeck.Count(face => !aggression.Contains(face)));
    }
}

using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

/// <summary>
/// The declared <c>products</c> section offers exactly what the compiled admission list offers.
/// </summary>
/// <remarks>
/// Hosts deal from <see cref="RuntimeProductAdmission"/>. This holds the data declaration to
/// it, on the shipped datasets, so that a host can read the declaration instead and offer
/// nothing different.
/// </remarks>
public sealed class ProductAdmissionEquivalenceTests
{
    private static readonly SetupCatalog Setup =
        SetupCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json")));

    private static readonly CardCatalog Cards =
        CardCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    [Fact]
    public void TheDeclaredProductsOfferWhatTheCompiledListOffers()
    {
        var compiled = RuntimeProductAdmission.Discover(Setup, Cards, AuthoredCards.Book.Authored);
        var declared = ProductAdmission.Admit(Setup, Cards, AuthoredCards.Book.Authored);

        Assert.Equal(compiled.Playable.Order(StringComparer.Ordinal), declared.Playable.Order(StringComparer.Ordinal));
        // Hosts list rows in this order, so the order is part of the offer.
        Assert.Equal(compiled.Setup.HeroNames, declared.Setup.HeroNames);
        Assert.Equal(compiled.Setup.CampaignNames, declared.Setup.CampaignNames);
        Assert.Equal(compiled.Setup.EncounterSetNames, declared.Setup.EncounterSetNames);
        Assert.Same(compiled.Campaign, declared.Campaign);
        Assert.NotNull(declared.Campaign);

        Assert.Equal(944, declared.Playable.Count);
        Assert.Equal(19, declared.Setup.HeroNames.Count);
        Assert.Equal(39, declared.Setup.CampaignNames.Count);
        Assert.Equal(21, declared.Setup.EncounterSetNames.Count);
    }

    [Fact]
    public void TheOfferedRowsAreTheRowsTheCompiledListKeeps()
    {
        var compiled = RuntimeProductAdmission.Discover(Setup, Cards, AuthoredCards.Book.Authored).Setup;
        var declared = ProductAdmission.Admit(Setup, Cards, AuthoredCards.Book.Authored).Setup;

        Assert.All(declared.HeroNames, key => Assert.Same(compiled.Hero(key), declared.Hero(key)));
        Assert.All(declared.CampaignNames, key => Assert.Same(compiled.Campaign(key), declared.Campaign(key)));
        Assert.All(declared.EncounterSetNames, key => Assert.Same(compiled.EncounterSet(key), declared.EncounterSet(key)));
        Assert.Same(compiled.Areas, declared.Areas);
        Assert.Equal(Setup.Products, compiled.Products);
        Assert.Equal(Setup.Products, declared.Products);
    }
}

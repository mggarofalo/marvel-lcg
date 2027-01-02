using Marvel.Content.Setup;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

public sealed class PowerDrainSetupTests
{
    private static readonly SetupCatalog Setup = SetupCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json")));

    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    [Fact]
    public void ModularRecipeMatchesThePrintedSetAndPhysicalQuantities()
    {
        // Authority: datasets/cards/cards.json identifies this five-face set;
        // the pinned MarvelSDB pack/gob_encounter.json records one each of
        // the five Power Drain cards, one physical copy of each.
        Assert.Equal("Power Drain", Setup.EncounterSetDisplayName("power_drain"));
        Assert.Equal(EncounterSetRole.Modular, Setup.EncounterRole("power_drain"));
        Assert.Equal(["02041", "02042", "02043", "02044", "02045"],
            Setup.EncounterSet("power_drain"));
        Assert.All(Setup.EncounterSet("power_drain"), face =>
        {
            Assert.Equal("gob", Cards.Pack(face));
            Assert.Equal("power_drain", Cards.EncounterSet(face));
        });
    }
}

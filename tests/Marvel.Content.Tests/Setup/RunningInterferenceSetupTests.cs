using Marvel.Content.Setup;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

public sealed class RunningInterferenceSetupTests
{
    [Fact]
    public void TheFiveCopyModularSetIsPrintedAndAProductMissingOneOfItsFacesIsRefused()
    {
        // Generated printed membership and pinned MarvelSDB gob_encounter.json quantities.
        var setup = SetupCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json")));
        var cards = CardCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));
        Assert.Equal("Running Interference", setup.EncounterSetDisplayName("running_interference"));
        Assert.Equal(EncounterSetRole.Modular, setup.EncounterRole("running_interference"));
        Assert.Equal(["02046", "02047", "02048", "02049", "02049"], setup.EncounterSet("running_interference"));
        Assert.All(setup.EncounterSet("running_interference"), face =>
            Assert.Equal("running_interference", cards.EncounterSet(face)));
        // The product holds its whole pack, so a face of it with no ability row refuses the load.
        var refused = Assert.Throws<ArgumentException>(() => ProductAdmission.Admit(setup, cards,
            cards.Faces.Where(face => face != "02049").ToHashSet(StringComparer.Ordinal)));
        Assert.Equal("product 'gob' holds card '02049', which has no ability row", refused.Message);
    }
}

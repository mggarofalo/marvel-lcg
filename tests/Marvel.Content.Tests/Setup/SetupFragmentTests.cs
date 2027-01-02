using System.Text.Json;
using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

/// <summary>
/// Holds the setup reader to its strictness and to how a fragment adds to a dataset. Both are
/// the engine's choice: a key the engine does not read is refused, and a fragment only adds.
/// </summary>
public sealed class SetupFragmentTests
{
    private static readonly string Shipped =
        File.ReadAllText(Path.Combine(RepositoryPaths.Root, "datasets", "setup", "setup.json"));

    [Fact]
    public void AFragmentAddsItsRowsAfterTheDatasetsAndMayLeaveSectionsOut()
    {
        var alone = SetupCatalog.Parse(Shipped);

        var merged = SetupCatalog.Parse(Shipped,
        [
            """{ "encounter_sets": { "added_set": { "name": "Added", "role": "modular", "encounters": ["01109"] } } }""",
            """{ "products": { "added_product": { "name": "Added", "faces": ["01109"] } } }""",
            "{}",
        ]);

        Assert.Equal([.. alone.EncounterSetNames, "added_set"], merged.EncounterSetNames);
        Assert.Equal(alone.CampaignNames, merged.CampaignNames);
        Assert.Equal(alone.HeroNames, merged.HeroNames);
        Assert.Equal([.. alone.Products.Select(product => product.Id), "added_product"], merged.Products.Select(product => product.Id));
        Assert.Equal(["01109"], merged.EncounterSet("added_set"));
    }

    [Theory]
    [InlineData("""{ "note": "hello" }""", "a setup fragment has unknown key 'note'")]
    [InlineData("""{ "counts": {} }""", "a setup fragment has unknown key 'counts'")]
    [InlineData("[]", "a setup fragment is an object")]
    [InlineData("""{ "campaigns": [] }""", "the setup dataset has no 'campaigns' object")]
    [InlineData("""{ "encounter_sets": { "standard": { "name": "S", "role": "standard", "encounters": [] } } }""",
        "duplicate encounter set identity 'standard'")]
    [InlineData("""{ "products": { "core": { "name": "Core", "faces": ["01109"] } } }""", "duplicate product identity 'core'")]
    [InlineData("""{ "encounter_sets": { "x": { "name": "X", "role": "modular", "encounters": [], "note": "n" } } }""",
        "encounter set 'x' has unknown key 'note'")]
    public void AFragmentThatDoesMoreThanAddIsRefused(string fragment, string message)
    {
        var refused = Assert.Throws<JsonException>(() => SetupCatalog.Parse(Shipped, [fragment]));

        Assert.Equal(message, refused.Message);
    }

    [Fact]
    public void TwoFragmentsDefiningOneRowAreRefused()
    {
        const string fragment =
            """{ "encounter_sets": { "added_set": { "name": "Added", "role": "modular", "encounters": [] } } }""";

        var refused = Assert.Throws<JsonException>(() => SetupCatalog.Parse(Shipped, [fragment, fragment]));

        Assert.Equal("duplicate encounter set identity 'added_set'", refused.Message);
    }

    [Theory]
    [InlineData("campaigns", "rhino", "campaign 'rhino' has unknown key 'notes'")]
    [InlineData("heroes", "spider_man", "hero 'spider_man' has unknown key 'notes'")]
    [InlineData("encounter_sets", "standard", "encounter set 'standard' has unknown key 'notes'")]
    public void ARowOfTheDatasetWithAKeyTheEngineDoesNotReadIsRefused(string section, string key, string message)
    {
        var document = JsonNode.Parse(Shipped)!;
        document[section]![key]!["notes"] = new JsonObject();

        var refused = Assert.Throws<JsonException>(() => SetupCatalog.Parse(document.ToJsonString()));

        Assert.Equal(message, refused.Message);
    }

    [Fact]
    public void TheOneUnreadKeyOfAScenarioRowMaySayNothing()
    {
        var document = JsonNode.Parse(Shipped)!;
        document["campaigns"]!["rhino"]!["campaign_log"] = new JsonObject { ["note"] = "read me" };

        var refused = Assert.Throws<JsonException>(() => SetupCatalog.Parse(document.ToJsonString()));

        Assert.Equal("campaign 'rhino' has a 'campaign_log' that is not an empty object", refused.Message);
    }

    [Fact]
    public void TheDatasetItselfStillNeedsEverySection()
    {
        var document = JsonNode.Parse(Shipped)!.AsObject();
        document.Remove("heroes");

        var refused = Assert.Throws<JsonException>(() => SetupCatalog.Parse(document.ToJsonString()));

        Assert.Equal("the setup dataset has no 'heroes' object", refused.Message);
    }
}

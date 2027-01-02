using System.Text.Json;
using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

/// <summary>The <c>products</c> block of the setup dataset: what it accepts, what it refuses, and what it offers.</summary>
/// <remarks>
/// The schema and every rule here are the engine's choice (<c>docs/setup-dataset.md</c>);
/// no rulebook clause says what a product is. Each declaration is written into a copy of
/// the shipped dataset in memory.
/// </remarks>
public sealed class SetupProductTests
{
    private static readonly string SetupText = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly CardCatalog Cards =
        CardCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    // The rows the shipped dataset defines and no shipped product brings.
    private static readonly string[] Unbrought =
    [
        "kang", "kang_expert", "brotherhood_of_badoon", "brotherhood_of_badoon_expert",
        "ronan_the_accuser", "ronan_the_accuser_expert", "nebula", "nebula_expert",
        "ship_command", "temporal", "anachronauts", "mot",
    ];

    [Fact]
    public void TheShippedProductsHoldTogetherAndLeaveExactlyTheUnbroughtRowsOut()
    {
        var all = SetupCatalog.Parse(SetupText);
        var offered = ProductAdmission.Admit(all, Cards, AuthoredCards.Book.Authored);

        Assert.Equal(
            Unbrought.Order(StringComparer.Ordinal),
            all.CampaignNames.Except(offered.Setup.CampaignNames)
                .Concat(all.EncounterSetNames.Except(offered.Setup.EncounterSetNames))
                .Concat(all.HeroNames.Except(offered.Setup.HeroNames)).Order(StringComparer.Ordinal));
        Assert.NotNull(offered.Campaign);
    }

    [Fact]
    public void ARowNoProductBringsIsNotOfferedThoughEveryFaceItNamesIsAuthored()
    {
        // Kang's rows name only faces that have ability rows, so nothing but the absence of a
        // product keeps them out.
        var all = SetupCatalog.Parse(SetupText);
        var kang = all.Campaign("kang");
        Assert.All(
            kang.Villain.Concat(kang.Schemes).Concat(kang.Encounters).SelectMany(spec => spec.Split(',')),
            face => Assert.Contains(face, AuthoredCards.Book.Authored));

        var offered = ProductAdmission.Admit(all, Cards, AuthoredCards.Book.Authored);

        Assert.DoesNotContain("kang", offered.Setup.CampaignNames);
        Assert.DoesNotContain(kang.Villain[0], offered.Playable);
    }

    [Fact]
    public void AProductBringsItsRowsAndHoldsItsFaces()
    {
        var offered = Admit(products =>
        {
            products.Add("temporal", new JsonObject
            {
                ["name"] = "Temporal",
                ["faces"] = Faces(SetupCatalog.Parse(SetupText).EncounterSet("temporal")),
                ["encounter_sets"] = new JsonArray("temporal"),
            });
        });

        Assert.Contains("temporal", offered.Setup.EncounterSetNames);
        Assert.Contains(SetupCatalog.Parse(SetupText).EncounterSet("temporal")[0], offered.Playable);
    }

    [Fact]
    public void APackCodeHoldsEveryFaceTheCataloguePrintsWithIt()
    {
        var offered = Admit(_ => { });

        Assert.All(Cards.Faces.Where(face => Cards.Pack(face) == "cap"), face => Assert.Contains(face, offered.Playable));
        // A pack no product names is held only face by face.
        var listed = SetupCatalog.Parse(SetupText).Products.SelectMany(product => product.Faces).ToHashSet(StringComparer.Ordinal);
        Assert.Equal(
            listed.Order(StringComparer.Ordinal),
            Cards.Faces.Where(face => Cards.Pack(face) == "gmw" && offered.Playable.Contains(face)));
    }

    [Fact]
    public void AHeldFaceWithNoAbilityRowIsRefused()
    {
        var authored = AuthoredCards.Book.Authored.Where(face => face != "03010").ToHashSet(StringComparer.Ordinal);

        var refused = Assert.Throws<ArgumentException>(
            () => ProductAdmission.Admit(SetupCatalog.Parse(SetupText), Cards, authored));

        Assert.Equal("product 'cap' holds card '03010', which has no ability row", refused.Message);
    }

    [Fact]
    public void AHeldFaceWithNoCardRowIsRefused()
    {
        var refused = Assert.Throws<ArgumentException>(
            () => Admit(products => products["power_stone"]!["faces"]!.AsArray().Add("no_such_card")));

        Assert.Equal("product 'power_stone' holds card 'no_such_card', which has no card row", refused.Message);
    }

    [Fact]
    public void APackCodeThatPrintsNoCardIsRefused()
    {
        var refused = Assert.Throws<ArgumentException>(
            () => Admit(products => products["cap"]!["packs"]!.AsArray().Add("no_such_pack")));

        Assert.Equal("product 'cap' names pack 'no_such_pack', which prints no card", refused.Message);
    }

    [Theory]
    [InlineData("groot", "16029a", "card '16029a' is held twice, by product 'groot' and product 'rocket_raccoon'")]
    [InlineData("power_stone", "01001a", "card '01001a' is held twice, by product 'core' and product 'power_stone'")]
    public void AFaceHeldTwiceIsRefused(string product, string face, string message)
    {
        var refused = Assert.Throws<ArgumentException>(
            () => Admit(products => products[product]!["faces"]!.AsArray().Add(face)));

        Assert.Equal(message, refused.Message);
    }

    [Theory]
    [InlineData("heroes", "thor", "hero 'thor' is brought twice, by product 'cap' and product 'thor'")]
    [InlineData("campaigns", "rhino", "campaign 'rhino' is brought twice, by product 'core' and product 'cap'")]
    [InlineData("encounter_sets", "standard", "encounter set 'standard' is brought twice, by product 'core' and product 'cap'")]
    public void AKeyBroughtTwiceIsRefused(string section, string key, string message)
    {
        var refused = Assert.Throws<ArgumentException>(() => Admit(products => Append(products["cap"]!, section, key)));

        Assert.Equal(message, refused.Message);
    }

    [Theory]
    [InlineData("heroes", "hero")]
    [InlineData("campaigns", "campaign")]
    [InlineData("encounter_sets", "encounter set")]
    public void ABroughtKeyTheDatasetDoesNotDefineIsRefused(string section, string what)
    {
        var refused = Assert.Throws<ArgumentException>(() => Admit(products => Append(products["cap"]!, section, "nobody")));

        Assert.Equal($"product 'cap' brings {what} 'nobody', which the setup dataset does not define", refused.Message);
    }

    [Fact]
    public void ABroughtKeyIsLookedUpInItsOwnSectionOnly()
    {
        // `thor` is a hero key; bringing it as a scenario names nothing.
        Assert.Throws<ArgumentException>(() => Admit(products => Append(products["cap"]!, "campaigns", "thor")));
    }

    [Fact]
    public void ABroughtRowNamingAFaceNoProductHoldsIsRefused()
    {
        // Groot's starter names 16002; without it the product brings a row it does not cover.
        var refused = Assert.Throws<ArgumentException>(() => Admit(products => Remove(products["groot"]!, "faces", "16002")));

        Assert.Equal("card '16002' is outside the admitted executable content", refused.Message);
    }

    [Theory]
    [InlineData("standard", "rhino")] // a fixed set
    [InlineData("bomb_scare", "rhino")] // a recommended modular set
    public void ABroughtRowNamingAnEncounterSetNoProductBringsIsRefused(string set, string scenario)
    {
        var refused = Assert.Throws<ArgumentException>(() => Admit(products => Remove(products["core"]!, "encounter_sets", set)));

        Assert.Equal($"campaign '{scenario}' names encounter set '{set}', which no product brings", refused.Message);
    }

    [Fact]
    public void TheCompiledCampaignIsOfferedOnlyWhenEveryScenarioItNamesIsBrought()
    {
        var offered = Admit(products =>
        {
            var scenarios = products["trors"]!["campaigns"]!.AsArray();
            scenarios.Remove(scenarios.Single(key => key!.GetValue<string>() == "zola_expert"));
        });

        Assert.Null(offered.Campaign);
        Assert.Contains("zola", offered.Setup.CampaignNames);
    }

    [Fact]
    public void TheCompiledCampaignIsOfferedOnlyWhenEveryFaceItNamesIsHeld()
    {
        // The faces the product's rows name, without 04155, a Tech card only the campaign names.
        var named = SetupCatalog.Parse(SetupText);
        string[] keys = ["crossbones", "absorbing_man", "taskmaster", "zola", "red_skull"];
        var offered = Admit(products =>
        {
            var product = products["trors"]!.AsObject();
            product.Remove("packs");
            product["faces"] = new JsonArray([.. Cards.Faces.Where(face => Cards.Pack(face) == "trors" && face != "04155")
                .Select(face => (JsonNode)face)]);
        });

        Assert.Null(offered.Campaign);
        Assert.All(keys, key => Assert.Contains(key, offered.Setup.CampaignNames));
        Assert.NotNull(ProductAdmission.Admit(named, Cards, AuthoredCards.Book.Authored).Campaign);
    }

    [Fact]
    public void TheCompiledCampaignIsOfferedWhetherOrNotItsProductBringsAHero()
    {
        // The rule reads the scenarios brought and the faces held, and no hero row.
        var offered = Admit(products => products["trors"]!.AsObject().Remove("heroes"));

        Assert.NotNull(offered.Campaign);
        Assert.DoesNotContain("hawkeye", offered.Setup.HeroNames);
        Assert.DoesNotContain("spider_woman", offered.Setup.HeroNames);
        Assert.Contains("red_skull_expert", offered.Setup.CampaignNames);
    }

    [Fact]
    public void ADatasetWithNoProductsOffersNothing()
    {
        var setup = JsonNode.Parse(SetupText)!.AsObject();
        setup.Remove("products");

        var offered = ProductAdmission.Admit(SetupCatalog.Parse(setup.ToJsonString()), Cards, AuthoredCards.Book.Authored);

        Assert.Empty(offered.Setup.HeroNames);
        Assert.Empty(offered.Setup.CampaignNames);
        Assert.Empty(offered.Setup.EncounterSetNames);
        Assert.Empty(offered.Playable);
        Assert.Null(offered.Campaign);
    }

    [Theory]
    [InlineData("""{"name": "P", "packs": ["cap"], "status": "reviewed"}""", "product 'p' has unknown key 'status'")]
    [InlineData("""{"name": "P", "packs": ["cap"], "name": "Q"}""", "product 'p' repeats key 'name'")]
    [InlineData("""{"packs": ["cap"]}""", "product 'p' expects a non-empty string 'name'")]
    [InlineData("""{"name": "", "packs": ["cap"]}""", "product 'p' expects a non-empty string 'name'")]
    [InlineData("""{"name": 3, "packs": ["cap"]}""", "product 'p' expects a non-empty string 'name'")]
    [InlineData("""{"name": "P"}""", "product 'p' holds no face: it states neither 'packs' nor 'faces'")]
    [InlineData("""{"name": "P", "heroes": ["thor"]}""", "product 'p' holds no face: it states neither 'packs' nor 'faces'")]
    [InlineData("""{"name": "P", "packs": []}""", "product 'p' expects a non-empty array of non-empty strings 'packs'")]
    [InlineData("""{"name": "P", "packs": "cap"}""", "product 'p' expects a non-empty array of non-empty strings 'packs'")]
    [InlineData("""{"name": "P", "faces": [16149]}""", "product 'p' expects a non-empty array of non-empty strings 'faces'")]
    [InlineData("""{"name": "P", "faces": [""]}""", "product 'p' expects a non-empty array of non-empty strings 'faces'")]
    [InlineData("""{"name": "P", "faces": ["16149", "16149"]}""", "product 'p' repeats an entry of 'faces'")]
    [InlineData("""{"name": "P", "packs": ["cap"], "heroes": ["thor", "thor"]}""", "product 'p' repeats an entry of 'heroes'")]
    [InlineData("""["cap"]""", "product 'p' is not an object")]
    public void AMalformedProductIsRefusedWhenTheDatasetLoads(string product, string message)
    {
        var refused = Assert.Throws<JsonException>(() => SetupCatalog.Parse(Declaring("{\"p\": " + product + "}")));

        Assert.Equal(message, refused.Message);
    }

    [Theory]
    [InlineData("Cap")]
    [InlineData("9lives")]
    [InlineData("_cap")]
    [InlineData("cap-america")]
    [InlineData("cap america")]
    [InlineData("")]
    public void AProductIdOutsideTheGrammarIsRefused(string id)
    {
        var refused = Assert.Throws<JsonException>(
            () => SetupCatalog.Parse(Declaring("{\"" + id + "\": {\"name\": \"P\", \"packs\": [\"cap\"]}}")));

        Assert.StartsWith($"product id '{id}' is not", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AProductIdMayHoldLettersDigitsAndUnderscores()
    {
        var setup = SetupCatalog.Parse(Declaring("""{"a1_b": {"name": "P", "faces": ["16149"]}}"""));

        var product = Assert.Single(setup.Products);
        Assert.Equal(("a1_b", "P"), (product.Id, product.Name));
        Assert.Equal(["16149"], product.Faces);
        Assert.Empty(product.Packs);
        Assert.Empty(product.Heroes);
        Assert.Empty(product.Campaigns);
        Assert.Empty(product.EncounterSets);
    }

    [Theory]
    [InlineData("""{"p": {"name": "P", "packs": ["cap"]}, "p": {"name": "Q", "packs": ["thor"]}}""", "duplicate product identity 'p'")]
    [InlineData("""["p"]""", "expected an object 'products'")]
    public void AMalformedProductsSectionIsRefused(string section, string message)
    {
        var refused = Assert.Throws<JsonException>(() => SetupCatalog.Parse(Declaring(section)));

        Assert.Equal(message, refused.Message);
    }

    [Fact]
    public void ARepeatedProductsSectionIsRefused()
    {
        string text = SetupText[..SetupText.LastIndexOf('}')] + """, "products": {}}""";

        var refused = Assert.Throws<JsonException>(() => SetupCatalog.Parse(text));

        Assert.Equal("the setup dataset repeats key 'products'", refused.Message);
    }

    [Fact]
    public void ProductsAreReadInFileOrderWithEveryListTheyState()
    {
        var products = SetupCatalog.Parse(SetupText).Products;

        Assert.Equal("core", products[0].Id);
        Assert.Equal("Core Set", products[0].Name);
        Assert.Equal(["core"], products[0].Packs);
        Assert.Equal(["spider_man", "captain_marvel", "she_hulk", "iron_man", "black_panther"], products[0].Heroes);
        Assert.Equal(["rhino", "rhino_expert", "klaw", "klaw_expert", "ultron", "ultron_expert"], products[0].Campaigns);
        Assert.Equal("standard", products[0].EncounterSets[0]);
        Assert.Equal("space_pirates", products[^1].Id);
        Assert.Equal(["16138", "16139", "16140", "16141"], products[^1].Faces);
    }

    private static AdmittedProducts Admit(Action<JsonObject> edit)
    {
        var setup = JsonNode.Parse(SetupText)!.AsObject();
        edit(setup["products"]!.AsObject());
        return ProductAdmission.Admit(SetupCatalog.Parse(setup.ToJsonString()), Cards, AuthoredCards.Book.Authored);
    }

    private static string Declaring(string products)
    {
        var setup = JsonNode.Parse(SetupText)!.AsObject();
        setup.Remove("products");
        string text = setup.ToJsonString();
        return text[..text.LastIndexOf('}')] + ", \"products\": " + products + "}";
    }

    private static void Append(JsonNode product, string section, string key)
    {
        if (product[section] is JsonArray list) list.Add(key);
        else product[section] = new JsonArray(key);
    }

    private static void Remove(JsonNode product, string section, string key)
    {
        var list = product[section]!.AsArray();
        list.Remove(list.Single(item => item!.GetValue<string>() == key));
    }

    private static JsonArray Faces(IEnumerable<string> specs) =>
        new([.. specs.SelectMany(spec => spec.Split(',')).Distinct(StringComparer.Ordinal).Select(face => (JsonNode)face)]);
}

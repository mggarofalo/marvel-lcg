using System.Text.Json;
using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

/// <summary>The <c>areas</c> block of the setup dataset: what it accepts, what it refuses, and who brings what.</summary>
/// <remarks>
/// The schema is the engine's choice (<c>docs/setup-dataset.md</c>). Every
/// declaration a test changes is written into a copy of the shipped dataset in
/// memory, in place of the areas that dataset declares.
/// </remarks>
public sealed class SetupAreaTests
{
    private const string Collection = """
        "the_collection": {"name": "The Collection", "rule": "pack:mc16:the-collection", "kind": "pile", "scope": "shared"}
        """;

    private const string SideSchemes = """
        "side_scheme_deck": {"name": "side-scheme deck", "article": "the", "rule": "pack:mc10:side-scheme-deck",
          "kind": "deck", "scope": "shared",
          "discard_pile": {"id": "side_scheme_discard_pile", "name": "side-scheme discard pile", "article": "the",
            "receives": {"type": ["SideScheme"], "owner": "scenario"}}}
        """;

    private const string Invocations = """
        "invocation_deck": {"name": "Invocation deck", "article": "the", "rule": "pack:mc08:the-invocation-deck",
          "kind": "deck", "scope": "identity",
          "discard_pile": {"id": "invocation_discard_pile", "name": "Invocation discard pile", "article": "the",
            "receives": {"set": "doctor_strange_invocation_deck"}}}
        """;

    private static readonly string SetupText = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly string CardsText = File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json"));
    private static readonly CardCatalog Cards = CardCatalog.Parse(CardsText);

    [Fact]
    public void TheShippedDatasetDeclaresTheRiseOfRedSkullDecksAndOnlyTheirScenariosBringThem()
    {
        // pack:mc10:experimental-weapons-deck and pack:mc10:side-scheme-deck define the two decks.
        var setup = SetupCatalog.Parse(SetupText);

        Assert.Equal(["experimental_weapons_deck", "side_scheme_deck"], setup.Areas.All.Select(area => area.Declaration.Id));
        Assert.Null(setup.Areas.Find("experimental_weapons_deck")!.Declaration.DiscardPile);
        Assert.Equal("side_scheme_discard_pile", setup.Areas.Find("side_scheme_deck")!.Declaration.DiscardPile!.Id);
        Assert.Empty(SetupAreaGate.Violations(setup, CardsText));
        foreach (var (scenario, brought) in new (string, string[])[]
        {
            ("crossbones", ["experimental_weapons_deck"]), ("crossbones_expert", ["experimental_weapons_deck"]),
            ("red_skull", ["side_scheme_deck"]), ("red_skull_expert", ["side_scheme_deck"]),
            ("rhino", []), ("absorbing_man", []), ("taskmaster", []), ("zola", []),
        })
        {
            Assert.Equal(brought, ScenarioDealer.Prepare(setup, new DealRequest(scenario, ["doctor_strange"]), Cards)
                .Areas.All.Select(area => area.Declaration.Id));
        }
    }

    [Fact]
    public void ADeckWithItsPileAPileAndAnIdentitysDeckAreRead()
    {
        var setup = Declaring();

        var collection = setup.Areas.Find("the_collection")!;
        Assert.Equal(new AreaDeclaration("the_collection", "The Collection", AreaKind.Pile, AreaScope.Shared), collection.Declaration);
        Assert.Equal("pack:mc16:the-collection", collection.Rule);
        var schemes = setup.Areas.Find("side_scheme_deck")!.Declaration;
        Assert.Equal((AreaKind.Deck, AreaScope.Shared, "the"), (schemes.Kind, schemes.Scope, schemes.Article));
        Assert.Equal("side_scheme_discard_pile", schemes.DiscardPile!.Id);
        Assert.Equal("the", schemes.DiscardPile.Article);
        Assert.Equal([CardKind.EncounterSideScheme], schemes.DiscardPile.Receives.Kinds);
        Assert.True(schemes.DiscardPile.Receives.ScenarioOwned);
        Assert.Null(schemes.DiscardPile.Receives.Set);
        var spells = setup.Areas.Find("invocation_deck")!.Declaration;
        Assert.Equal(AreaScope.Identity, spells.Scope);
        Assert.Equal("doctor_strange_invocation_deck", spells.DiscardPile!.Receives.Set);
        Assert.Null(setup.Areas.Find("side_scheme_discard_pile"));
        Assert.Empty(SetupAreaGate.Violations(setup, CardsText));
    }

    [Fact]
    public void AGameBringsItsScenariosAreasThenItsEncounterSetsThenEachSeats()
    {
        var setup = Declaring();

        var plan = ScenarioDealer.Prepare(
            setup, new DealRequest("red_skull", ["spider_man", "doctor_strange"], ["hydra_patrol"]), Cards);

        Assert.Equal(
            [("side_scheme_deck", -1), ("the_collection", -1), ("invocation_deck", 1)],
            plan.Areas.All.Select(area => (area.Declaration.Id, area.Seat)));
        Assert.NotNull(plan.Areas.Find("side_scheme_discard_pile"));
    }

    [Fact]
    public void AGameBringsOnlyWhatItsOwnParticipantsList()
    {
        var setup = Declaring();

        Assert.Empty(ScenarioDealer.Prepare(setup, new DealRequest("rhino", ["spider_man"]), Cards).Areas.All);
        Assert.Equal(["side_scheme_deck"], ScenarioDealer.Prepare(
            setup, new DealRequest("red_skull", ["spider_man"], []), Cards).Areas.All.Select(area => area.Declaration.Id));
    }

    [Fact]
    public void ASharedAreaTwoParticipantsBringIsOneArea()
    {
        var setup = Declaring(root => Row(root, "encounter_sets", "standard")["areas"] = new JsonArray("side_scheme_deck"));

        var plan = ScenarioDealer.Prepare(setup, new DealRequest("red_skull", ["spider_man"], []), Cards);

        Assert.Equal(["side_scheme_deck"], plan.Areas.All.Select(area => area.Declaration.Id));
    }

    [Fact]
    public void TwoSeatsBringingOneIdentitysAreaIsNotImplemented()
    {
        var setup = Declaring();

        Assert.Throws<RulesNotImplementedException>(() => setup.Areas.Bring([], [["invocation_deck"], ["invocation_deck"]]));
    }

    [Theory]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "pile", "scope": "shared", "in_play": true}""", "unknown key 'in_play'")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "hand", "scope": "shared"}""", "unknown kind 'hand'")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "pile", "scope": "campaign"}""", "unknown scope 'campaign'")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "pile", "scope": "shared", "article": "a"}""", "unknown article 'a'")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "pile"}""", "'scope'")]
    [InlineData("""{"name": "X", "kind": "pile", "scope": "shared"}""", "'rule'")]
    [InlineData("""{"name": "", "rule": "rr:deck", "kind": "pile", "scope": "shared"}""", "'name'")]
    [InlineData("""{"name": "X", "rule": "deck", "kind": "pile", "scope": "shared"}""", "neither an rr: nor a pack: id")]
    [InlineData("""{"name": "the X", "article": "the", "rule": "rr:deck", "kind": "pile", "scope": "shared"}""", "begins with its article")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "deck", "scope": "shared", "discard_pile": {"id": "x_pile", "name": "the Y", "receives": {"owner": "scenario"}}}""", "begins with its article")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "deck", "scope": "shared", "discard_pile": {"id": "x_pile", "name": "Y", "receives": {"type": ["Minion", "Minion"]}}}""", "names a card type twice")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "deck", "scope": "shared", "discard_pile": {"id": "x_pile", "name": "Y", "receives": {"set": 3}}}""", "non-empty string 'set'")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "deck", "scope": "identity", "discard_pile": {"id": "x_pile", "name": "Y", "receives": {"owner": "scenario"}}}""", "cannot take the scenario's")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "deck", "scope": "shared", "face_up": "top"}""", "'face_up', which is not implemented")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "deck", "scope": "shared", "contents": ["01001a"]}""", "'contents', which is not implemented")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "pile", "scope": "shared", "discard_pile": {"id": "x_pile", "name": "Y", "receives": {"owner": "scenario"}}}""", "not a deck")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "deck", "scope": "shared", "discard_pile": {"id": "x_pile", "name": "Y"}}""", "does not state what it receives")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "deck", "scope": "shared", "discard_pile": {"id": "x_pile", "name": "Y", "receives": {}}}""", "states no card it receives")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "deck", "scope": "shared", "discard_pile": {"id": "x_pile", "name": "Y", "receives": {"type": []}}}""", "non-empty array 'type'")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "deck", "scope": "shared", "discard_pile": {"id": "x_pile", "name": "Y", "receives": {"type": ["Gadget"]}}}""", "unknown card type")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "deck", "scope": "shared", "discard_pile": {"id": "x_pile", "name": "Y", "receives": {"owner": "player"}}}""", "unknown 'owner'")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "deck", "scope": "shared", "discard_pile": {"id": "x_pile", "name": "Y", "receives": {"owner": "scenario", "penalty": 1}}}""", "unknown key 'penalty'")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "deck", "scope": "shared", "discard_pile": {"id": "x_pile", "name": "Y", "refill": false, "receives": {"owner": "scenario"}}}""", "unknown key 'refill'")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "deck", "scope": "shared", "discard_pile": {"id": "the_x", "name": "Y", "receives": {"owner": "scenario"}}}""", "brought twice")]
    [InlineData("""{"name": "X", "rule": "rr:deck", "kind": "deck", "scope": "shared", "discard_pile": {"id": "X Pile", "name": "Y", "receives": {"owner": "scenario"}}}""", "not a declared area id")]
    public void AFactTheEngineDoesNotHaveIsRefusedWhenTheDatasetLoads(string declaration, string says)
    {
        var refused = Assert.Throws<JsonException>(() => Declaring(root =>
        {
            root["areas"]!["the_x"] = JsonNode.Parse(declaration);
            Row(root, "campaigns", "rhino")["areas"] = new JsonArray("the_x");
        }));

        Assert.Contains(says, refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnIdOutsideTheGrammarIsRefusedWhenTheDatasetLoads()
    {
        var refused = Assert.Throws<JsonException>(() => Declaring(root =>
            root["areas"]!["The-X"] = JsonNode.Parse("""{"name": "X", "rule": "rr:deck", "kind": "pile", "scope": "shared"}""")));

        Assert.Contains("not a declared area id", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ADeclarationNothingBringsIsRefused()
    {
        var refused = Assert.Throws<JsonException>(() => Declaring(root =>
            Row(root, "encounter_sets", "hydra_patrol").Remove("areas")));

        Assert.Contains("'the_collection' is brought by no", refused.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("campaigns", "rhino", "no_such_area", "undeclared area 'no_such_area'")]
    [InlineData("campaigns", "rhino", "side_scheme_discard_pile", "undeclared area 'side_scheme_discard_pile'")]
    [InlineData("campaigns", "rhino", "invocation_deck", "whose scope is Identity")]
    [InlineData("encounter_sets", "standard", "invocation_deck", "whose scope is Identity")]
    [InlineData("heroes", "spider_man", "the_collection", "whose scope is Shared")]
    public void ADeclarerListsOnlyDeclaredAreasOfItsOwnScope(string section, string row, string id, string says)
    {
        var refused = Assert.Throws<JsonException>(() => Declaring(root =>
            Row(root, section, row)["areas"] = new JsonArray(id)));

        Assert.Contains(says, refused.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"areas": {"the_x": {"in_play": true}}, "areas": {}, "campaigns": {}, "heroes": {}, "encounter_sets": {}}""")]
    [InlineData("""{"campaigns": {}, "heroes": {}, "encounter_sets": {"s": {"name": "S", "role": "modular", "encounters": [], "areas": ["x"], "areas": []}}}""")]
    public void ARepeatedAreasKeyIsRefusedRatherThanReadAsItsLastValue(string dataset)
    {
        var refused = Assert.Throws<JsonException>(() => SetupCatalog.Parse(dataset));

        Assert.Contains("repeats key 'areas'", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ADeclarerListsAnAreaOnce()
    {
        var refused = Assert.Throws<JsonException>(() => Declaring(root =>
            Row(root, "campaigns", "red_skull")["areas"] = new JsonArray("side_scheme_deck", "side_scheme_deck")));

        Assert.Contains("lists a declared area twice", refused.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"areas\": 3")]
    [InlineData("\"areas\": [3]")]
    public void ADeclarersListIsAnArrayOfIds(string areas)
    {
        Assert.Throws<JsonException>(() => Declaring(root =>
            Row(root, "campaigns", "rhino")["areas"] = JsonNode.Parse("{" + areas + "}")!["areas"]!.DeepClone()));
    }

    [Theory]
    [InlineData("""{"name": "The Collection", "rule": "pack:mc16:no-such-entry", "kind": "pile", "scope": "shared"}""", "is not an entry of the vendored rules")]
    [InlineData("""{"name": "The Collection", "rule": "rr:the-collection", "kind": "pile", "scope": "shared"}""", "is not an entry of the vendored rules")]
    [InlineData("""{"name": "The Hoard", "rule": "pack:mc16:the-collection", "kind": "pile", "scope": "shared"}""", "'The Hoard' is printed on no card")]
    [InlineData("""{"name": "side-scheme deck", "article": "the", "rule": "pack:mc10:side-scheme-deck", "kind": "deck", "scope": "shared", "discard_pile": {"id": "x_pile", "name": "side-scheme discard pile", "article": "the", "receives": {"set": "no_such_set"}}}""", "no card prints the set 'no_such_set'")]
    [InlineData("""{"name": "side-scheme deck", "article": "the", "rule": "pack:mc10:side-scheme-deck", "kind": "deck", "scope": "shared", "discard_pile": {"id": "x_pile", "name": "side-scheme trash", "article": "the", "receives": {"owner": "scenario"}}}""", "'the side-scheme trash' is printed on no card")]
    public void TheGateHoldsADeclarationToTheRulesAndTheCards(string declaration, string says)
    {
        var setup = Declaring(root =>
        {
            root["areas"]!["the_x"] = JsonNode.Parse(declaration);
            Row(root, "campaigns", "rhino")["areas"] = new JsonArray("the_x");
        });

        Assert.Contains(SetupAreaGate.Violations(setup, CardsText), line => line.Contains(says, StringComparison.Ordinal));
    }

    private static JsonObject Row(JsonObject root, string section, string name) => root[section]![name]!.AsObject();

    /// <summary>The shipped dataset with its own declarations replaced by three, then changed as a test asks.</summary>
    private static SetupCatalog Declaring(Action<JsonObject>? change = null)
    {
        var root = JsonNode.Parse(SetupText)!.AsObject();
        foreach (var row in root["campaigns"]!.AsObject()) row.Value!.AsObject().Remove("areas");
        root["areas"] = JsonNode.Parse("{" + Collection + "," + SideSchemes + "," + Invocations + "}");
        Row(root, "campaigns", "red_skull")["areas"] = new JsonArray("side_scheme_deck");
        Row(root, "encounter_sets", "hydra_patrol")["areas"] = new JsonArray("the_collection");
        Row(root, "heroes", "doctor_strange")["areas"] = new JsonArray("invocation_deck");
        change?.Invoke(root);
        return SetupCatalog.Parse(root.ToJsonString());
    }
}

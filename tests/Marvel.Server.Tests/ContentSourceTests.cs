using System.Text.Json;
using System.Text.Json.Nodes;
using Marvel.Protocol;
using Marvel.Session;
using Marvel.Tests;
using Xunit;

namespace Marvel.Server.Tests;

/// <summary>
/// Holds the load contract for content added beside the shipped datasets. Every rule here is the
/// engine's choice: sources only add, a source that does not hold up is refused whole and alone,
/// and a game is dealt from the shipped datasets and the sources that game uses, nothing else.
/// </summary>
public sealed class ContentSourceTests : EngineHostTestBase, IDisposable
{
    private static readonly string Fixtures =
        Path.Combine(RepositoryPaths.Root, "tests", "Marvel.Server.Tests", "Fixtures", "Mods");

    private static readonly Lazy<DatasetGameFactory> ShippedOnly = new(() => DatasetGameFactory.Load(RepositoryPaths.Root));

    private static readonly Lazy<DatasetGameFactory> NebulaOnly = new(() =>
    {
        string alone = Path.Combine(Path.GetTempPath(), "marvel-content-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(Path.Combine(alone, "nebula"));
            foreach (string file in Directory.GetFiles(Path.Combine(Fixtures, "nebula")))
                File.Copy(file, Path.Combine(alone, "nebula", Path.GetFileName(file)));
            return DatasetGameFactory.Load(RepositoryPaths.Root, alone);
        }
        finally { Directory.Delete(alone, recursive: true); }
    });

    private readonly string root = Path.Combine(Path.GetTempPath(), "marvel-content-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }

    [Fact]
    public void AContentRootThatIsAbsentEmptyOrHoldsOnlyFilesChangesNothing()
    {
        Assert.Equal(Offer(ShippedOnly.Value), Offer(DatasetGameFactory.Load(RepositoryPaths.Root, root)));
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "notes.txt"), "not content");

        var factory = DatasetGameFactory.Load(RepositoryPaths.Root, root);

        Assert.Empty(factory.RefusedSources);
        Assert.Equal(Offer(ShippedOnly.Value), Offer(factory));
        Assert.Equal(ShippedOnly.Value.Compatibility.Content, factory.Compatibility.Content);
    }

    [Fact]
    public void ASourceIsOfferedAfterTheShippedContentAndDealt()
    {
        var factory = Load("museum", "nebula");

        Assert.Empty(factory.RefusedSources);
        var shipped = ShippedOnly.Value.DiscoverSetup();
        var offered = factory.DiscoverSetup();
        Assert.Equal(shipped.Heroes, offered.Heroes);
        Assert.Equal(
            [.. shipped.Scenarios.Select(scenario => scenario.Key),
                "museum_fixture", "museum_fixture_expert", "nebula", "nebula_expert"],
            offered.Scenarios.Select(scenario => scenario.Key));
        Assert.Equal(
            [.. shipped.ModularSets.Select(set => set.Key), "museum_fixture_set", "ship_command"],
            offered.ModularSets.Select(set => set.Key));
        Assert.Equal(["shipped", "museum", "nebula"], factory.Compatibility.Content.Select(source => source.Source));
        Assert.Equal(shipped.Runtime, offered.Runtime);

        var game = factory.Create(new GameSpecification("museum_fixture", ["spider_man"], null, Seed: 7)).Game;
        Assert.Contains(game.State.Cards, card => card.Faces.Contains("16070"));
    }

    [Fact]
    public void ASaveNamesOnlyTheSourcesItsGameUses()
    {
        var factory = Load("museum", "nebula");

        Assert.Equal(["shipped"], Used(factory, new("rhino", ["spider_man"], null, 7)));
        Assert.Equal(["shipped", "museum"], Used(factory, new("museum_fixture", ["spider_man"], null, 7)));
        Assert.Equal(["shipped", "museum"], Used(factory, new("rhino", ["spider_man"], ["museum_fixture_set"], 7)));
        Assert.Equal(["shipped", "nebula"], Used(factory, new("nebula", ["spider_man"], null, 7)));
        Assert.Equal(
            ["shipped", "museum", "nebula"], Used(factory, new("nebula", ["spider_man"], ["museum_fixture_set"], 7)));
        Assert.Equal(
            ["shipped", "museum", "nebula"],
            factory.CompatibilityOf(
            [
                new("rhino", ["spider_man"], null, 7), new("museum_fixture", ["spider_man"], null, 7),
                new("nebula_expert", ["spider_man"], null, 7),
            ]).Content.Select(source => source.Source));
    }

    [Fact]
    public void AGameMayUseTwoSourcesAtOnce()
    {
        var factory = Load("museum", "nebula");

        var game = factory.Create(new GameSpecification("nebula", ["spider_man"], ["museum_fixture_set"], Seed: 7)).Game;

        Assert.Contains(game.State.Cards, card => card.Faces.Contains("16079"));
    }

    // The kill criterion of the design: a source no game uses must not change a shipped game.
    // The museum source authors faces and offers rows beside the shipped ones; a shipped game
    // dealt with it loaded is the game dealt without it, event for event.
    [Theory]
    [InlineData("rhino", "spider_man", 73u)]
    [InlineData("klaw_expert", "black_panther", 5u)]
    [InlineData("risky_business", "captain_america", 11u)]
    public void ALoadedSourceNoGameUsesDoesNotChangeAShippedGame(string scenario, string hero, uint seed)
    {
        var specification = new GameSpecification(scenario, [hero], null, Seed: seed);

        var alone = ShippedOnly.Value.Create(specification);
        var beside = Load("museum", "nebula").Create(specification);

        Assert.Equal(alone.Game.State.Digest().Canonical(), beside.Game.State.Digest().Canonical());
        Assert.Equal(
            alone.Game.State.Random.Generator.WordsConsumed, beside.Game.State.Random.Generator.WordsConsumed);
        Assert.Equal(
            alone.SetupEvents.Select(item => JournalJson.Event(item).GetRawText()),
            beside.SetupEvents.Select(item => JournalJson.Event(item).GetRawText()));
        Assert.Equal(
            JsonSerializer.Serialize(PromptRecord.From(alone.Game.Pending!), SessionSaveJson.Options),
            JsonSerializer.Serialize(PromptRecord.From(beside.Game.Pending!), SessionSaveJson.Options));
    }

    public static TheoryData<string, string> Broken => new()
    {
        { "a folder name that is not a source id", "not a source id" },
        { "a folder named shipped", "not a source id" },
        { "no dataset file", "neither a setup.json nor an abilities.json" },
        { "a cards.json", "does not read card rows" },
        { "text that is not JSON", "JSON" },
        { "an unknown section", "a setup fragment has unknown key 'notes'" },
        { "an unknown key on a row", "campaign 'museum_fixture' has unknown key 'notes'" },
        { "a shipped scenario row defined again", "duplicate campaign identity 'rhino'" },
        { "a shipped product id used again", "duplicate product identity 'core'" },
        { "a shipped ability row defined again", "card '01094' is authored twice" },
        { "a held face with no ability row", "which has no ability row" },
        { "a held face with no card row", "which has no card row" },
        { "a face a shipped product holds", "is held twice" },
        { "a key a shipped product brings", "campaign 'rhino' is brought twice" },
        { "a row naming a face no product holds", "16079" },
        { "an ability word the engine does not know", "noSuchWord" },
        { "an area a row uses and nothing declares", "no_such_area" },
    };

    [Theory]
    [MemberData(nameof(Broken))]
    public void ABrokenSourceIsRefusedWholeAndAloneWithItsReason(string fault, string reason)
    {
        Copy("nebula");
        string id = Break(fault);

        var factory = DatasetGameFactory.Load(RepositoryPaths.Root, root);

        var refused = Assert.Single(factory.RefusedSources);
        Assert.Equal(id, refused.Source);
        Assert.Contains(reason, refused.Reason, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(["shipped", "nebula"], factory.Compatibility.Content.Select(source => source.Source));
        Assert.Equal(Offer(NebulaOnly.Value), Offer(factory));
    }

    [Fact]
    public void TwoSourcesThatDefineOrOfferTheSameThingAreBothRefusedWhateverOrderTheyAreReadIn()
    {
        Copy("museum");
        Copy("nebula");
        Copy("museum", "copy_of_museum");
        Copy("nebula", "zz_copy_of_nebula");

        var factory = DatasetGameFactory.Load(RepositoryPaths.Root, root);

        Assert.Equal(["shipped"], factory.Compatibility.Content.Select(source => source.Source));
        Assert.Equal(
            ["copy_of_museum", "museum", "nebula", "zz_copy_of_nebula"], factory.RefusedSources.Select(item => item.Source));
        Assert.Contains("content source 'museum' both have", Reason(factory, "copy_of_museum"), StringComparison.Ordinal);
        Assert.Contains("content source 'copy_of_museum' both have", Reason(factory, "museum"), StringComparison.Ordinal);
        Assert.Contains(
            "content source 'zz_copy_of_nebula' both have product 'nebula_fixture'", Reason(factory, "nebula"), StringComparison.Ordinal);
        Assert.Equal(Offer(ShippedOnly.Value), Offer(factory));

        var (sources, unreadable) = ContentSourceReader.Read(root);
        var shipped = ShippedDatasets();
        var forward = ContentLibrary.Load(shipped.Cards, shipped.Setup, shipped.Abilities, sources, unreadable);
        var backward = ContentLibrary.Load(shipped.Cards, shipped.Setup, shipped.Abilities, [.. sources.Reverse()], unreadable);
        Assert.Equal(forward.Refused, backward.Refused);
        Assert.Equal(forward.Added.Keys, backward.Added.Keys);
    }

    [Fact]
    public void ASaveIsRefusedOnlyWhenASourceItsGameUsedIsMissingOrChanged()
    {
        var store = new MemorySessionStore();
        var first = new EngineHost(Load("museum", "nebula"), new SequenceCapabilities("shipped-owner", "museum-owner"), store: store);
        Assert.Null(first.Exchange(EngineRequest.OpenGame("open-1", "shipped-table",
            new GameSpecification("rhino", ["spider_man"], [], Seed: 73))).Error);
        Assert.Null(first.Exchange(EngineRequest.OpenGame("open-2", "museum-table",
            new GameSpecification("museum_fixture", ["spider_man"], null, Seed: 73))).Error);
        Assert.Equal(
            ["shipped", "museum"],
            store.Load().Single(saved => saved.Save.Session.Label == "museum-table")
                .Save.Compatibility.Content.Select(source => source.Source));
        StoredSession[] saved = [.. store.Load()];

        // Another source changes, and one is added: neither game used them.
        File.AppendAllText(Path.Combine(root, "nebula", "setup.json"), "\n");
        Copy("nebula", "later");
        var unrelated = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root, root), store: new FixedSessionStore(saved));
        Assert.Null(unrelated.Exchange(EngineRequest.SyncGame("sync-1", "shipped-table", "shipped-owner")).Error);
        Assert.Null(unrelated.Exchange(EngineRequest.SyncGame("sync-2", "museum-table", "museum-owner")).Error);

        // The source the museum game used changes by one byte.
        File.AppendAllText(Path.Combine(root, "museum", "abilities.json"), "\n");
        var changed = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root, root), store: new FixedSessionStore(saved));
        Assert.Null(changed.Exchange(EngineRequest.SyncGame("sync-3", "shipped-table", "shipped-owner")).Error);
        Assert.Equal("save_incompatible",
            changed.Exchange(EngineRequest.SyncGame("sync-4", "museum-table", "museum-owner")).Error?.Code);

        // The source is removed.
        Directory.Delete(Path.Combine(root, "museum"), recursive: true);
        var missing = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root, root), store: new FixedSessionStore(saved));
        Assert.Null(missing.Exchange(EngineRequest.SyncGame("sync-5", "shipped-table", "shipped-owner")).Error);
        Assert.Equal("save_incompatible",
            missing.Exchange(EngineRequest.SyncGame("sync-6", "museum-table", "museum-owner")).Error?.Code);
    }

    private DatasetGameFactory Load(params string[] mods)
    {
        foreach (string mod in mods) Copy(mod);
        return DatasetGameFactory.Load(RepositoryPaths.Root, root);
    }

    private void Copy(string fixture, string? id = null)
    {
        string target = Path.Combine(root, id ?? fixture);
        if (Directory.Exists(target)) return;
        Directory.CreateDirectory(target);
        foreach (string file in Directory.GetFiles(Path.Combine(Fixtures, fixture)))
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
    }

    // Each fault, as the edit that makes a copy of the museum source broken in that one way.
    private static readonly Dictionary<string, Action<string, string, string>> Faults = new(StringComparer.Ordinal)
    {
        ["a folder name that is not a source id"] = (_, _, _) => { },
        ["a folder named shipped"] = (_, _, _) => { },
        ["no dataset file"] = (folder, setup, abilities) =>
        {
            File.Delete(setup); File.Delete(abilities);
        },
        ["a cards.json"] = (folder, setup, abilities) =>
        {
            File.WriteAllText(Path.Combine(folder, "cards.json"), "{}");
        },
        ["text that is not JSON"] = (folder, setup, abilities) =>
        {
            File.WriteAllText(setup, "{");
        },
        ["an unknown section"] = (folder, setup, abilities) =>
        {
            Edit(setup, node => node["notes"] = "hello");
        },
        ["an unknown key on a row"] = (folder, setup, abilities) =>
        {
            Edit(setup, node => node["campaigns"]!["museum_fixture"]!["notes"] = new JsonObject());
        },
        ["a shipped scenario row defined again"] = (folder, setup, abilities) =>
        {
            Edit(setup, node => node["campaigns"]!["rhino"] = node["campaigns"]!["museum_fixture"]!.DeepClone());
        },
        ["a shipped product id used again"] = (folder, setup, abilities) =>
        {
            Edit(setup, node => node["products"]!["core"] = new JsonObject { ["name"] = "Core", ["faces"] = new JsonArray("16079") });
        },
        ["a shipped ability row defined again"] = (folder, setup, abilities) =>
        {
            Edit(abilities, node => node["cards"]!.AsArray().Add(new JsonObject { ["card"] = "01094", ["abilities"] = new JsonArray() }));
        },
        ["a held face with no ability row"] = (folder, setup, abilities) =>
        {
            File.Delete(abilities);
        },
        ["a held face with no card row"] = (folder, setup, abilities) =>
        {
            Edit(setup, node => node["products"]!["museum_fixture"]!["faces"]!.AsArray().Add("99999"));
        },
        ["a face a shipped product holds"] = (folder, setup, abilities) =>
        {
            Edit(setup, node => node["products"]!["museum_fixture"]!["faces"]!.AsArray().Add("01094"));
        },
        ["a key a shipped product brings"] = (folder, setup, abilities) =>
        {
            Edit(setup, node => node["products"]!["museum_fixture"]!["campaigns"]!.AsArray().Add("rhino"));
        },
        ["a row naming a face no product holds"] = (folder, setup, abilities) =>
        {
            Edit(setup, node =>
                {
                    var faces = node["products"]!["museum_fixture"]!["faces"]!.AsArray();
                    faces.Remove(faces.Single(face => (string)face! == "16079"));
                });
        },
        ["an ability word the engine does not know"] = (folder, setup, abilities) =>
        {
            Edit(abilities, node => node["cards"]![0]!["abilities"] = new JsonArray(new JsonObject
                {
                    ["trigger"] = new JsonObject
                    {
                        ["event"] = "WhenAttackInitiated", ["timing"] = "Interrupt", ["actor"] = "theVillain", ["player"] = "you",
                    },
                    ["effect"] = new JsonObject { ["noSuchWord"] = 1 },
                }));
        },
        ["an area a row uses and nothing declares"] = (folder, setup, abilities) =>
        {
            Edit(setup, node => node["campaigns"]!["museum_fixture"]!["areas"] = new JsonArray("no_such_area"));
        },
    };

    // Writes one broken source beside whatever the root holds and returns its id.
    private string Break(string fault)
    {
        string id = fault switch
        {
            "a folder name that is not a source id" => "Not A Source",
            "a folder named shipped" => "shipped",
            _ => "broken",
        };
        Copy("museum", id);
        string folder = Path.Combine(root, id);
        Faults[fault](folder, Path.Combine(folder, "setup.json"), Path.Combine(folder, "abilities.json"));
        return id;
    }

    private static void Edit(string path, Action<JsonNode> change)
    {
        var node = JsonNode.Parse(File.ReadAllText(path))!;
        change(node);
        File.WriteAllText(path, node.ToJsonString());
    }

    private static string Reason(DatasetGameFactory factory, string source) =>
        factory.RefusedSources.Single(item => item.Source == source).Reason;

    private static string[] Used(DatasetGameFactory factory, SessionSetup game) =>
        [.. factory.CompatibilityOf([game]).Content.Select(source => source.Source)];

    private static string Offer(DatasetGameFactory factory) =>
        JsonSerializer.Serialize(new { Setup = factory.DiscoverSetup(), Decks = factory.DiscoverDecks() });

    private static (Marvel.Content.CardCatalog Cards, string Setup, string Abilities) ShippedDatasets()
    {
        string Read(string dataset, string file) =>
            File.ReadAllText(Path.Combine(RepositoryPaths.Root, "datasets", dataset, file));
        return (Marvel.Content.CardCatalog.Parse(Read("cards", "cards.json")), Read("setup", "setup.json"),
            Read("abilities", "abilities.json"));
    }
}

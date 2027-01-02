using System.Text.Json;
using System.Text.Json.Nodes;
using Marvel.Protocol;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Session;
using Marvel.Tests;
using Xunit;

namespace Marvel.Server.Tests;

/// <summary>
/// Holds the rules for card rows a content source prints beside the shipped card dataset. Every
/// rule is the engine's choice: the rows are read strictly, they only add, and a game that does
/// not use the source is dealt from the shipped catalogue alone.
/// </summary>
public sealed class ContentSourceCardTests : EngineHostTestBase, IDisposable
{
    private static readonly string Fixtures =
        Path.Combine(RepositoryPaths.Root, "tests", "Marvel.Server.Tests", "Fixtures", "Mods");

    private static readonly Lazy<DatasetGameFactory> ShippedOnly = new(() => DatasetGameFactory.Load(RepositoryPaths.Root));

    private readonly string root = Path.Combine(Path.GetTempPath(), "marvel-content-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }

    [Fact]
    public void AHeroWhoseCardsOnlyTheSourcePrintsIsOfferedAfterTheShippedContent()
    {
        var factory = Load("tide");

        Assert.Empty(factory.RefusedSources);
        var shipped = ShippedOnly.Value;
        Assert.Equal(
            [.. shipped.DiscoverSetup().Heroes.Select(hero => hero.Key), "tide"],
            factory.DiscoverSetup().Heroes.Select(hero => hero.Key));
        Assert.Equal(
            shipped.DiscoverSetup().Scenarios.Select(scenario => scenario.Key),
            factory.DiscoverSetup().Scenarios.Select(scenario => scenario.Key));

        var decks = factory.DiscoverDecks();
        var hero = decks.Heroes[^1];
        Assert.Equal(("tide", "Tide"), (hero.Key, hero.Name));
        Assert.Equal(["tide_01a", "tide_01b"], hero.IdentityFaces);
        Assert.Equal(["Tide", "Mara Voss"], hero.Previews.Select(preview => preview.Title));
        Assert.Equal(
            [.. shipped.DiscoverDecks().Cards.Select(card => card.Face), "tide_02", "tide_03", "tide_04", "tide_05", "tide_06", "tide_07", "tide_08"],
            decks.Cards.Select(card => card.Face));
        var ally = decks.Cards.Single(card => card.Face == "tide_02");
        Assert.Equal(("Harbor Pilot", "Osei Brandt", "Ally", "Hero", "2"), (ally.Title, ally.Subtitle, ally.Kind, ally.Aspect, ally.Cost));
        Assert.True(ally.RuntimeSupported);
        Assert.Equal(["SAILOR"], ally.Traits);

        var tide = Assert.Single(factory.Compatibility.Content, source => source.Source == "tide");
        Assert.NotNull(tide.CardsSha256);
    }

    [Fact]
    public void TheCardBrowserShowsTheShippedFacesThenTheFacesSourcesPrint()
    {
        var factory = Load("tide");

        var shipped = Browse(ShippedOnly.Value);
        var browsed = Browse(factory);

        Assert.Equal(shipped, browsed.Take(shipped.Count));
        Assert.Equal(
            ["tide_01a", "tide_01b", "tide_02", "tide_03", "tide_04", "tide_05", "tide_06", "tide_07", "tide_08", "tide_09",
                "tide_10", "tide_11", "tide_12", "tide_13"],
            browsed.Skip(shipped.Count));
    }

    [Fact]
    public void AGameIsDealtFromASourcesCardsAndTheEngineDerivesWhatTheRowsDoNotState()
    {
        var factory = Load("tide");

        var game = factory.Create(new GameSpecification("rhino", ["tide"], null, Seed: 7)).Game;

        var identity = game.State.Cards.Single(card => card.Faces.Contains("tide_01a"));
        Assert.Equal(["tide_01a", "tide_01b"], identity.Faces.Order(StringComparer.Ordinal));
        var facts = game.State.Facts;
        Assert.Equal(11, facts.PrintedValue("tide_01b", "HP", players: 1));
        Assert.Equal(CardKind.AlterEgo, facts.Kind("tide_01b"));
        Assert.Equal(1, facts.ConsequentialDamage("tide_02", "ATK"));
        Assert.Equal(["Uses (2 oil counters)"], facts.Keywords("tide_05"));
        Assert.Equal(["oil"], facts.CounterTypes("tide_05"));
        Assert.Equal("tide_nemesis", facts.EncounterSet("tide_11"));
        Assert.True(facts.IsNemesisMinion("tide_11"));
        Assert.False(facts.PrintedStats("tide_13")["Boost"].SpecialStar);
        Assert.Equal("Tide Tables \u2014 <b>Resource</b>: Generate a [mental] resource. (Limit once per round.)", facts.FormattedText("tide_01b"));
        Assert.Equal(string.Empty, facts.FormattedText("tide_02"));
        Assert.Equal(40, game.State.Cards.Count(card => card.Owner == 0 && card.Faces.Count == 1
            && facts.Kind(card.FaceId) is CardKind.Ally or CardKind.Event or CardKind.Resource or CardKind.Support or CardKind.Upgrade));
        Assert.Contains(game.State.Cards, card => card.FaceId == "tide_09");
        Assert.Contains(game.State.Cards, card => card.FaceId == "01058");
        Assert.Equal(["shipped", "tide"], Used(factory, new("rhino", ["tide"], null, 7)));
        Assert.Equal(["shipped"], Used(factory, new("rhino", ["spider_man"], null, 7)));
    }

    [Fact]
    public void ASourcesCardIsPlayedThroughItsOwnAbilityRowAndMacro()
    {
        var factory = Load("tide");

        // The first seed that leaves a Riptide in hand once the mulligan is declined; which seed does not matter.
        var (game, riptide) = Enumerable.Range(0, 64).Select(seed => KeepingTheOpeningHand(factory, (uint)seed))
            .Select(dealt => (dealt, dealt.Pending!.Affordances.FirstOrDefault(option => option.Label == "Riptide")))
            .First(item => item.Item2 is not null);
        var rhino = game.State.Cards.Single(card => card.FaceId == "01094");
        Assert.Equal("tide_03", game.State.Cards[riptide!.AnchorId].FaceId);

        game.Resolve(new Decision(riptide.Id, riptide.Targets is null ? [] : [rhino.ObjectId]));
        while (game.Pending is { } prompt && rhino.Damage == 0)
        {
            var choice = prompt.Affordances.First(option => option.Targets is null || option.Targets.Legal.Contains(rhino.ObjectId));
            game.Resolve(new Decision(choice.Id, choice.Targets is null ? [] : [rhino.ObjectId]));
        }

        Assert.Equal(2, rhino.Damage);
    }

    // A source a game does not use cannot change that game: it is dealt from the shipped
    // catalogue itself, whatever cards the source prints.
    [Fact]
    public void ASourceThatPrintsCardsDoesNotChangeAGameThatDoesNotUseIt()
    {
        var specification = new GameSpecification("rhino", ["spider_man"], null, Seed: 73);

        var alone = ShippedOnly.Value.Create(specification);
        var beside = Load("tide").Create(specification);

        Assert.Equal(alone.Game.State.Digest().Canonical(), beside.Game.State.Digest().Canonical());
        Assert.Equal(alone.Game.State.Random.Generator.WordsConsumed, beside.Game.State.Random.Generator.WordsConsumed);
        Assert.Equal(
            alone.SetupEvents.Select(item => JournalJson.Event(item).GetRawText()),
            beside.SetupEvents.Select(item => JournalJson.Event(item).GetRawText()));
        Assert.Equal(
            JsonSerializer.Serialize(PromptRecord.From(alone.Game.Pending!), SessionSaveJson.Options),
            JsonSerializer.Serialize(PromptRecord.From(beside.Game.Pending!), SessionSaveJson.Options));
        Assert.Throws<KeyNotFoundException>(() => beside.Game.State.Facts.Title("tide_01a"));
    }

    [Fact]
    public void ASourceOfCardRowsAloneLoadsAndOffersNothing()
    {
        Directory.CreateDirectory(Path.Combine(root, "loose"));
        File.Copy(Path.Combine(Fixtures, "tide", "cards.json"), Path.Combine(root, "loose", "cards.json"));

        var factory = DatasetGameFactory.Load(RepositoryPaths.Root, root);

        Assert.Empty(factory.RefusedSources);
        Assert.Equal(Offer(ShippedOnly.Value), Offer(factory));
        Assert.Equal(["shipped", "loose"], factory.Compatibility.Content.Select(source => source.Source));
        var card = factory.BrowseCards(Browse(ShippedOnly.Value).Count / 200).Cards.Single(card => card.Face == "tide_02");
        Assert.False(card.RuntimeSupported);
    }

    public static TheoryData<string, string> Broken => new()
    {
        { "text that is not JSON", "JSON" },
        { "no cards array", "a card fragment has no 'cards' array" },
        { "an unknown key beside the rows", "a card fragment has unknown key 'notes'" },
        { "an unknown key on a row", "card 'tide_02' has unknown key 'cost'" },
        { "a row with no id", "a card row has no 'card_id'" },
        { "an id that could not sit in a card spec", "card id 'tide,02' is not" },
        { "a row with no name", "card 'tide_02' has no 'name'" },
        { "an empty name", "card 'tide_02' has an empty 'name'" },
        { "a row with no type", "card 'tide_02' has no 'type'" },
        { "a type the engine does not read", "card 'tide_02' has type 'Sidekick'" },
        { "a row with no pack", "card 'tide_02' has no 'pack'" },
        { "a pack that is not a pack code", "card 'tide_02' has pack 'Tide Pack'" },
        { "a pack the shipped dataset prints", "card 'tide_02' names pack 'core', which other content already prints" },
        { "a shipped card id", "duplicate card identity '01094'" },
        { "an id printed twice", "duplicate card identity 'tide_03'" },
        { "a name that is not a string", "card 'tide_02' has a 'name' that is not a string" },
        { "marked-up text and no plain text", "card 'tide_03' has 'text' and no 'text_plain'" },
        { "a trait not in capitals", "card 'tide_02' has trait 'Sailor'" },
        { "traits that are not a list of strings", "card 'tide_02' has a 'traits' that is not a list of strings" },
        { "an attribute the engine does not read", "card 'tide_02' has attribute 'Cots'" },
        { "an attribute that is not a string", "card 'tide_02' has attribute 'Cost' that is not a string" },
        { "attributes that are not an object", "card 'tide_02' has a 'attributes' that is not an object" },
        { "a card linked to a shipped card", "card 'tide_02' is linked to '01001a'" },
        { "a card linked to itself", "card 'tide_02' is linked to 'tide_02'" },
        { "a stat annotation on no stat", "card 'tide_13' has stat annotation 'Bost'" },
        { "a stat annotation fact the engine does not read", "card 'tide_13' has stat annotation 'Boost' with a 'starred'" },
        { "a stat annotation flag that is not a flag", "card 'tide_13' has stat annotation 'Boost' with a 'special_star'" },
        { "a stat annotation with an empty value", "card 'tide_13' has stat annotation 'Boost' with a 'value'" },
        { "a held card with no card row", "which has no ability row" },
    };

    private static readonly Dictionary<string, Action<JsonNode, string>> Faults = new(StringComparer.Ordinal)
    {
        ["text that is not JSON"] = (_, path) => File.WriteAllText(path, "{"),
        ["no cards array"] = (_, path) => File.WriteAllText(path, """{"cards": {}}"""),
        ["an unknown key beside the rows"] = (cards, _) => cards["notes"] = "hello",
        ["an unknown key on a row"] = (cards, _) => Row(cards, "tide_02")["cost"] = "2",
        ["a row with no id"] = (cards, _) => Row(cards, "tide_02").Remove("card_id"),
        ["an id that could not sit in a card spec"] = (cards, _) => Row(cards, "tide_02")["card_id"] = "tide,02",
        ["a row with no name"] = (cards, _) => Row(cards, "tide_02").Remove("name"),
        ["an empty name"] = (cards, _) => Row(cards, "tide_02")["name"] = "",
        ["a row with no type"] = (cards, _) => Row(cards, "tide_02").Remove("type"),
        ["a type the engine does not read"] = (cards, _) => Row(cards, "tide_02")["type"] = "Sidekick",
        ["a row with no pack"] = (cards, _) => Row(cards, "tide_02").Remove("pack"),
        ["a pack that is not a pack code"] = (cards, _) => Row(cards, "tide_02")["pack"] = "Tide Pack",
        ["a pack the shipped dataset prints"] = (cards, _) => Row(cards, "tide_02")["pack"] = "core",
        ["a shipped card id"] = (cards, _) => Row(cards, "tide_02")["card_id"] = "01094",
        ["an id printed twice"] = (cards, _) => Row(cards, "tide_02")["card_id"] = "tide_03",
        ["a name that is not a string"] = (cards, _) => Row(cards, "tide_02")["name"] = 7,
        ["marked-up text and no plain text"] = (cards, _) => Row(cards, "tide_03").Remove("text_plain"),
        ["a trait not in capitals"] = (cards, _) => Row(cards, "tide_02")["traits"] = new JsonArray("Sailor"),
        ["traits that are not a list of strings"] = (cards, _) => Row(cards, "tide_02")["traits"] = new JsonArray(7),
        ["an attribute the engine does not read"] = (cards, _) => Row(cards, "tide_02")["attributes"]!["Cots"] = "2",
        ["an attribute that is not a string"] = (cards, _) => Row(cards, "tide_02")["attributes"]!["Cost"] = 2,
        ["attributes that are not an object"] = (cards, _) => Row(cards, "tide_02")["attributes"] = new JsonArray(),
        ["a card linked to a shipped card"] = (cards, _) => Row(cards, "tide_02")["linked_to"] = new JsonArray("01001a"),
        ["a card linked to itself"] = (cards, _) => Row(cards, "tide_02")["linked_to"] = new JsonArray("tide_02"),
        ["a stat annotation on no stat"] = (cards, _) =>
            Row(cards, "tide_13")["stat_annotations"] = new JsonObject { ["Bost"] = new JsonObject { ["value"] = "2" } },
        ["a stat annotation fact the engine does not read"] = (cards, _) =>
            Row(cards, "tide_13")["stat_annotations"]!["Boost"]!["starred"] = true,
        ["a stat annotation flag that is not a flag"] = (cards, _) =>
            Row(cards, "tide_13")["stat_annotations"]!["Boost"]!["special_star"] = "yes",
        ["a stat annotation with an empty value"] = (cards, _) =>
            Row(cards, "tide_13")["stat_annotations"]!["Boost"]!["value"] = "",
        ["a held card with no card row"] = (cards, _) => cards["cards"]!.AsArray().Add(
            new JsonObject { ["card_id"] = "tide_99", ["name"] = "Unwritten", ["type"] = "Event", ["pack"] = "tide" }),
    };

    [Theory]
    [MemberData(nameof(Broken))]
    public void ASourceWithABrokenCardRowIsRefusedWholeAndAloneWithItsReason(string fault, string reason)
    {
        Copy("nebula");
        Copy("tide", "broken");
        string path = Path.Combine(root, "broken", "cards.json");
        var cards = JsonNode.Parse(File.ReadAllText(path))!;
        File.WriteAllText(path, "");
        Faults[fault](cards, path);
        if (File.ReadAllText(path).Length == 0) File.WriteAllText(path, cards.ToJsonString());

        var factory = DatasetGameFactory.Load(RepositoryPaths.Root, root);

        var refused = Assert.Single(factory.RefusedSources);
        Assert.Equal("broken", refused.Source);
        Assert.Contains(reason, refused.Reason, StringComparison.Ordinal);
        Assert.Equal(["shipped", "nebula"], factory.Compatibility.Content.Select(source => source.Source));
        Assert.DoesNotContain(factory.DiscoverSetup().Heroes, hero => hero.Key == "tide");
    }

    [Fact]
    public void ACardMayBeLinkedToAnotherCardOfItsOwnSource()
    {
        Copy("tide");
        Edit("tide", cards => Row(cards, "tide_06")["linked_to"] = new JsonArray("tide_01a"));

        var factory = DatasetGameFactory.Load(RepositoryPaths.Root, root);

        Assert.Empty(factory.RefusedSources);
        var facts = factory.Create(new GameSpecification("rhino", ["tide"], null, Seed: 7)).Game.State.Facts;
        Assert.Equal(["tide_06"], facts.LinkedCards("tide_01a"));
    }

    [Fact]
    public void TwoSourcesThatPrintOneCardIdOrOnePackCodeAreBothRefused()
    {
        Copy("tide");
        Directory.CreateDirectory(Path.Combine(root, "same_card"));
        File.WriteAllText(Path.Combine(root, "same_card", "cards.json"),
            """{"cards": [{"card_id": "tide_02", "name": "Another Pilot", "type": "Ally", "pack": "elsewhere"}]}""");

        var sameCard = DatasetGameFactory.Load(RepositoryPaths.Root, root);

        Assert.Equal(["same_card", "tide"], sameCard.RefusedSources.Select(item => item.Source));
        Assert.Contains("content source 'tide' both have card 'tide_02'", Reason(sameCard, "same_card"), StringComparison.Ordinal);
        Assert.Contains("content source 'same_card' both have card 'tide_02'", Reason(sameCard, "tide"), StringComparison.Ordinal);

        Directory.Delete(Path.Combine(root, "same_card"), recursive: true);
        Directory.CreateDirectory(Path.Combine(root, "same_pack"));
        File.WriteAllText(Path.Combine(root, "same_pack", "cards.json"),
            """{"cards": [{"card_id": "other_01", "name": "Stowaway", "type": "Ally", "pack": "tide"}]}""");

        var samePack = DatasetGameFactory.Load(RepositoryPaths.Root, root);

        Assert.Equal(["same_pack", "tide"], samePack.RefusedSources.Select(item => item.Source));
        Assert.Contains("content source 'tide' both have pack 'tide'", Reason(samePack, "same_pack"), StringComparison.Ordinal);
        Assert.Equal(Offer(ShippedOnly.Value), Offer(samePack));
    }

    [Fact]
    public void ASaveIsRefusedWhenTheCardRowsItsGameUsedChange()
    {
        var store = new MemorySessionStore();
        var first = new EngineHost(Load("tide"), new SequenceCapabilities("shipped-owner", "tide-owner"), store: store);
        Assert.Null(first.Exchange(EngineRequest.OpenGame("open-1", "shipped-table",
            new GameSpecification("rhino", ["spider_man"], [], Seed: 73))).Error);
        Assert.Null(first.Exchange(EngineRequest.OpenGame("open-2", "tide-table",
            new GameSpecification("rhino", ["tide"], [], Seed: 73))).Error);
        StoredSession[] saved = [.. store.Load()];

        var unchanged = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root, root), store: new FixedSessionStore(saved));
        Assert.Null(unchanged.Exchange(EngineRequest.SyncGame("sync-1", "tide-table", "tide-owner")).Error);

        File.AppendAllText(Path.Combine(root, "tide", "cards.json"), "\n");
        var changed = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root, root), store: new FixedSessionStore(saved));
        Assert.Null(changed.Exchange(EngineRequest.SyncGame("sync-2", "shipped-table", "shipped-owner")).Error);
        Assert.Equal("save_incompatible",
            changed.Exchange(EngineRequest.SyncGame("sync-3", "tide-table", "tide-owner")).Error?.Code);
    }

    private static Game KeepingTheOpeningHand(DatasetGameFactory factory, uint seed)
    {
        var game = factory.Create(new GameSpecification("rhino", ["tide"], null, Seed: seed)).Game;
        game.Resolve(new Decision(Assert.Single(game.Pending!.Affordances, option => option.Verb == "Resolve Mulligans").Id, []));
        return game;
    }

    private DatasetGameFactory Load(params string[] mods)
    {
        foreach (string mod in mods) Copy(mod);
        return DatasetGameFactory.Load(RepositoryPaths.Root, root);
    }

    private void Copy(string fixture, string? id = null)
    {
        string target = Path.Combine(root, id ?? fixture);
        Directory.CreateDirectory(target);
        foreach (string file in Directory.GetFiles(Path.Combine(Fixtures, fixture)))
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
    }

    private void Edit(string source, Action<JsonNode> change)
    {
        string path = Path.Combine(root, source, "cards.json");
        var cards = JsonNode.Parse(File.ReadAllText(path))!;
        change(cards);
        File.WriteAllText(path, cards.ToJsonString());
    }

    private static JsonObject Row(JsonNode cards, string id) =>
        cards["cards"]!.AsArray().Single(row => (string?)row!["card_id"] == id)!.AsObject();

    private static List<string> Browse(DatasetGameFactory factory)
    {
        var faces = new List<string>();
        for (int? page = 0; page is { } next;)
        {
            var read = factory.BrowseCards(next);
            faces.AddRange(read.Cards.Select(card => card.Face));
            page = read.NextPage;
        }

        return faces;
    }

    private static string Reason(DatasetGameFactory factory, string source) =>
        factory.RefusedSources.Single(item => item.Source == source).Reason;

    private static string[] Used(DatasetGameFactory factory, SessionSetup game) =>
        [.. factory.CompatibilityOf([game]).Content.Select(source => source.Source)];

    // What is offered to choose from; the list of refused folders is not an offer.
    private static string Offer(DatasetGameFactory factory) =>
        JsonSerializer.Serialize(new { Setup = factory.DiscoverSetup() with { RefusedContent = [] }, Decks = factory.DiscoverDecks() });
}

using System.Collections.Immutable;
using Marvel.Protocol;
using Marvel.Rules.Setup;
using System.Security.Cryptography;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content;
using Marvel.Content.Setup;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Session;
using Marvel.Rules.Campaign;

namespace Marvel.Server;

/// <summary>Loads the shipped datasets and any content sources beside them, and deals games from them.</summary>
/// <remarks>
/// Each game is dealt from the view of the shipped datasets and the sources
/// that game uses: the sources whose products bring its scenario, its heroes
/// or its modular sets, or hold a card of an explicit deck. Discovery offers
/// the shipped content first, then what each source adds, in ordinal order of
/// source id. The choices are the engine's.
/// </remarks>
public sealed class DatasetGameFactory : ICampaignGameFactory, ISetupDiscovery, IDeckDiscovery
{
    private readonly ContentLibrary content;
    private readonly ImmutableHashSet<string> playable;
    private readonly IReadOnlyList<RefusedContent> refusedContent;
    private IReadOnlyDictionary<string, Dictionary<string, string>> search = new Dictionary<string, Dictionary<string, string>>();

    private DatasetGameFactory(ContentLibrary content, SessionCompatibility compatibility, string? contentRoot)
    {
        this.content = content;
        refusedContent = RefusedContentProjection.From(content.Refused, contentRoot);
        playable = [.. content.Shipped.Playable, .. content.Added.Values.SelectMany(view => view.Playable)];
        CampaignDefinition = content.Shipped.CampaignDefinition;
        Compatibility = compatibility;
    }

    /// <inheritdoc />
    public SessionCompatibility Compatibility { get; }

    /// <summary>The content sources that were not loaded, and why, in ordinal order of name.</summary>
    public IReadOnlyList<RefusedContentSource> RefusedSources => content.Refused;

    /// <inheritdoc />
    public SessionCompatibility CompatibilityOf(IReadOnlyList<SessionSetup> games)
    {
        ArgumentNullException.ThrowIfNull(games);
        return Compatibility.Using(games.Aggregate(
            ImmutableSortedSet<string>.Empty,
            (used, game) => used.Union(Sources(game.Scenario, game.Heroes, game.ModularSets, game.PlayerDecks))));
    }

    /// <inheritdoc />
    public CampaignDefinition? CampaignDefinition { get; }

    /// <inheritdoc />
    public DeckAssessment AssessCampaignDeck(string hero, IReadOnlyList<string> cards, IReadOnlyList<string> bannedAllies) =>
        DeckView(hero, cards).AssessCampaignDeck(hero, cards, bannedAllies);

    /// <summary>Offers campaign deck quantities through the same construction rules as creation.</summary>
    public IReadOnlyDictionary<string, int[]> CampaignDeckQuantities(
        string hero, IReadOnlyList<string> draft, IReadOnlyList<string> bannedAllies) =>
        DeckView(hero, draft).CampaignDeckQuantities(hero, draft, bannedAllies);

    /// <inheritdoc />
    public int CampaignBaseHitPoints(string hero)
    {
        var view = DeckView(hero, []);
        return checked((int)view.Cards.PrintedValue(view.Setup.Hero(hero).Hero.Single().Split(',')[0], "HP", 1));
    }

    /// <inheritdoc />
    public CampaignGameProgress InspectCampaign(Game game) => CampaignInspection.Read(game,
        CampaignDefinition ?? throw new InvalidOperationException("the complete campaign is not admitted"));

    /// <summary>Loads the three datasets beneath <paramref name="dataRoot"/>.</summary>
    public static DatasetGameFactory Load(string dataRoot) => Load(dataRoot, contentRoot: null);

    /// <summary>
    /// Loads the three datasets beneath <paramref name="dataRoot"/>, and each folder of
    /// <paramref name="contentRoot"/> as a source of added content.
    /// </summary>
    /// <remarks>
    /// A shipped dataset that does not load is fatal. A content source that does not load is
    /// refused alone and listed in <see cref="RefusedSources"/>; everything else loads.
    /// </remarks>
    public static DatasetGameFactory Load(string dataRoot, string? contentRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataRoot);
        string root = Path.GetFullPath(dataRoot);
        byte[] setupBytes = ReadBytes(root, "setup", "setup.json");
        byte[] cardBytes = ReadBytes(root, "cards", "cards.json");
        byte[] abilityBytes = ReadBytes(root, "abilities", "abilities.json");
        var (sources, unreadable) = ContentSourceReader.Read(contentRoot);
        var content = ContentLibrary.Load(
            CardCatalog.Parse(System.Text.Encoding.UTF8.GetString(cardBytes)),
            System.Text.Encoding.UTF8.GetString(setupBytes),
            System.Text.Encoding.UTF8.GetString(abilityBytes),
            sources, unreadable);
        return new DatasetGameFactory(
            content,
            new SessionCompatibility(
                EngineBuildIdentity.ProductVersion,
                EngineBuildIdentity.ReplayContract,
                EngineBuildIdentity.RngContract,
                EngineBuildIdentity.StateDigest,
                [
                    new(ContentSourceIdentity.Shipped, Hash(cardBytes), Hash(setupBytes), Hash(abilityBytes)),
                    .. content.Identities,
                ]),
            contentRoot is null ? null : Path.GetFullPath(contentRoot))
        {
            search = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(
                ReadBytes(root, "cards", "search.json"))!,
        };
    }

    /// <inheritdoc />
    public OpenedGame Create(GameSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(specification);
        return content.View(Sources(
            specification.Scenario, specification.Heroes, specification.ModularSets, specification.PlayerDecks))
            .Create(specification);
    }

    /// <summary>Previews a draft against the same content and construction checks used at game creation.</summary>
    public DeckAssessment AssessDeck(string hero, IReadOnlyList<string> draft) => DeckView(hero, draft).AssessDeck(hero, draft);

    /// <inheritdoc />
    public IReadOnlyDictionary<string, int[]> DeckQuantities(string hero, IReadOnlyList<string> draft) =>
        DeckView(hero, draft).DeckQuantities(hero, draft);

    /// <inheritdoc />
    public DeckCatalog DiscoverDecks() => new(
        [.. Offered(view => view.Setup.HeroNames).Select(item => PresentHero(item.View, item.Key))],
        playable.Order(StringComparer.Ordinal).Where(face => content.CardsOf(face).Kind(face) is
            CardKind.Ally or CardKind.Event or CardKind.Resource or CardKind.Support or CardKind.Upgrade)
            .Select(PresentCard).ToArray());

    /// <inheritdoc />
    public DeckCardPage BrowseCards(int page)
    {
        const int pageSize = 200;
        if (page is < 0 or > 1000) throw new ArgumentOutOfRangeException(nameof(page));
        // The shipped faces in code order, then the faces the loaded sources print, in code order.
        IReadOnlyList<string> faces = [.. content.Shipped.Cards.Faces, .. content.AddedFaces];
        int offset = page * pageSize;
        return new(faces.Skip(offset).Take(pageSize).Select(PresentCard).ToArray(),
            offset + pageSize < faces.Count ? page + 1 : null);
    }

    private DeckCard PresentCard(string face)
    {
        var cards = content.CardsOf(face);
        return new(face, cards.Title(face), cards.Kind(face).ToString(),
            cards.Attributes(face).GetValueOrDefault("Class", ""), cards.PrintedTraits(face), cards.Text(face),
            cards.Attributes(face).GetValueOrDefault("Cost"))
        {
            SearchFields = (search.GetValueOrDefault(face) ?? new Dictionary<string, string>()).ToImmutableDictionary(StringComparer.Ordinal),
            RuntimeSupported = playable.Contains(face) && cards.Kind(face) is
                CardKind.Ally or CardKind.Event or CardKind.Resource or CardKind.Support or CardKind.Upgrade,
            Subtitle = cards.Subtitle(face), Preview = Marvel.View.CatalogCardProjection.From(cards, face),
        };
    }

    /// <inheritdoc />
    public SetupChoices DiscoverSetup() => new(
        Heroes:
        [
            .. Offered(view => view.Setup.HeroNames).Select(item =>
                new HeroSetupChoice(item.Key, item.View.Setup.Hero(item.Key).Name)),
        ],
        Scenarios:
        [
            .. Offered(view => view.Setup.CampaignNames).Select(item =>
                ScenarioSetupProjection.Describe(item.Key, item.View.Setup.Campaign(item.Key), item.View.Cards)),
        ],
        ModularSets:
        [
            .. Offered(view => view.Setup.EncounterSetNames)
                .Where(item => ModularEncounterSets.IsModular(item.View.Setup, item.View.Cards, item.Key))
                .Select(item => new ModularSetupChoice(
                    item.Key, item.View.Setup.EncounterSetDisplayName(item.Key))),
        ],
        Runtime: new RuntimeIdentity(
            EngineBuildIdentity.ProductVersion,
            EngineBuildIdentity.Commit,
            Compatibility.ReplayContract,
            Compatibility.RngContract,
            Compatibility.StateDigest,
            EngineProtocol.Version,
            SessionSave.CurrentSchema,
            Compatibility.Shipped.CardsSha256!,
            Compatibility.Shipped.SetupSha256!,
            Compatibility.Shipped.AbilitiesSha256!))
    {
        RefusedContent = refusedContent,
    };

    private static DeckHero PresentHero(ContentView view, string key)
    {
        var hero = view.Setup.Hero(key);
        return new DeckHero(key, hero.Name, hero.Hero.Single().Split(','), hero.HeroDeck,
            [.. hero.HeroDeck, .. hero.PlayerDeck])
        {
            Previews = hero.Hero.Single().Split(',').Select(face => Marvel.View.CatalogCardProjection.From(view.Cards, face)).ToArray(),
        };
    }

    // The shipped view's keys in its order, then what each source adds, in ordinal order of source id.
    private IEnumerable<(ContentView View, string Key)> Offered(Func<ContentView, IEnumerable<string>> keys)
    {
        var shipped = keys(content.Shipped).ToList();
        return shipped.Select(key => (content.Shipped, key)).Concat(content.Added.Values.SelectMany(view =>
            keys(view).Except(shipped, StringComparer.Ordinal).Select(key => (view, key))));
    }

    private ContentView DeckView(string hero, IReadOnlyList<string> draft) =>
        content.View(content.SourcesOf([], [hero], [], draft));

    private ImmutableSortedSet<string> Sources(
        string scenario, IReadOnlyList<string> heroes, IReadOnlyList<string>? modularSets,
        IReadOnlyList<PlayerDeckRecipe>? decks) =>
        content.SourcesOf([scenario], heroes, modularSets ?? [], (decks ?? []).SelectMany(deck => deck?.Cards ?? []));

    private static byte[] ReadBytes(string root, string dataset, string file) =>
        File.ReadAllBytes(Path.Combine(root, "datasets", dataset, file));

    private static string Hash(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
}

using System.Collections.Immutable;
using System.Text.Json;

namespace Marvel.Content.Setup;

/// <summary>
/// Everything a board can be dealt from: scenarios, starter decks, encounter sets.
/// </summary>
/// <remarks>
/// <para>
/// Reads <c>datasets/setup/setup.json</c>. See <c>docs/setup-dataset.md</c>.
/// </para>
/// <para>
/// <b>Names, not paths.</b> A scenario or starter deck is identified by a bare
/// name; the dataset has already resolved every one and recorded any collision,
/// which is why nothing here needs a folder search order.
/// </para>
/// </remarks>
public sealed class SetupCatalog
{
    private readonly IReadOnlyDictionary<string, CampaignSetup> campaigns;
    private readonly IReadOnlyDictionary<string, HeroSetup> heroes;
    private readonly IReadOnlyDictionary<string, EncounterSetSetup> encounterSets;

    private SetupCatalog(
        IReadOnlyDictionary<string, CampaignSetup> campaigns,
        IReadOnlyDictionary<string, HeroSetup> heroes,
        IReadOnlyDictionary<string, EncounterSetSetup> encounterSets)
    {
        this.campaigns = campaigns;
        this.heroes = heroes;
        this.encounterSets = encounterSets;
    }

    /// <summary>The out-of-play places the dataset declares, and which a game brings.</summary>
    public AreaSetupCatalog Areas { get; private init; } = AreaSetupCatalog.Empty;

    /// <summary>The products the dataset declares, in file order: what each holds and brings.</summary>
    public ImmutableArray<ProductSetup> Products { get; private init; } = [];

    /// <summary>The scenarios, by the name the engine resolves them under.</summary>
    public IReadOnlyCollection<string> CampaignNames => (IReadOnlyCollection<string>)campaigns.Keys;

    /// <summary>The starter decks, by hero name.</summary>
    public IReadOnlyCollection<string> HeroNames => (IReadOnlyCollection<string>)heroes.Keys;

    /// <summary>The named encounter sets.</summary>
    public IReadOnlyCollection<string> EncounterSetNames => (IReadOnlyCollection<string>)encounterSets.Keys;

    /// <summary>One scenario.</summary>
    /// <exception cref="KeyNotFoundException">
    /// The dataset has no such name. Deliberately not a null return: a board
    /// dealt one card short is worse than a board not dealt at all.
    /// </exception>
    public CampaignSetup Campaign(string name) => Get(campaigns, name, "campaign");

    /// <summary>One hero's starter deck.</summary>
    /// <exception cref="KeyNotFoundException">The dataset has no such name.</exception>
    public HeroSetup Hero(string name) => Get(heroes, name, "hero");

    /// <summary>One named encounter set's cards, in printed order.</summary>
    /// <exception cref="KeyNotFoundException">The dataset has no such name.</exception>
    public IReadOnlyList<string> EncounterSet(string name) =>
        Get(encounterSets, name, "encounter set").Cards;

    /// <summary>The authored printed name of one encounter set.</summary>
    public string EncounterSetDisplayName(string name) =>
        Get(encounterSets, name, "encounter set").Name;

    /// <summary>The authored classification used by setup selection.</summary>
    public EncounterSetRole EncounterRole(string name) => Get(encounterSets, name, "encounter set").Role;

    /// <summary>The ids of the declared areas one encounter set brings.</summary>
    public IReadOnlyList<string> EncounterSetAreas(string name) =>
        Get(encounterSets, name, "encounter set").Areas;

    /// <summary>The rows with these keys and no others, in dataset order.</summary>
    internal SetupCatalog Only(
        IReadOnlySet<string> campaignKeys, IReadOnlySet<string> heroKeys, IReadOnlySet<string> encounterSetKeys) => new(
        campaigns.Where(item => campaignKeys.Contains(item.Key))
            .ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal),
        heroes.Where(item => heroKeys.Contains(item.Key))
            .ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal),
        encounterSets.Where(item => encounterSetKeys.Contains(item.Key))
            .ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal))
    { Areas = Areas, Products = Products };

    private static T Get<T>(IReadOnlyDictionary<string, T> from, string name, string what)
    {
        ArgumentNullException.ThrowIfNull(name);
        return from.TryGetValue(name, out var found)
            ? found
            : throw new KeyNotFoundException($"no {what} named '{name}' in the setup dataset");
    }

    /// <summary>Parses the canonical <c>setup.json</c> text.</summary>
    /// <exception cref="JsonException">The text is not a setup dataset.</exception>
    public static SetupCatalog Parse(string json) => Parse(json, []);

    /// <summary>Parses a setup dataset and fragments that add to it, such as a mod's, as one catalogue.</summary>
    /// <remarks>
    /// A fragment has any of the five sections and nothing else. The dataset
    /// and its fragments share one namespace in each section, so a row, an
    /// area or a product defined twice is an error, never an override.
    /// </remarks>
    /// <exception cref="JsonException">The text is not a setup dataset, or a fragment is not one.</exception>
    public static SetupCatalog Parse(string json, IReadOnlyList<string> fragments)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(fragments);
        var campaigns = new Dictionary<string, CampaignSetup>(StringComparer.Ordinal);
        var heroes = new Dictionary<string, HeroSetup>(StringComparer.Ordinal);
        var sets = new Dictionary<string, EncounterSetSetup>(StringComparer.Ordinal);
        var declared = ImmutableArray.CreateBuilder<AreaSetup>();
        var products = ImmutableArray.CreateBuilder<ProductSetup>();
        foreach (var (text, fragment) in fragments.Select(text => (text, true)).Prepend((json, false)))
        {
            ArgumentNullException.ThrowIfNull(text);
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            if (fragment) SetupRowKeys.RequireFragment(root);
            foreach (var entry in Section(root, "campaigns", fragment))
            {
                SetupRowKeys.RequireCampaign(entry.Name, entry.Value);
                if (!campaigns.TryAdd(entry.Name, ReadCampaign(entry.Value)))
                    throw new JsonException($"duplicate campaign identity '{entry.Name}'");
            }

            foreach (var entry in Section(root, "heroes", fragment))
            {
                SetupRowKeys.RequireHero(entry.Name, entry.Value);
                if (!heroes.TryAdd(entry.Name, ReadHero(entry.Value)))
                    throw new JsonException($"duplicate hero identity '{entry.Name}'");
            }

            foreach (var entry in Section(root, "encounter_sets", fragment))
            {
                SetupRowKeys.RequireEncounterSet(entry.Name, entry.Value);
                if (!sets.TryAdd(entry.Name, new EncounterSetSetup(
                        Text(entry.Value, "name"), Strings(entry.Value, "encounters"), Role(entry.Value))
                        { Areas = AreaSetupReader.Brought(entry.Value) }))
                    throw new JsonException($"duplicate encounter set identity '{entry.Name}'");
            }

            declared.AddRange(AreaSetupReader.Read(root));
            foreach (var product in ProductSetupReader.Read(root))
            {
                if (products.Any(other => string.Equals(other.Id, product.Id, StringComparison.Ordinal)))
                    throw new JsonException($"duplicate product identity '{product.Id}'");
                products.Add(product);
            }
        }

        var areas = new AreaSetupCatalog(declared.ToImmutable());
        areas.Validate(
            [.. campaigns.Select(item => (item.Key, item.Value.Areas)), .. sets.Select(item => (item.Key, item.Value.Areas))],
            heroes.Select(item => (item.Key, item.Value.Areas)));
        return new SetupCatalog(campaigns, heroes, sets) { Areas = areas, Products = products.ToImmutable() };
    }

    // A fragment may leave a section out; the dataset itself has all three.
    private static IEnumerable<JsonProperty> Section(JsonElement root, string name, bool optional)
    {
        if (!root.TryGetProperty(name, out var section))
        {
            return optional ? [] : throw new JsonException($"the setup dataset has no '{name}' object");
        }

        return section.ValueKind == JsonValueKind.Object
            ? [.. section.EnumerateObject()]
            : throw new JsonException($"the setup dataset has no '{name}' object");
    }

    private static CampaignSetup ReadCampaign(JsonElement element) => new(
        Name: Text(element, "name"),
        Villain: Strings(element, "villain"),
        Expert: Boolean(element, "expert"),
        Challenges: Strings(element, "challenges"),
        Schemes: Strings(element, "schemes"),
        SetAside: Strings(element, "set_aside"),
        Encounters: Strings(element, "encounters"),
        EncounterSets: Strings(element, "encounter_sets"),
        ModularSets: Strings(element, "modular_sets"))
    {
        EncounterGroups = EncounterRecipeReader.Read(element),
        SetupMode = EncounterRecipeReader.Mode(element),
        RemovesHeroObligations = OptionalBoolean(element, "remove_hero_obligations"),
        Areas = AreaSetupReader.Brought(element),
    };

    private static HeroSetup ReadHero(JsonElement element) => new(
        Name: Text(element, "name"),
        Hero: Strings(element, "hero"),
        HeroDeck: Strings(element, "hero_deck"),
        Obligations: Strings(element, "obligations"),
        NemesisSet: Strings(element, "nemesis_set"),
        PlayerDeck: Strings(element, "player_deck"),
        NemesisSetIcon: Text(element, "nemesis_set_icon"))
    {
        AspectRule = AspectRule(element),
        InvocationDeck = ReadInvocationDeck(element),
        Areas = AreaSetupReader.Brought(element),
    };

    private static Marvel.Rules.Setup.InvocationDeckRecipe? ReadInvocationDeck(JsonElement element)
    {
        if (!element.TryGetProperty("invocation_deck", out _)) return null;
        if (element.EnumerateObject().Count(property => property.NameEquals("invocation_deck")) != 1)
            throw new JsonException("duplicate Invocation deck recipe");
        return new(Strings(element, "invocation_deck"));
    }

    private static Marvel.Rules.Setup.DeckAspectRule AspectRule(JsonElement element) =>
        !element.TryGetProperty("aspect_rule", out _) ? Marvel.Rules.Setup.DeckAspectRule.Standard
        : Text(element, "aspect_rule") switch
        {
            "equal_two_aspects" => Marvel.Rules.Setup.DeckAspectRule.EqualTwoAspects,
            _ => throw new JsonException("unknown identity aspect rule"),
        };

    private static string Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()!
            : throw new JsonException($"expected a string '{name}'");

    private static bool Boolean(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value)
        && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean()
            : throw new JsonException($"expected a boolean '{name}'");

    private static bool OptionalBoolean(JsonElement element, string name) =>
        element.TryGetProperty(name, out _) && Boolean(element, name);

    private static EncounterSetRole Role(JsonElement element) => Text(element, "role") switch
    {
        "modular" => EncounterSetRole.Modular,
        "standard" => EncounterSetRole.Standard,
        "expert" => EncounterSetRole.Expert,
        "scenario" => EncounterSetRole.Scenario,
        "nemesis" => EncounterSetRole.Nemesis,
        var role => throw new JsonException($"unknown encounter set role '{role}'"),
    };

    // A missing list is an error rather than an empty one. Every record the
    // emitter writes carries every field its dataclass declares, including the
    // empty ones, so an absent key means the file is not what it claims to be.
    private static ImmutableArray<string> Strings(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException($"expected an array '{name}'");
        }

        var items = new List<string>(value.GetArrayLength());
        foreach (var item in value.EnumerateArray())
        {
            items.Add(item.GetString()
                      ?? throw new JsonException($"'{name}' holds a non-string"));
        }

        // Catalogs are shared across games. Our ingestion contract publishes
        // immutable recipes so callers cannot change another game's setup.
        return items.ToImmutableArray();
    }
}

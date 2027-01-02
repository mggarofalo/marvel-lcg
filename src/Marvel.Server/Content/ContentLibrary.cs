using System.Collections.Concurrent;
using System.Collections.Immutable;
using Marvel.Content;
using Marvel.Session;

namespace Marvel.Server;

/// <summary>The shipped content, every content source loaded beside it, and the view each game is dealt from.</summary>
/// <remarks>
/// <para>
/// The load contract, all of it the engine's choice. The shipped datasets are
/// built alone, and a failure there is fatal. Each source is then built in the
/// view of the shipped datasets and itself: it must parse strictly, its card
/// rows must hold up beside the shipped ones, its book must lower and bind
/// its areas, and its products must hold together, each
/// brought row dealt against the heroes and scenarios of that view. Sources
/// only add: a source that defines, brings or holds what the shipped datasets
/// already do fails in its view. Two sources that define, bring or hold the
/// same thing are both refused.
/// </para>
/// <para>
/// A source that fails is refused whole and alone, with its reason; every
/// other source loads, and the result does not depend on the order the
/// sources were read in.
/// </para>
/// </remarks>
internal sealed class ContentLibrary
{
    private readonly CardCatalog cards;
    private readonly string setup;
    private readonly string abilities;
    private readonly ImmutableSortedDictionary<string, ContentSource> sources;
    private readonly ImmutableDictionary<string, string> owners;
    private readonly ImmutableSortedDictionary<string, CardCatalog> printers;
    private readonly ConcurrentDictionary<string, Lazy<ContentView>> views = new(StringComparer.Ordinal);

    private ContentLibrary(
        CardCatalog cards, string setup, string abilities, ContentView shipped,
        ImmutableSortedDictionary<string, ContentSource> sources,
        ImmutableSortedDictionary<string, ContentView> added,
        ImmutableArray<RefusedContentSource> refused)
    {
        this.cards = cards;
        this.setup = setup;
        this.abilities = abilities;
        this.sources = sources;
        Shipped = shipped;
        Added = added;
        Refused = refused;
        printers = added.Values
            .SelectMany(view => view.Cards.Faces.Where(face => !shipped.Cards.Has(face)).Select(face => (face, view.Cards)))
            .ToImmutableSortedDictionary(item => item.face, item => item.Cards, StringComparer.Ordinal);
        owners = added.SelectMany(view => Offers(shipped, view.Value).Select(offer => (offer, view.Key)))
            .ToImmutableDictionary(item => item.offer, item => item.Key, StringComparer.Ordinal);
    }

    /// <summary>The view of the shipped datasets alone.</summary>
    internal ContentView Shipped { get; }

    /// <summary>Each loaded source's view of the shipped datasets and itself, in ordinal order of source id.</summary>
    internal ImmutableSortedDictionary<string, ContentView> Added { get; }

    /// <summary>The sources that were not loaded, in ordinal order of name.</summary>
    internal ImmutableArray<RefusedContentSource> Refused { get; }

    /// <summary>What a save records of each loaded source, in ordinal order of source id.</summary>
    internal IEnumerable<ContentSourceIdentity> Identities => sources.Values.Select(source => source.Identity);

    /// <summary>The faces the loaded sources print beside the shipped card dataset, in ordinal order.</summary>
    internal IEnumerable<string> AddedFaces => printers.Keys;

    /// <summary>The catalogue that prints a face: the shipped one, or that of the source that added the face.</summary>
    internal CardCatalog CardsOf(string face) => printers.GetValueOrDefault(face, cards);

    /// <summary>Builds the shipped view, then loads every source that holds up beside it.</summary>
    internal static ContentLibrary Load(
        CardCatalog cards, string setup, string abilities,
        IReadOnlyList<ContentSource> candidates, IReadOnlyList<RefusedContentSource> unreadable)
    {
        var shipped = ContentView.Build(cards, [], setup, [], [abilities]);
        var refused = unreadable.ToDictionary(item => item.Source, item => item.Reason, StringComparer.Ordinal);
        var built = new SortedDictionary<string, (ContentSource Source, ContentView View)>(StringComparer.Ordinal);
        foreach (var candidate in candidates)
        {
            try
            {
                built.Add(candidate.Id, (candidate, Build(cards, setup, abilities, [candidate])));
            }
            catch (Exception failure) when (IsContentFailure(failure))
            {
                refused[candidate.Id] = failure.Message;
            }
        }

        // What each source defines or offers is compared across all of them at once, so which
        // of two colliding sources was read first decides nothing: both are refused.
        var claims = built.ToDictionary(
            item => item.Key,
            item => ContentSourceIds.Defined(item.Value.Source).Concat(Offers(shipped, item.Value.View))
                .ToHashSet(StringComparer.Ordinal),
            StringComparer.Ordinal);
        foreach (var (id, claimed) in claims)
        {
            var other = claims.Where(item => item.Key != id && item.Value.Overlaps(claimed))
                .OrderBy(item => item.Key, StringComparer.Ordinal).FirstOrDefault();
            if (other.Key is not null)
            {
                string shared = claimed.Intersect(other.Value, StringComparer.Ordinal).Order(StringComparer.Ordinal).First();
                refused[id] = $"it and content source '{other.Key}' both have {shared}";
            }
        }

        var kept = built.Where(item => !refused.ContainsKey(item.Key)).ToList();
        return new(
            cards, setup, abilities, shipped,
            kept.ToImmutableSortedDictionary(item => item.Key, item => item.Value.Source, StringComparer.Ordinal),
            kept.ToImmutableSortedDictionary(item => item.Key, item => item.Value.View, StringComparer.Ordinal),
            [.. refused.OrderBy(item => item.Key, StringComparer.Ordinal).Select(item => new RefusedContentSource(item.Key, item.Value))]);
    }

    /// <summary>The sources whose products bring these setup rows or hold these faces.</summary>
    internal ImmutableSortedSet<string> SourcesOf(
        IEnumerable<string> campaigns, IEnumerable<string> heroes, IEnumerable<string> encounterSets, IEnumerable<string> faces) =>
        campaigns.Select(Campaign).Concat(heroes.Select(Hero)).Concat(encounterSets.Select(EncounterSet)).Concat(faces.Select(Face))
            .Select(offer => owners.GetValueOrDefault(offer)).OfType<string>().ToImmutableSortedSet(StringComparer.Ordinal);

    /// <summary>The view of the shipped datasets and exactly these sources.</summary>
    /// <exception cref="ArgumentException">The sources do not hold together in one game.</exception>
    internal ContentView View(ImmutableSortedSet<string> used)
    {
        if (used.IsEmpty) return Shipped;
        if (used.Count == 1) return Added[used[0]];
        try
        {
            return views.GetOrAdd(string.Join(',', used), _ => new Lazy<ContentView>(
                () => Build(cards, setup, abilities, [.. used.Select(id => sources[id])]))).Value;
        }
        catch (Exception failure) when (IsContentFailure(failure))
        {
            // The sources were each loaded beside the shipped datasets, never beside each other,
            // so a pairing that does not hold together is first found when a game asks for it.
            throw new ArgumentException(
                $"content sources {string.Join(", ", used.Select(id => $"'{id}'"))} cannot be used in one game: {failure.Message}",
                failure);
        }
    }

    private static ContentView Build(
        CardCatalog cards, string setup, string abilities, IReadOnlyList<ContentSource> sources) =>
        ContentView.Build(
            cards, [.. sources.Select(source => source.Cards).OfType<string>()], setup,
            [.. sources.Select(source => source.Setup).OfType<string>()],
            [abilities, .. sources.Select(source => source.Abilities).OfType<string>()]);

    // Everything the view offers that the shipped view does not.
    private static IEnumerable<string> Offers(ContentView shipped, ContentView view) =>
    [
        .. view.Setup.CampaignNames.Except(shipped.Setup.CampaignNames, StringComparer.Ordinal).Select(Campaign),
        .. view.Setup.HeroNames.Except(shipped.Setup.HeroNames, StringComparer.Ordinal).Select(Hero),
        .. view.Setup.EncounterSetNames.Except(shipped.Setup.EncounterSetNames, StringComparer.Ordinal).Select(EncounterSet),
        .. view.Playable.Except(shipped.Playable).Select(Face),
    ];

    private static string Campaign(string key) => $"the offer of campaign '{key}'";

    private static string Hero(string key) => $"the offer of hero '{key}'";

    private static string EncounterSet(string key) => $"the offer of encounter set '{key}'";

    private static string Face(string face) => $"the holding of card '{face}'";

    // Content that does not load raises many types, from the JSON reader to the trial deals;
    // only a failure of the process itself is not the content's.
    private static bool IsContentFailure(Exception failure) =>
        failure is not (OutOfMemoryException or StackOverflowException or AccessViolationException);
}

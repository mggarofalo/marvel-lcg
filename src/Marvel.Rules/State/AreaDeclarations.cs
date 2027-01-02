using System.Collections.Immutable;

namespace Marvel.Rules.State;

/// <summary>Every declared area one game brings, addressed by id.</summary>
/// <remarks>
/// An id names exactly one place in a world, so a deck's id, its discard pile's
/// id and every other declaration's ids are distinct. The id's spelling is the
/// engine's choice and is part of the state digest's zone grammar
/// (<c>docs/state-digest-v5.md</c>): lowercase letters, digits and underscores,
/// which cannot collide with the <c>:</c> and <c>/</c> the grammar uses.
/// </remarks>
public sealed class AreaDeclarations
{
    private readonly ImmutableDictionary<string, BroughtArea> byId;

    /// <summary>Validates and indexes the areas a game brings.</summary>
    /// <param name="areas">The areas, in the order their declarers are dealt.</param>
    public AreaDeclarations(IEnumerable<BroughtArea> areas)
    {
        ArgumentNullException.ThrowIfNull(areas);
        All = [.. areas];
        var ids = ImmutableDictionary.CreateBuilder<string, BroughtArea>(StringComparer.Ordinal);
        foreach (var area in All)
        {
            Validate(area);
            Add(ids, area.Declaration.Id, area);
            if (area.Declaration.DiscardPile is { } pile)
            {
                Add(ids, pile.Id, area);
            }
        }

        byId = ids.ToImmutable();
    }

    /// <summary>A game that brings no declared area.</summary>
    public static AreaDeclarations Empty => new([]);

    /// <summary>The areas, in the order their declarers are dealt.</summary>
    public ImmutableArray<BroughtArea> All { get; }

    /// <summary>The area an id names, as a deck's own id or its discard pile's; null when the game brings none.</summary>
    /// <param name="id">The id.</param>
    public BroughtArea? Find(string id) => byId.GetValueOrDefault(id);

    // [a-z][a-z0-9_]*
    private static bool IsId(string id) =>
        id.Length > 0 && id[0] is >= 'a' and <= 'z'
        && id.All(letter => letter is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_');

    private static void Validate(BroughtArea area)
    {
        var declaration = area.Declaration;
        if (declaration.Scope == AreaScope.Identity ? area.Seat < 0 : area.Seat != World.Scenario)
        {
            throw new ArgumentException(
                $"declared area '{declaration.Id}' is {declaration.Scope} and cannot sit in play area {area.PlayArea}",
                nameof(area));
        }

        if (declaration.DiscardPile is { Receives.StatesACriterion: false })
        {
            throw new ArgumentException(
                $"the discard pile of declared deck '{declaration.Id}' states no card it receives", nameof(area));
        }

        if (declaration is { Scope: AreaScope.Identity, DiscardPile.Receives.ScenarioOwned: true })
        {
            throw new ArgumentException(
                $"the discard pile of identity area '{declaration.Id}' takes its player's cards and cannot take the scenario's",
                nameof(area));
        }

        if (declaration.Kind == AreaKind.Pile && declaration.DiscardPile is not null)
        {
            throw new ArgumentException(
                $"declared pile '{declaration.Id}' cannot have a discard pile", nameof(area));
        }
    }

    private static void Add(ImmutableDictionary<string, BroughtArea>.Builder ids, string id, BroughtArea area)
    {
        if (id is null || !IsId(id))
        {
            throw new ArgumentException($"'{id}' is not a declared area id", nameof(area));
        }

        if (!ids.TryAdd(id, area))
        {
            throw new ArgumentException($"declared area id '{id}' is brought twice", nameof(area));
        }
    }
}

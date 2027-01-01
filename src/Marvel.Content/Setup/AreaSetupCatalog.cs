using System.Collections.Immutable;
using System.Text.Json;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Content.Setup;

/// <summary>The declared areas of a setup dataset, and which a game brings.</summary>
/// <remarks>
/// A scenario row or an encounter set brings a shared area; a hero brings an
/// identity's. A declaration nothing brings, a list naming an id nothing
/// declares and a scope that does not fit its declarer are refused when the
/// dataset loads. Who may declare what is the engine's choice.
/// </remarks>
public sealed class AreaSetupCatalog
{
    private readonly ImmutableDictionary<string, AreaSetup> byId;

    internal AreaSetupCatalog(ImmutableArray<AreaSetup> areas)
    {
        All = areas;
        try
        {
            // The engine's catalog owns the id grammar and uniqueness; asking it
            // here refuses a bad id when the dataset loads.
            _ = new AreaDeclarations(areas.Select(area => new BroughtArea(
                area.Declaration, area.Declaration.Scope == AreaScope.Identity ? 0 : World.Scenario)));
        }
        catch (ArgumentException refused)
        {
            throw new JsonException(refused.Message, refused);
        }

        byId = areas.ToImmutableDictionary(area => area.Declaration.Id, StringComparer.Ordinal);
    }

    /// <summary>A dataset that declares no area.</summary>
    public static AreaSetupCatalog Empty => new([]);

    /// <summary>Every declaration, in file order.</summary>
    public ImmutableArray<AreaSetup> All { get; }

    /// <summary>The declaration with this id, or null.</summary>
    /// <param name="id">A declared deck's or pile's own id.</param>
    public AreaSetup? Find(string id) => byId.GetValueOrDefault(id);

    /// <summary>The areas one game brings: shared areas in the order their declarers are dealt, then each seat's.</summary>
    /// <remarks>
    /// Two declarers bringing one shared id give one area. Two seats bringing
    /// one identity id raise: <c>rr:unique-icon.3</c> ("players cannot choose
    /// identities that match") makes that unreachable in a legal game.
    /// </remarks>
    /// <param name="shared">The ids the scenario row and then each encounter set bring, in deal order.</param>
    /// <param name="seats">The ids each seat's hero brings, in seat order.</param>
    public AreaDeclarations Bring(IEnumerable<string> shared, IReadOnlyList<IReadOnlyList<string>> seats)
    {
        ArgumentNullException.ThrowIfNull(shared);
        ArgumentNullException.ThrowIfNull(seats);
        var brought = new List<BroughtArea>();
        foreach (string id in shared.Distinct(StringComparer.Ordinal))
        {
            brought.Add(new BroughtArea(Declared(id)));
        }

        for (int seat = 0; seat < seats.Count; seat++)
        {
            foreach (string id in seats[seat])
            {
                if (brought.Any(area => area.Declaration.Id == id))
                {
                    throw new RulesNotImplementedException($"two seats bring the identity's declared area '{id}'");
                }

                brought.Add(new BroughtArea(Declared(id), seat));
            }
        }

        return new AreaDeclarations(brought);
    }

    /// <summary>Refuses declarer lists that do not fit the declarations.</summary>
    /// <param name="shared">Each scenario row's and encounter set's list, with its name.</param>
    /// <param name="identity">Each hero's list, with its name.</param>
    internal void Validate(
        IEnumerable<(string Declarer, IReadOnlyList<string> Areas)> shared,
        IEnumerable<(string Declarer, IReadOnlyList<string> Areas)> identity)
    {
        var brought = new HashSet<string>(StringComparer.Ordinal);
        Check(shared, AreaScope.Shared, brought);
        Check(identity, AreaScope.Identity, brought);
        if (All.FirstOrDefault(area => !brought.Contains(area.Declaration.Id)) is { } unused)
        {
            throw new JsonException($"declared area '{unused.Declaration.Id}' is brought by no scenario, encounter set or hero");
        }
    }

    private void Check(
        IEnumerable<(string Declarer, IReadOnlyList<string> Areas)> declarers, AreaScope scope, HashSet<string> brought)
    {
        foreach (var (declarer, areas) in declarers)
        {
            if (areas.Distinct(StringComparer.Ordinal).Count() != areas.Count)
            {
                throw new JsonException($"'{declarer}' lists a declared area twice");
            }

            foreach (string id in areas)
            {
                var area = Find(id) ?? throw new JsonException($"'{declarer}' brings the undeclared area '{id}'");
                if (area.Declaration.Scope != scope)
                {
                    throw new JsonException(
                        $"'{declarer}' cannot bring declared area '{id}', whose scope is {area.Declaration.Scope}");
                }

                brought.Add(id);
            }
        }
    }

    private AreaDeclaration Declared(string id) =>
        (Find(id) ?? throw new KeyNotFoundException($"no declared area '{id}' in the setup dataset")).Declaration;
}

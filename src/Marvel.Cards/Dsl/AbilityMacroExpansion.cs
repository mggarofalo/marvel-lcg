using System.Collections.Immutable;

namespace Marvel.Cards.Dsl;

/// <summary>Replaces every macro use in one ability with its body, before any of it is lowered.</summary>
/// <remarks>
/// <para>
/// Substitution is on parsed trees, never on text, so an argument stays one
/// subtree wherever its hole sits. An argument is placed as written: a
/// parameter hole inside an argument is the caller's, and it is refused,
/// because no macro is open there.
/// </para>
/// <para>
/// Each argument is first checked by the lowering for its sort, at the use
/// site, so a bad argument is reported where it was written. Whatever the body
/// then lowers to is checked by the ordinary lowering, and a failure inside it
/// names the use site and the path inside the macro (<see cref="Traced"/>).
/// </para>
/// <para>
/// The bounds are ours: uses nest at most <see cref="MaxDepth"/> deep, and one
/// ability expands to at most <see cref="MaxValues"/> values. The largest
/// shipped ability has about a hundred.
/// </para>
/// </remarks>
internal sealed class AbilityMacroExpansion
{
    internal const int MaxDepth = 8;
    internal const int MaxValues = 1024;

    private readonly AbilityMacroLibrary macros;
    private readonly string card;
    private readonly int ability;
    private readonly Dictionary<string, AbilityExpansion> expansions = new(StringComparer.Ordinal);
    private int values;

    private AbilityMacroExpansion(AbilityMacroLibrary macros, string card, int ability)
    {
        this.macros = macros;
        this.card = card;
        this.ability = ability;
    }

    /// <summary>The ability with every use expanded, and which macro each expanded position came from.</summary>
    internal static (CardAbility Ability, ImmutableSortedDictionary<string, AbilityExpansion> Expansions) Expand(
        CardAbility authored, int ordinal, AbilityMacroLibrary macros)
    {
        var expander = new AbilityMacroExpansion(macros, authored.Card, ordinal);
        var expanded = authored with
        {
            Effect = expander.Root(authored.Effect, "effect"),
            Cost = authored.Cost is { } cost ? expander.Root(cost, "cost") : null,
            When = authored.When is { } when ? expander.Root(when, "when") : null,
        };
        return (expanded, expander.expansions.ToImmutableSortedDictionary(StringComparer.Ordinal));
    }

    /// <summary>A lowering failure inside an expansion, restated with the use site and the path inside each macro.</summary>
    internal static AbilityException Traced(
        AbilityException failure, IReadOnlyDictionary<string, AbilityExpansion> expansions)
    {
        if (failure.Location is not { } location || failure.Detail is not { } detail) return failure;
        string[] sites = [.. expansions.Keys.Where(site => Within(location.Path, site)).OrderBy(site => site.Length)];
        if (sites.Length == 0) return failure;
        var trace = sites.Select((site, index) =>
        {
            string end = index + 1 < sites.Length ? sites[index + 1] : location.Path;
            string inside = end.Length > site.Length ? end[(site.Length + 1)..] : "its root";
            return $"in macro '{expansions[site].Macro}' at '{inside}'";
        });
        return new AbilityException(location with { Path = sites[0] }, $"{string.Join(", ", trace)}: {detail}");
    }

    private static bool Within(string path, string site) =>
        path.StartsWith(site, StringComparison.Ordinal) && (path.Length == site.Length || path[site.Length] == '/');

    private AbilityNode Root(AbilityNode node, string path)
    {
        var value = Value(AbilityBookLowering.Syntax(node), path, 0);
        return value is AbilityValue.Map { Entries.Count: 1 }
            ? AbilityNode.Of(value)
            : throw At(path).Error($"a macro expanded this to {AbilityNode.Describe(value)}, which is not a node");
    }

    private AbilityValue Value(AbilityValue value, string path, int depth)
    {
        if (++values > MaxValues)
            throw At(path).Error($"macros expand this ability past {MaxValues} values");
        var at = At(path);
        if (AbilityMacroBodies.Hole(value, at.Error) is { } hole)
            throw at.Error($"refers to the macro parameter '{hole}' outside a macro body");
        if (AbilityMacroBodies.Use(value, at.Child(AbilityMacroLibrary.Use).Error) is { } use)
            return Expand(use.Name, use.Arguments, path, depth);
        return value switch
        {
            AbilityValue.Map map => Rebuilt(map, path, depth),
            AbilityValue.List list => Rebuilt(list, path, depth),
            _ => value,
        };
    }

    private AbilityValue.Map Rebuilt(AbilityValue.Map map, string path, int depth)
    {
        var entries = map.Entries.ToDictionary(
            entry => entry.Key, entry => Value(entry.Value, path + "/" + entry.Key, depth), StringComparer.Ordinal);
        return entries.All(entry => ReferenceEquals(entry.Value, map.Entries[entry.Key])) ? map : new AbilityValue.Map(entries);
    }

    private AbilityValue.List Rebuilt(AbilityValue.List list, string path, int depth)
    {
        AbilityValue[] items = [.. list.Values.Select((item, index) => Value(item, $"{path}/{index}", depth))];
        return items.Where((item, index) => !ReferenceEquals(item, list.Values[index])).Any() ? new AbilityValue.List(items) : list;
    }

    private AbilityValue Expand(string name, AbilityValue arguments, string path, int depth)
    {
        var site = At(path).Child(AbilityMacroLibrary.Use).Child(name);
        if (depth >= MaxDepth) throw site.Error($"macro uses nest more than {MaxDepth} deep");
        var macro = macros.Find(name) ?? throw site.Error($"no macro is named '{name}'");
        var given = Arguments(macro, arguments, site);
        foreach (var (parameter, sort) in macro.Parameters)
        {
            var scratch = new AbilityMacroExpansion(macros, card, ability);
            var argument = site.Child(parameter);
            AbilityMacroArguments.Check(sort, scratch.Value(given[parameter], argument.Path, depth + 1), argument);
        }
        expansions.TryAdd(path, new AbilityExpansion(name,
            macro.Caption is { } caption ? AbilityMacroCaption.Fill(caption, given, site) : null));
        return Value(Substituted(macro.Body, given), path, depth + 1);
    }

    private static IReadOnlyDictionary<string, AbilityValue> Arguments(
        AbilityMacro macro, AbilityValue arguments, AbilityLocation site)
    {
        if (arguments is not AbilityValue.Map map) throw site.Error("expected the macro's arguments by name");
        if (map.Entries.Keys.FirstOrDefault(key => !macro.Parameters.ContainsKey(key)) is { } unknown)
            throw site.Child(unknown).Error($"'{macro.Name}' has no parameter '{unknown}'");
        if (macro.Parameters.Keys.FirstOrDefault(key => !map.Entries.ContainsKey(key)) is { } missing)
            throw site.Child(missing).Error($"missing argument '{missing}'");
        return map.Entries;
    }

    private static AbilityValue Substituted(AbilityValue body, IReadOnlyDictionary<string, AbilityValue> arguments)
    {
        if (AbilityMacroBodies.Hole(body, message => new AbilityException(message)) is { } hole) return arguments[hole];
        return body switch
        {
            AbilityValue.Map map => new AbilityValue.Map(map.Entries.ToDictionary(
                entry => entry.Key, entry => Substituted(entry.Value, arguments), StringComparer.Ordinal)),
            AbilityValue.List list => new AbilityValue.List([.. list.Values.Select(item => Substituted(item, arguments))]),
            _ => body,
        };
    }

    private AbilityLocation At(string path) => new(card, ability, path);
}

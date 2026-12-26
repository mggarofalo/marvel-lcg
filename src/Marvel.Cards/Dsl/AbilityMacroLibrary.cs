using System.Collections.Immutable;
using System.Text.Json;
using static Marvel.Cards.Dsl.AbilityJsonReader;

namespace Marvel.Cards.Dsl;

/// <summary>Every macro a book defines, checked for shape and for recursion when it is read.</summary>
/// <remarks>
/// <para>
/// A book's <c>macros</c> section maps a name to a definition:
/// <c>{"params": {"count": "amount"}, "caption": "…{count}…", "body": {…}}</c>.
/// A call site writes <c>{"use": {"name": {"count": 1}}}</c>. The explicit
/// <c>use</c> keeps macro names out of the kernel's namespace, so a macro can
/// never shadow a word. All of this spelling is ours; no rule names macros.
/// </para>
/// <para>
/// A body may use other macros but never itself, directly or through others:
/// definitions form a directed acyclic graph, and a cycle is a load error.
/// Several fragments, such as a mod beside the shipped book, share one
/// namespace, and a name defined twice is an error rather than an override.
/// </para>
/// </remarks>
public sealed class AbilityMacroLibrary
{
    internal const string Use = "use";
    internal const string Reference = "$";

    private static readonly ImmutableHashSet<string> DefinitionKeys =
        ImmutableHashSet.Create(StringComparer.Ordinal, "note", "params", "caption", "body");

    private AbilityMacroLibrary(ImmutableSortedDictionary<string, AbilityMacro> macros) => Macros = macros;

    /// <summary>A library that defines nothing.</summary>
    public static AbilityMacroLibrary Empty =>
        new(ImmutableSortedDictionary.Create<string, AbilityMacro>(StringComparer.Ordinal));

    /// <summary>Every definition, by name.</summary>
    public ImmutableSortedDictionary<string, AbilityMacro> Macros { get; }

    internal AbilityMacro? Find(string name) => Macros.GetValueOrDefault(name);

    /// <summary>Reads and checks the <c>macros</c> sections of every fragment, in order.</summary>
    internal static AbilityMacroLibrary Read(IEnumerable<JsonElement> sections)
    {
        var macros = ImmutableSortedDictionary.CreateBuilder<string, AbilityMacro>(StringComparer.Ordinal);
        foreach (var section in sections)
        {
            if (section.ValueKind != JsonValueKind.Object)
                throw new AbilityException("'macros' must map each macro name to its definition");
            foreach (var definition in section.EnumerateObject())
            {
                var macro = Definition(definition.Name, definition.Value);
                if (!macros.TryAdd(macro.Name, macro))
                    throw new AbilityException($"macro '{macro.Name}' is defined twice");
            }
        }
        var library = new AbilityMacroLibrary(macros.ToImmutable());
        library.RefuseCycles();
        return library;
    }

    private static AbilityMacro Definition(string name, JsonElement element)
    {
        if (!AbilityMacroBodies.IsName(name)) throw new AbilityException($"macro name '{name}' is not a word");
        string what = $"macro '{name}'";
        if (element.ValueKind != JsonValueKind.Object) throw new AbilityException($"{what} is not a definition");
        Refuse(element, DefinitionKeys, what);
        if (!element.TryGetProperty("body", out var body)) throw new AbilityException($"{what} has no 'body'");
        var parameters = Parameters(element, what);
        var tree = Value(body, name);
        var macro = new AbilityMacro(name, parameters, Caption(element, what, parameters), tree);
        AbilityMacroBodies.Check(macro);
        return macro;
    }

    private static ImmutableSortedDictionary<string, AbilityMacroSort> Parameters(JsonElement element, string what)
    {
        var parameters = ImmutableSortedDictionary.CreateBuilder<string, AbilityMacroSort>(StringComparer.Ordinal);
        if (!element.TryGetProperty("params", out var declared)) return parameters.ToImmutable();
        if (declared.ValueKind != JsonValueKind.Object)
            throw new AbilityException($"{what} must map each parameter to its sort");
        foreach (var parameter in declared.EnumerateObject())
        {
            if (!AbilityMacroBodies.IsName(parameter.Name))
                throw new AbilityException($"{what} parameter '{parameter.Name}' is not a word");
            parameters.Add(parameter.Name, Sort(parameter.Value, $"{what} parameter '{parameter.Name}'"));
        }
        return parameters.ToImmutable();
    }

    private static AbilityMacroSort Sort(JsonElement sort, string what) =>
        (sort.ValueKind == JsonValueKind.String ? sort.GetString() : null) switch
        {
            "amount" => AbilityMacroSort.Amount,
            "condition" => AbilityMacroSort.Condition,
            "selector" => AbilityMacroSort.Selector,
            "effect" => AbilityMacroSort.Effect,
            "duration" => AbilityMacroSort.Duration,
            "word" => AbilityMacroSort.Word,
            "player" => AbilityMacroSort.Player,
            _ => throw new AbilityException(
                $"{what} needs a sort: amount, condition, selector, effect, duration, word or player"),
        };

    private static string? Caption(
        JsonElement element, string what, ImmutableSortedDictionary<string, AbilityMacroSort> parameters)
    {
        if (!element.TryGetProperty("caption", out var caption)) return null;
        string text = caption.ValueKind == JsonValueKind.String && caption.GetString() is { Length: > 0 } written
            ? written : throw new AbilityException($"{what} has a caption that is not nonempty text");
        foreach (string placeholder in AbilityMacroCaption.Placeholders(text, what))
        {
            if (!parameters.TryGetValue(placeholder, out var sort))
                throw new AbilityException($"{what} caption names '{{{placeholder}}}', which is not a parameter");
            if (sort is not (AbilityMacroSort.Amount or AbilityMacroSort.Word or AbilityMacroSort.Player))
                throw new AbilityException(
                    $"{what} caption names '{{{placeholder}}}', whose sort {sort} does not read as text");
        }
        return text;
    }

    // Ordered by name, so the cycle a book reports does not depend on the order it was read in.
    private void RefuseCycles()
    {
        var finished = new HashSet<string>(StringComparer.Ordinal);
        foreach (string name in Macros.Keys) Visit(name, [], finished);
    }

    private void Visit(string name, List<string> path, HashSet<string> finished)
    {
        if (finished.Contains(name)) return;
        int seen = path.IndexOf(name);
        if (seen >= 0)
            throw new AbilityException(
                $"macro '{name}' uses itself: {string.Join(" -> ", path.Skip(seen).Append(name))}");
        path.Add(name);
        foreach (string used in AbilityMacroBodies.Uses(Macros[name].Body))
        {
            if (!Macros.ContainsKey(used))
                throw new AbilityException($"macro '{name}' uses '{used}', which no fragment defines");
            Visit(used, path, finished);
        }
        path.RemoveAt(path.Count - 1);
        finished.Add(name);
    }
}

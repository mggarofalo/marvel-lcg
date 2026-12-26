using System.Collections.Immutable;

namespace Marvel.Cards.Dsl;

/// <summary>Reads a macro body's parameter holes and the macros it uses, without lowering it.</summary>
internal static class AbilityMacroBodies
{
    /// <summary>A macro or parameter name: an ASCII letter, then ASCII letters and digits. Our choice.</summary>
    internal static bool IsName(string text) =>
        text.Length > 0 && char.IsAsciiLetter(text[0]) && text.All(char.IsAsciiLetterOrDigit);

    /// <summary>Holds a body to its declaration: every hole names a parameter, and every parameter is used.</summary>
    internal static void Check(AbilityMacro macro)
    {
        var used = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string hole in Holes(macro.Body))
        {
            if (!macro.Parameters.ContainsKey(hole))
                throw new AbilityException($"macro '{macro.Name}' body refers to '{hole}', which is not a parameter");
            used.Add(hole);
        }
        if (macro.Parameters.Keys.FirstOrDefault(name => !used.Contains(name)) is { } unused)
            throw new AbilityException($"macro '{macro.Name}' never uses its parameter '{unused}'");
    }

    /// <summary>The parameter a value is a hole for, or null when it is not a hole.</summary>
    internal static string? Hole(AbilityValue value, Func<string, AbilityException> malformed) =>
        value is AbilityValue.Map { Entries.Count: 1 } map && map.Entries.TryGetValue(AbilityMacroLibrary.Reference, out var name)
            ? name is AbilityValue.Word { Value: var text } && IsName(text)
                ? text : throw malformed("a parameter reference is {\"$\": name}")
            : null;

    /// <summary>The use a value is, as the macro's name and its arguments, or null when it is not a use.</summary>
    internal static (string Name, AbilityValue Arguments)? Use(AbilityValue value, Func<string, AbilityException> malformed)
    {
        if (value is not AbilityValue.Map { Entries.Count: 1 } map
            || !map.Entries.TryGetValue(AbilityMacroLibrary.Use, out var call)) return null;
        if (call is not AbilityValue.Map { Entries.Count: 1 } named)
            throw malformed("a use names one macro and its arguments: {\"use\": {name: {…}}}");
        var (name, arguments) = named.Entries.First();
        return (name, arguments);
    }

    /// <summary>Every macro a body uses, in tree order.</summary>
    internal static IEnumerable<string> Uses(AbilityValue body) =>
        Walk(body).Select(value => Use(value, Malformed)?.Name).OfType<string>();

    private static IEnumerable<string> Holes(AbilityValue body) =>
        Walk(body).Select(value => Hole(value, Malformed)).OfType<string>();

    private static AbilityException Malformed(string message) => new($"a macro body is malformed: {message}");

    private static IEnumerable<AbilityValue> Walk(AbilityValue value)
    {
        yield return value;
        ImmutableArray<AbilityValue> children = value switch
        {
            AbilityValue.Map map => [.. map.Entries.Values],
            AbilityValue.List list => [.. list.Values],
            _ => [],
        };
        foreach (var child in children)
        {
            foreach (var descendant in Walk(child)) yield return descendant;
        }
    }
}

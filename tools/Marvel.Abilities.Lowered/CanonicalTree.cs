using System.Collections;
using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Marvel.Abilities.Lowered;

/// <summary>
/// Writes a lowered ability value as deterministic, indented text.
/// </summary>
/// <remarks>
/// <para>
/// <b>What is written is the stored state, not what a member computes.</b> An
/// engine object is written as its type name and every instance field, public
/// or not, sorted by name with the compiler's backing-field spelling removed.
/// A record's positional and <c>init</c> members are fields, so a new member
/// joins the text without anyone remembering to add it here. A computed
/// property is left out, because it is derived from fields that are written.
/// </para>
/// <para>
/// <b>Order is the value's own where it has one, and imposed where it has
/// none.</b> A list keeps its order, because a sequence of effects resolves in
/// it. A dictionary or set is written sorted by the text of its keys or
/// elements, because its enumeration order is not part of its value.
/// </para>
/// <para>
/// <b>Anything not recognised is refused.</b> A value written by a guessed
/// rule, such as <c>ToString()</c> on a type that prints only its name, would
/// let two different programs share one text, which is the one failure this
/// form exists to prevent. Floating point is refused too: no engine value
/// holds it.
/// </para>
/// <para>
/// The layout itself is an engine choice: two spaces of indentation, one
/// member per line, strings in JSON escaping, so a line diff of two texts
/// reads as a diff of two trees.
/// </para>
/// </remarks>
internal static class CanonicalTree
{
    private const string EngineNamespace = "Marvel.";

    // Relaxed escaping keeps a quote or a printed dash readable in a diff.
    private static readonly JsonSerializerOptions Strings = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The canonical text of one value.</summary>
    public static string Write(object? value)
    {
        var text = new StringBuilder();
        Append(text, value, 0, new HashSet<object>(ReferenceEqualityComparer.Instance));
        return text.ToString();
    }

    private static void Append(StringBuilder text, object? value, int depth, HashSet<object> open)
    {
        if (Scalar(value) is { } scalar)
        {
            text.Append(scalar);
            return;
        }

        var type = value!.GetType();
        if (IsDefaultArray(type, value))
        {
            text.Append("default");
            return;
        }

        if (!type.IsValueType && !open.Add(value))
        {
            throw new InvalidOperationException($"a lowered value of type {type} contains itself");
        }

        AppendComposite(text, value, type, depth, open);
        if (!type.IsValueType) open.Remove(value);
    }

    private static string? Scalar(object? value) => value switch
    {
        null => "null",
        string word => JsonSerializer.Serialize(word, Strings),
        char letter => JsonSerializer.Serialize(letter.ToString(), Strings),
        bool flag => flag ? "true" : "false",
        Enum member => $"{TypeName(member.GetType())}.{member}",
        float or double or decimal or Delegate => throw Unsupported(value.GetType()),
        IFormattable number when value.GetType().IsPrimitive => number.ToString(null, CultureInfo.InvariantCulture),
        _ => null,
    };

    private static void AppendComposite(StringBuilder text, object value, Type type, int depth, HashSet<object> open)
    {
        if (value is IDictionary dictionary) AppendDictionary(text, dictionary, depth, open);
        else if (IsSet(type)) AppendItems(text, Sorted((IEnumerable)value, depth, open), depth);
        else if (value is IEnumerable items) AppendItems(text, Written(items, depth, open), depth);
        else if (IsKeyValuePair(type)) AppendPair(text, value, depth, open);
        else if (type.FullName?.StartsWith(EngineNamespace, StringComparison.Ordinal) is true) AppendObject(text, value, depth, open);
        else throw Unsupported(type);
    }

    // A default ImmutableArray throws when enumerated, and is a different value from an empty one.
    private static bool IsDefaultArray(Type type, object value) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ImmutableArray<>)
        && (bool)type.GetProperty(nameof(ImmutableArray<int>.IsDefault))!.GetValue(value)!;

    private static void AppendObject(StringBuilder text, object value, int depth, HashSet<object> open)
    {
        var fields = Fields(value.GetType());
        text.Append(TypeName(value.GetType()));
        if (fields.Count == 0)
        {
            text.Append(" {}");
            return;
        }

        text.Append(" {\n");
        foreach (var (name, field) in fields)
        {
            Indent(text, depth + 1).Append(name).Append(": ");
            Append(text, field.GetValue(value), depth + 1, open);
            text.Append('\n');
        }

        Indent(text, depth).Append('}');
    }

    private static void AppendDictionary(StringBuilder text, IDictionary dictionary, int depth, HashSet<object> open)
    {
        var entries = new List<string>();
        foreach (DictionaryEntry entry in dictionary)
        {
            var line = new StringBuilder();
            Append(line, entry.Key, depth + 1, open);
            line.Append(": ");
            Append(line, entry.Value, depth + 1, open);
            entries.Add(line.ToString());
        }

        entries.Sort(StringComparer.Ordinal);
        AppendItems(text, entries, depth, '{', '}');
    }

    private static void AppendPair(StringBuilder text, object pair, int depth, HashSet<object> open)
    {
        var type = pair.GetType();
        Append(text, type.GetProperty("Key")!.GetValue(pair), depth, open);
        text.Append(": ");
        Append(text, type.GetProperty("Value")!.GetValue(pair), depth, open);
    }

    private static void AppendItems(StringBuilder text, List<string> items, int depth, char open = '[', char close = ']')
    {
        if (items.Count == 0)
        {
            text.Append(open).Append(close);
            return;
        }

        text.Append(open).Append('\n');
        foreach (string item in items)
        {
            Indent(text, depth + 1).Append(item).Append('\n');
        }

        Indent(text, depth).Append(close);
    }

    private static List<string> Written(IEnumerable items, int depth, HashSet<object> open)
    {
        var written = new List<string>();
        foreach (object? item in items)
        {
            var line = new StringBuilder();
            Append(line, item, depth + 1, open);
            written.Add(line.ToString());
        }

        return written;
    }

    private static List<string> Sorted(IEnumerable items, int depth, HashSet<object> open)
    {
        var written = Written(items, depth, open);
        written.Sort(StringComparer.Ordinal);
        return written;
    }

    private static List<(string Name, FieldInfo Field)> Fields(Type type)
    {
        var fields = new List<(string, FieldInfo)>();
        for (var level = type; level is not null && level != typeof(object); level = level.BaseType)
        {
            foreach (var field in level.GetFields(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                fields.Add((MemberName(field.Name), field));
            }
        }

        fields.Sort((left, right) => StringComparer.Ordinal.Compare(left.Item1, right.Item1));
        return fields;
    }

    // `<Amount>k__BackingField` is how the compiler names the field behind `Amount`.
    private static string MemberName(string field) =>
        field.StartsWith('<') && field.IndexOf('>', StringComparison.Ordinal) is var end and > 0
            ? field[1..end]
            : field;

    private static bool IsSet(Type type) =>
        type.GetInterfaces().Any(contract => contract.IsGenericType
            && (contract.GetGenericTypeDefinition() == typeof(ISet<>)
                || contract.GetGenericTypeDefinition() == typeof(IReadOnlySet<>)));

    private static bool IsKeyValuePair(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>);

    // A nested type is written with its containing types, `AbilityEffect.Sequence`,
    // since the nested name alone is shared by several families.
    private static string TypeName(Type type) =>
        type.DeclaringType is { } outer ? $"{TypeName(outer)}.{type.Name}" : type.Name;

    private static StringBuilder Indent(StringBuilder text, int depth) => text.Append(' ', depth * 2);

    private static NotSupportedException Unsupported(Type type) =>
        new($"no canonical form for a lowered value of type {type}");
}

using System.Collections.Frozen;
using System.Text.Json;

namespace Marvel.Session;

/// <summary>The stored spelling of a closed ledger value: its member name in snake case.</summary>
/// <remarks>
/// Ledger choice: renaming a member changes the save format, so each ledger
/// enum names its members after the spelling the schema stores.
/// </remarks>
internal static class StoredSpelling<T>
    where T : struct, Enum
{
    private static readonly FrozenDictionary<T, string> Spellings = Enum.GetValues<T>()
        .ToFrozenDictionary(value => value, value =>
            JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString()));

    private static readonly FrozenDictionary<string, T> Values = Spellings
        .ToFrozenDictionary(pair => pair.Value, pair => pair.Key, StringComparer.Ordinal);

    /// <summary>Whether <paramref name="value"/> is one of the declared members.</summary>
    public static bool Defined(T value) => Spellings.ContainsKey(value);

    /// <summary>The exact stored spelling of a declared member.</summary>
    public static string Of(T value) => Spellings.TryGetValue(value, out string? spelling)
        ? spelling
        : throw new ArgumentOutOfRangeException(nameof(value), value, $"{typeof(T).Name} is not a declared value");

    /// <summary>The member an exact stored spelling names, or none.</summary>
    public static bool TryRead(string spelling, out T value) => Values.TryGetValue(spelling, out value);
}

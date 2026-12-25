using System.Collections.Immutable;

namespace Marvel.Abilities.Lowered;

/// <summary>Which faces' lowered programs differ between two sets of digests.</summary>
/// <param name="Changed">Faces present in both whose digest differs.</param>
/// <param name="Added">Faces present only in the current program.</param>
/// <param name="Removed">Faces present only in the recorded digests.</param>
internal sealed record FaceChanges(
    ImmutableArray<string> Changed, ImmutableArray<string> Added, ImmutableArray<string> Removed)
{
    /// <summary>Whether no face differs.</summary>
    public bool None => Changed.IsEmpty && Added.IsEmpty && Removed.IsEmpty;

    /// <summary>Compares recorded digests with current ones.</summary>
    public static FaceChanges Between(
        IReadOnlyDictionary<string, string> recorded, IReadOnlyDictionary<string, string> current)
    {
        ArgumentNullException.ThrowIfNull(recorded);
        ArgumentNullException.ThrowIfNull(current);
        return new(
            [.. current.Keys.Where(face => recorded.TryGetValue(face, out var digest)
                && !string.Equals(digest, current[face], StringComparison.Ordinal)).Order(StringComparer.Ordinal)],
            [.. current.Keys.Where(face => !recorded.ContainsKey(face)).Order(StringComparer.Ordinal)],
            [.. recorded.Keys.Where(face => !current.ContainsKey(face)).Order(StringComparer.Ordinal)]);
    }

    /// <summary>One line per kind of difference, naming each face.</summary>
    public override string ToString() =>
        string.Join('\n', new[] { ("changed", Changed), ("added", Added), ("removed", Removed) }
            .Where(kind => !kind.Item2.IsEmpty)
            .Select(kind => $"{kind.Item1}: {string.Join(' ', kind.Item2)}"));
}

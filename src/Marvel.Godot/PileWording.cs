namespace Marvel.Godot;

/// <summary>The words every pile control uses for its kind and its count.</summary>
/// <remarks>
/// The rulebook is silent on how a client labels a pile, so these spellings are our choice. They
/// hold two promises: a count agrees with its noun ("1 card", "2 cards"), and every empty pile
/// shows the same face, its kind over "Empty".
/// </remarks>
internal static class PileWording
{
    internal const string Empty = "Empty";

    /// <summary>"Discard" for a discard pile, otherwise "Deck".</summary>
    internal static string Kind(string zone) =>
        zone.Contains("Discard", StringComparison.Ordinal) ? "Discard" : "Deck";

    /// <summary>A count for an accessible name or tooltip: "empty", "1 card" or "N cards".</summary>
    internal static string Cards(int count) => count switch
    {
        0 => "empty",
        1 => "1 card",
        _ => $"{count} cards",
    };

    /// <summary>The tooltip of a pile whose cards the viewer may not see.</summary>
    internal static string Concealed(int count) => count == 1 ? "1 concealed card" : $"{count} concealed cards";

    /// <summary>A compact count beside a pile's name, as in a menu row: the number, or "Empty".</summary>
    internal static string Compact(int count) => count == 0 ? Empty : $"{count}";

    /// <summary>The face of an empty pile: its kind over "Empty".</summary>
    internal static string EmptyFace(string kind) => $"{kind}\n{Empty}";

    /// <summary>The face of a named pile, inline or stacked for a narrow upright pile.</summary>
    /// <remarks>An empty pile takes the same two-line face as every other empty pile.</remarks>
    internal static string NamedFace(string kind, int count, bool stacked) =>
        count == 0 ? EmptyFace(kind) : stacked ? $"{count}\n{kind}" : $"{kind} · {count}";

    /// <summary>A pile's accessible name and tooltip: its title and how many cards it holds.</summary>
    internal static string Named(string title, int count) => $"{title} · {Cards(count)}";
}

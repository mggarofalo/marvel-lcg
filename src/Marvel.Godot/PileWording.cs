namespace Marvel.Godot;

/// <summary>The words every pile control uses for its kind and its count.</summary>
/// <remarks>
/// The rulebook is silent on how a client labels a pile, so these spellings are our choice. They
/// hold two promises: a count agrees with its noun ("1 card", "2 cards"), and a pile face always
/// names its kind. A face with room for two lines puts the kind over "Empty"; a one-line face keeps
/// its "Kind · N" pattern, so an empty one reads "Discard · 0".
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
    /// <remarks>
    /// An inline pile has one line, too narrow for its kind beside "Empty", so an empty one keeps
    /// its kind and shows "0"; its accessible name and tooltip say "empty" in words.
    /// </remarks>
    internal static string NamedFace(string kind, int count, bool stacked) => (count, stacked) switch
    {
        (0, true) => EmptyFace(kind),
        (_, true) => $"{count}\n{kind}",
        _ => $"{kind} · {count}",
    };

    /// <summary>A pile's accessible name and tooltip: its title and how many cards it holds.</summary>
    internal static string Named(string title, int count) => $"{title} · {Cards(count)}";
}

namespace Marvel.Cards.Run;

/// <summary>Turns the plural noun phrase a set is named by into the phrase for one of its cards.</summary>
/// <remarks>
/// A set's phrase is ours ("enemies that can be attacked", "heroes and allies"),
/// so its nouns follow the few English plurals this vocabulary uses: the
/// first plural word is the head, and a head joined to a second plural by
/// "and" or "or" names either of them. The wording is ours.
/// </remarks>
internal static class AbilityNounPhrase
{
    /// <summary>The phrase for one card: "enemy that can be attacked", "hero or ally".</summary>
    internal static string Singular(string plural)
    {
        string[] words = plural.Split(' ');
        int head = Array.FindIndex(words, IsPlural);
        if (head < 0) return plural;
        words[head] = One(words[head]);
        if (head + 2 < words.Length && words[head + 1] is "and" or "or" && IsPlural(words[head + 2]))
        {
            words[head + 1] = "or";
            words[head + 2] = One(words[head + 2]);
        }
        return string.Join(' ', words);
    }

    /// <summary>The singular head noun of a plural phrase, with a second joined noun: "enemy", "hero or ally"; null without one.</summary>
    internal static string? Head(string plural)
    {
        string[] words = Singular(plural).Split(' ');
        string[] original = plural.Split(' ');
        int head = Array.FindIndex(original, IsPlural);
        if (head < 0) return null;
        return head + 2 < words.Length && words[head + 1] == "or" && original[head + 1] is "and" or "or"
            ? $"{words[head]} or {words[head + 2]}" : words[head];
    }

    // "status", "this", "us" end in s without being plural.
    private static bool IsPlural(string word) =>
        word.Length > 3 && word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal)
        && !word.EndsWith("us", StringComparison.Ordinal) && word != "this";

    private static string One(string word) => word switch
    {
        _ when word.EndsWith("ies", StringComparison.Ordinal) => word[..^3] + "y",
        _ when word.EndsWith("oes", StringComparison.Ordinal) => word[..^2],
        _ => word[..^1],
    };
}

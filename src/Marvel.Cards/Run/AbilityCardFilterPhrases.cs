using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>How a description names what a general card selector selects.</summary>
/// <remarks>The wording is ours: each criterion adds the words printed text uses for it.</remarks>
internal static class AbilityCardFilterPhrases
{
    /// <summary>One selected card, without an article, as an effect names its recipient: "upgrade or support".</summary>
    /// <remarks>A named kind carries the sentence alone; "you control" stays only on a bare "card".</remarks>
    internal static string Singular(AbilityCardFilter filter) =>
        Phrase(filter.Kinds.IsEmpty ? filter : filter with { ControlledByYou = false, OwnedByYou = false }, plural: false);

    /// <summary>One selected card with its article: "an upgrade you control", "another scheme".</summary>
    internal static string Indefinite(AbilityCardFilter filter)
    {
        string phrase = Phrase(filter, plural: false);
        if (filter.Except is not null) return "an" + phrase;
        return ("aeiou".Contains(phrase[0]) ? "an " : "a ") + phrase;
    }

    /// <summary>One chosen card, for a choice: the selected card, or "in play" when nothing else qualifies it.</summary>
    internal static string Candidate(AbilityCardFilter filter) =>
        Indefinite(filter) + (Qualifier(filter) is null ? " in play" : "");

    /// <summary>Every selected card: "all upgrades you control".</summary>
    internal static string Every(AbilityCardFilter filter) => "all " + Phrase(filter, plural: true);

    private static string Phrase(AbilityCardFilter filter, bool plural)
    {
        var words = new List<string>();
        if (filter.Except is not null) words.Add("other");
        if (filter.Trait is { } trait) words.Add(trait.Replace('_', ' '));
        if (filter.NotTrait is { } notTrait) words.Add("non-" + notTrait.Replace('_', ' '));
        words.Add(filter.Kinds.IsEmpty
            ? plural ? "cards" : "card"
            : string.Join(" or ", filter.Kinds.Select(kind => Noun(kind, plural))));
        if (filter.Title is { } title) words.Add($"titled {title}");
        if (Qualifier(filter) is { } qualifier) words.Add(qualifier);
        return string.Join(' ', words);
    }

    private static string? Qualifier(AbilityCardFilter filter) =>
        filter.ControlledByYou ? "you control" : filter.OwnedByYou ? "you own" : null;

    private static string Noun(CardKind kind, bool plural) => (kind, plural) switch
    {
        (CardKind.Ally, true) => "allies",
        (CardKind.AlterEgo, false) => "alter-ego",
        (CardKind.AlterEgo, true) => "alter-egos",
        (_, false) => kind.ToString().ToLowerInvariant(),
        (_, true) => kind.ToString().ToLowerInvariant() + "s",
    };
}

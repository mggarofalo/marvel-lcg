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
        Indefinite(filter) + (Qualifier(filter) is null && !filter.OutOfPlay ? " in play" : "");

    /// <summary>What one selected card is, by its kinds alone: "enemy", "upgrade or support"; null for any card.</summary>
    internal static string? Noun(AbilityCardFilter filter) =>
        filter.Kinds.IsEmpty ? null : string.Join(" or ", Nouns(filter.Kinds));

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
            : string.Join(" or ", Nouns(filter.Kinds).Select(noun => plural ? Plural(noun) : noun)));
        if (filter.Title is { } title) words.Add($"titled {title}");
        // A card outside play is named by where it is: "an ally in your deck or your discard pile".
        if (filter.OutOfPlay) words.Add("in " + string.Join(" or ", filter.Areas.Select(AbilitySelectionPhrase.Area)));
        if (Qualifier(filter) is { } qualifier) words.Add(qualifier);
        return string.Join(' ', words);
    }

    private static string? Qualifier(AbilityCardFilter filter) => filter switch
    {
        { ControlledByYou: true } => "you control",
        { OwnedByYou: true } => "you own",
        { EngagedWith: AbilityPlayer.You } => "engaged with you",
        { EngagedWith: AbilityPlayer.ChosenPlayer } => "engaged with the chosen player",
        _ => null,
    };

    // rr:enemy: villains and minions are enemies. rr:scheme-card-type: main and side schemes are schemes.
    private static IEnumerable<string> Nouns(IReadOnlyCollection<CardKind> kinds)
    {
        if (kinds.Count == 2 && kinds.Contains(CardKind.EncounterVillain) && kinds.Contains(CardKind.Minion))
            return ["enemy"];
        if (kinds.Count == 2 && kinds.Contains(CardKind.MainScheme) && kinds.Contains(CardKind.EncounterSideScheme))
            return ["scheme"];
        return kinds.Select(Noun);
    }

    private static string Noun(CardKind kind) => kind switch
    {
        CardKind.AlterEgo => "alter-ego",
        CardKind.EncounterVillain => "villain",
        CardKind.MainScheme => "main scheme",
        CardKind.EncounterSideScheme => "side scheme",
        _ => kind.ToString().ToLowerInvariant(),
    };

    private static string Plural(string noun) => noun switch
    {
        "ally" => "allies",
        "enemy" => "enemies",
        "hero" => "heroes",
        _ => noun + "s",
    };
}

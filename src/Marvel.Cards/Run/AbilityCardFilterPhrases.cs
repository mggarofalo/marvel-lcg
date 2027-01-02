using System.Collections.Immutable;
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
        YourCharacters(filter) ? "character"
        : Phrase(filter.Kinds.IsEmpty ? filter : filter with { ControlledByYou = false, OwnedByYou = false }, plural: false);

    /// <summary>One selected card with its article: "an upgrade you control", "another scheme".</summary>
    internal static string Indefinite(AbilityCardFilter filter)
    {
        string phrase = Phrase(filter, plural: false);
        if (Another(filter)) return "an" + phrase;
        return ("aeiouAEIOU".Contains(phrase[0]) ? "an " : "a ") + phrase;
    }

    /// <summary>One chosen card, for a choice: the selected card, or "in play" when nothing else qualifies it.</summary>
    internal static string Candidate(AbilityCardFilter filter) =>
        Indefinite(filter) + (Qualifier(filter) is null && !filter.OutOfPlay ? " in play" : "");

    /// <summary>What one selected card is, by its kinds alone: "enemy", "upgrade or support"; null for any card.</summary>
    internal static string? Noun(AbilityCardFilter filter) =>
        filter.Kinds.IsEmpty ? null : string.Join(" or ", Nouns(filter));

    /// <summary>Every selected card: "all upgrades you control".</summary>
    internal static string Every(AbilityCardFilter filter) => "all " + Phrase(filter, plural: true);

    private static string Phrase(AbilityCardFilter filter, bool plural)
    {
        var words = new List<string>();
        if (Another(filter)) words.Add("other");
        if (filter.FaceUp is { } faceUp) words.Add(faceUp ? "faceup" : "facedown");
        words.AddRange(Qualities(filter));
        words.Add(filter.Kinds.IsEmpty
            ? (OnCharacters(filter) ? "status " : "") + (plural ? "cards" : "card")
            : string.Join(" or ", Nouns(filter).Select(noun => plural ? Plural(noun) : noun)));
        words.AddRange(Printed(filter));
        words.AddRange(Place(filter));
        if (filter.Except is AbilityCardSelection.Receipt receipt) words.Add($"not {AbilityReceipts.Word(receipt.Of)} this way");
        return string.Join(' ', words);
    }

    // What the card is, before its noun: "Justice", "AERIAL", "non-ELITE", "suit form".
    private static IEnumerable<string> Qualities(AbilityCardFilter filter)
    {
        if (!filter.Classes.IsEmpty) yield return Classes(filter.Classes);
        if (filter.Trait is { } trait) yield return trait.Replace('_', ' ');
        if (filter.NotTrait is { } notTrait) yield return "non-" + notTrait.Replace('_', ' ');
        if (filter.Form is { } form) yield return form + " form";
    }

    // Where the card is and whose it is, after its noun. A card outside play is named by where it
    // is: "an ally in your deck or your discard pile"; the cards beneath a card by that card:
    // "cards beneath this card".
    private static IEnumerable<string> Place(AbilityCardFilter filter)
    {
        if (filter is { Areas: [AbilitySearchArea.Beneath], AttachedTo: { } above })
        {
            yield return "beneath " + AbilitySelectionPhrase.Of(above);
            filter = filter with { AttachedTo = null };
        }
        // rr:status-cards places a status card "on that character", so the cards there are named that way.
        else if (OnCharacters(filter)) yield return "on a character";
        else if (filter.OutOfPlay) yield return "in " + string.Join(" or ", filter.Areas.Select(area => area == AbilitySearchArea.Declared ? filter.DeclaredArea!.Phrase : AbilitySelectionPhrase.Area(area)));
        if (Qualifier(filter) is { } qualifier) yield return qualifier;
    }

    // One card left out reads "another"; the cards of a receipt are named after the noun.
    private static bool Another(AbilityCardFilter filter) => filter.Except is not (null or AbilityCardSelection.Receipt);

    private static bool OnCharacters(AbilityCardFilter filter) => filter.Areas is [AbilitySearchArea.StatusCards];

    // "with at least 6 printed hit points", "with at least 1 printed energy resource", "with a printed cost of at least 2".
    private static string Value(AbilityCardValueCriterion value)
    {
        string least = value.AtLeast.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return value.Field switch
        {
            AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Cost } => $"with a printed cost of at least {least}",
            AbilityStatistic.Printed => $"with at least {least} printed {(value.Matching is { } type ? AbilityValuePhrase.Resource(type[0]) + " " : "")}resource{(value.AtLeast == 1 ? "" : "s")}",
            AbilityStatistic.Characteristic field => $"with at least {least} printed {AbilityValuePhrase.Stat(field.Field)}",
            _ => throw new InvalidOperationException("Unknown compiled value criterion"),
        };
    }

    // What the card prints or is a copy of, after its noun: "titled Mjolnir", "from the Rocket set".
    private static IEnumerable<string> Printed(AbilityCardFilter filter)
    {
        if (filter.Title is { } title) yield return $"titled {title}";
        if (filter.Set is { } set) yield return $"from the {SetName(set)} set";
        if (filter.Resource is { } resource) yield return $"that prints {AbilityValuePhrase.Count(1, AbilityValuePhrase.Resource(resource) + " resource")}";
        if (filter.Value is { } value) yield return Value(value);
        foreach (var relation in filter.Relations) yield return Relation(relation);
    }

    private static string? Qualifier(AbilityCardFilter filter) => filter switch
    {
        { ControlledByYou: true, AttachedTo: { } host } => $"you control attached to {AbilitySelectionPhrase.Of(host)}",
        { ControlledByYou: true } => "you control",
        { OwnedByYou: true } => "you own",
        { EngagedWith: AbilityPlayer.You } => "engaged with you",
        { EngagedWith: AbilityPlayer.ChosenPlayer } => "engaged with the chosen player",
        { PlayArea: AbilityCardPlayArea.You } => "in your play area",
        { PlayArea: AbilityCardPlayArea.APlayer } => "in a player's play area",
        { PlayArea: AbilityCardPlayArea.Villain } => "in the villain's play area",
        { AttachedTo: { } host } => $"attached to {AbilitySelectionPhrase.Of(host)}",
        { CorrespondingTo: { } paired } => $"corresponding to {AbilitySelectionPhrase.Of(paired)}",
        _ => null,
    };

    /// <summary>What corresponds to a card of the selection: a villain's side scheme, a side scheme's villain.</summary>
    internal static string Correspondent(AbilityCardSelection cards) => cards switch
    {
        AbilityCardSelection.Filtered { Filter.Kinds: [CardKind.EncounterVillain] } => "side scheme",
        AbilityCardSelection.Filtered { Filter.Kinds: [CardKind.EncounterSideScheme] } => "villain",
        _ => "corresponding card",
    };

    // rr:character: a player's identity and allies are the characters that player controls.
    private static bool YourCharacters(AbilityCardFilter filter) =>
        filter.ControlledByYou && filter.Kinds.Length == 3 && filter.Kinds.Contains(CardKind.Hero)
        && filter.Kinds.Contains(CardKind.AlterEgo) && filter.Kinds.Contains(CardKind.Ally);

    private static IEnumerable<string> Nouns(AbilityCardFilter filter) =>
        YourCharacters(filter) ? ["character"]
        : Nouns(filter.Kinds).Select(noun => filter.NemesisMinion && noun == "minion" ? "nemesis minion" : noun);

    // The kinds that together are a group a rule names, and its name. rr:enemy: villains and minions
    // are enemies. rr:scheme-card-type: main and side schemes are schemes. rr:identity: a hero and an
    // alter-ego are the two forms of an identity. rr:friendly: identities and allies are the
    // friendly characters. rr:character: with enemies, they are the characters.
    private static readonly ImmutableArray<(ImmutableArray<CardKind> Kinds, string Noun)> Groups =
    [
        ([CardKind.EncounterVillain, CardKind.Minion], "enemy"),
        ([CardKind.MainScheme, CardKind.EncounterSideScheme], "scheme"),
        ([CardKind.Hero, CardKind.AlterEgo], "identity"),
        ([CardKind.Hero, CardKind.AlterEgo, CardKind.Ally], "friendly character"),
        ([CardKind.Hero, CardKind.AlterEgo, CardKind.Ally, CardKind.EncounterVillain, CardKind.Minion], "character"),
    ];

    private static IEnumerable<string> Nouns(IReadOnlyCollection<CardKind> kinds)
    {
        foreach (var group in Groups)
            if (kinds.Count == group.Kinds.Length && group.Kinds.All(kinds.Contains)) return [group.Noun];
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

    // rr:classifications.2 names the aspect classification; one or more aspects read as "aspect".
    private static string Classes(IReadOnlyCollection<string> classes) =>
        classes.Count > 1 && classes.All(CardClassification.IsAspect)
            ? "aspect" : string.Join(" or ", classes.Select(name => CardClassification.Describe(name).ToLowerInvariant()));

    // What a relation asks, after the noun, stated from the record. The wording is ours.
#pragma warning disable CS8524 // a closed enum: a new member is a CS8509 build error
    private static string Relation(AbilityCardRelation relation) => relation.Kind switch
    {
        AbilityCardRelationKind.SameSet => $"from the same set as {Referenced(relation.Reference)}",
        AbilityCardRelationKind.SameCopy => $"that is a copy of {Referenced(relation.Reference)}",
        AbilityCardRelationKind.NotSameSet => $"not from the same set as {Referenced(relation.Reference)}",
        AbilityCardRelationKind.NotSameCopy => $"that is not a copy of {Referenced(relation.Reference)}",
        AbilityCardRelationKind.NotHosts when IsAnotherCopy(relation.Reference) => "without another copy attached",
        AbilityCardRelationKind.NotHosts => $"with none of {AbilitySelectionPhrase.Of(relation.Reference)} attached",
        AbilityCardRelationKind.Hosts when IsAnotherCopy(relation.Reference) => "with another copy attached",
        AbilityCardRelationKind.Hosts => $"with {AbilitySelectionPhrase.Of(relation.Reference)} attached",
    };
#pragma warning restore CS8524

    // "Another copy" of the source: every copy of it but itself.
    private static bool IsAnotherCopy(AbilityCardSelection reference) => reference is AbilityCardSelection.Filtered
    {
        Filter:
        {
            Except: AbilityCardSelection.Bound { Binding: AbilityCardBinding.This },
            Relations: [{ Kind: AbilityCardRelationKind.SameCopy, Reference: AbilityCardSelection.Bound { Binding: AbilityCardBinding.This } }],
        } filter,
    } && (filter with { Except = null, Relations = [] }).KeepsEveryCard;

    // A relation reads every card the resolution has revealed, where a card position reads the last.
    private static string Referenced(AbilityCardSelection reference) =>
        reference is AbilityCardSelection.Bound { Binding: AbilityCardBinding.Revealed } ? "a card already named" : AbilitySelectionPhrase.Of(reference);

    private static string SetName(string set) =>
        System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(set.Replace('_', ' '));

    private static string Plural(string noun) => noun switch
    {
        "ally" => "allies",
        "identity" => "identities",
        "enemy" => "enemies",
        "hero" => "heroes",
        _ => noun + "s",
    };
}

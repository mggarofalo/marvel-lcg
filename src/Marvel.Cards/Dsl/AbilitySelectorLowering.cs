using Marvel.Cards.Run;
using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilityBookLowering;
using static Marvel.Cards.Dsl.AbilityConditionLowering;
using static Marvel.Cards.Dsl.AbilityCostLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;
using static Marvel.Cards.Dsl.AbilityModifierLowering;
using static Marvel.Cards.Dsl.AbilityProcedureLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;
using System.Collections.Immutable;
using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

internal static class AbilitySelectorLowering
{
    /// <summary>Lowers card bindings, queries, and their supported selector composition.</summary>
    internal static AbilityCardSelection SelectCards(AbilityValue value, AbilityLocation location)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(location);
        if (value is AbilityValue.Word word)
        {
            if (Reference(word.Value) is { } reference) return new AbilityCardSelection.Query(reference);
            if (AbilityMeasureLowering.Receipt(word.Value) is { } receipt) return new AbilityCardSelection.Receipt(receipt);
            return new AbilityCardSelection.Bound(word.Value switch
            {
                "this" => AbilityCardBinding.This,
                "that" => AbilityCardBinding.That,
                "trigger.actor" => AbilityCardBinding.TriggerActor,
                "trigger.target" => AbilityCardBinding.TriggerTarget,
                "chosen" => AbilityCardBinding.Chosen,
                "defeater" => AbilityCardBinding.Defeater,
                "activatingEnemy" => AbilityCardBinding.ActivatingEnemy,
                "defeated" => AbilityCardBinding.Defeated,
                "you" => AbilityCardBinding.You,
                "attachedTo" => AbilityCardBinding.AttachedTo,
                "trigger.subject" => AbilityCardBinding.TriggerSubject,
                "trigger.discardedEvent" => AbilityCardBinding.DiscardedEvent,
                "defendingCharacter" => AbilityCardBinding.DefendingCharacter,
                "revealed" => AbilityCardBinding.Revealed,
                "attachedThis" => AbilityCardBinding.AttachedThis,
                _ => throw location.Error($"'{word.Value}' is not a card binding"),
            });
        }
        var node = Operation(value, location);
        var child = location.Child(node.Kind);
        return Unwrapped(node.Kind switch
        {
            "inForm" => IdentityInForm(node.Argument, child),
            "bound" => AbilityNameScopes.Read(node.Argument, child),
            "query" => new AbilityCardSelection.Query(Query(Text(node.Argument, child), child)),
            "select" => new AbilityCardSelection.Filtered(AbilityCardFilterLowering.Lower(node.Argument, child)),
            "statusCardsOn" => AbilityStatusSelectorLowering.StatusCardsOn(node.Argument, child),
            "titled" => new AbilityCardSelection.Titled(Text(node.Argument, child)),
            "enemiesWithTrait" => new AbilityCardSelection.EnemiesWithTrait(Text(node.Argument, child)),
            "withTrait" => WithTrait(node.Argument, child),
            "withStatus" => WithStatus(node.Argument, child),
            "withoutTrait" => WithTrait(node.Argument, child) with { Exclude = true },
            "inObjectIdOrder" => new AbilityCardSelection.InObjectIdOrder(SelectCards(node.Argument, child)),
            "defeatedWithProfile" => DefeatedProfile(node.Argument, child),
            "defeatedAllyInYourDiscardPile" => Text(node.Argument, child) == "you"
                ? new AbilityCardSelection.DefeatedAllyInYourDiscardPile()
                : throw child.Error("expected 'you'"),
            "firstAvailable" => FirstAvailable(node.Argument, child),
            "union" => Union(node.Argument, child),
            "last" => new AbilityCardSelection.Last(SelectCards(node.Argument, child)),
            "inPlayerArea" => PlayerArea(node.Argument, child),
            "withMatchingPlayerArea" => MatchingPlayerArea(node.Argument, child),
            "discardable" => new AbilityCardSelection.Discardable(SelectCards(node.Argument, child)),
            "minBy" or "maxBy" => Ranked(node.Argument, child, node.Kind == "maxBy"),
            _ => throw child.Error($"'{node.Kind}' is not a card selector"),
        }, child);
    }

    // A union is read as written; no printed card narrows, orders or ranks one.
    private static AbilityCardSelection Unwrapped(AbilityCardSelection selection, AbilityLocation location) =>
        Operands(selection).Any(operand => operand is AbilityCardSelection.Union)
            ? throw location.Error("a union is not wrapped by another selector")
            : selection;

    private static ImmutableArray<AbilityCardSelection> Operands(AbilityCardSelection selection) => selection switch
    {
        AbilityCardSelection.WithTrait wrapper => [wrapper.Cards],
        AbilityCardSelection.WithStatus wrapper => [wrapper.Cards],
        AbilityCardSelection.InObjectIdOrder wrapper => [wrapper.Cards],
        AbilityCardSelection.Last wrapper => [wrapper.Cards],
        AbilityCardSelection.WithMatchingPlayerArea wrapper => [wrapper.Cards],
        AbilityCardSelection.Discardable wrapper => [wrapper.Cards],
        AbilityCardSelection.Ranked wrapper => [wrapper.Cards],
        _ => [],
    };

    private static AbilityCardSelection.FirstAvailable FirstAvailable(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.List { Values.Count: >= 2 and <= 8 } list)
            throw location.Error("expected two to eight ordered card selections");
        var options = list.Values.Select(item => SelectCards(item, location)).ToImmutableArray();
        if (options.Any(option => option is not AbilityCardSelection.Titled
            and not AbilityCardSelection.Query { Kind: AbilityCardQuery.Villain or AbilityCardQuery.MainScheme }))
            throw location.Error("fallback options must name a public title, villain, or main scheme");
        return new(options);
    }

    // A member is one card a reference names, or the cards in play a select keeps: each is read
    // whole, in its own order, on the live board, a projection and a trace. A wrapped, taken or
    // out-of-play member, and a union within a union, are refused until a printed card needs one.
    private static AbilityCardSelection.Union Union(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.List { Values.Count: >= 2 and <= 8 } list)
            throw location.Error("expected two to eight card selections");
        var members = list.Values.Select((item, index) => SelectCards(item, location.Item(index))).ToImmutableArray();
        if (members.Any(member => member is not AbilityCardSelection.Bound and not AbilityCardSelection.Named
            and not AbilityCardSelection.Query { Kind: AbilityCardQuery.Villain or AbilityCardQuery.MainScheme }
            and not AbilityCardSelection.Filtered { Filter.OutOfPlay: false }))
            throw location.Error("a union joins card bindings, 'theVillain', 'theMainScheme' and selections of cards in play");
        return new(members);
    }

    /// <summary>The one card a printed singular reference names, if <paramref name="word"/> is one.</summary>
    /// <remarks>
    /// pack:mc03:new-rules: "Any card effect that refers to “the villain” only refers to the active
    /// villain." rr:main-scheme-main-scheme-deck: "The main scheme represents the villain’s primary
    /// objective." Each is a reference to one card, not a set, so it is written as a bare word, as
    /// <c>this</c> is; <c>select</c> with the kind names every such card. The spellings are ours.
    /// </remarks>
    private static AbilityCardQuery? Reference(string word) => word switch
    {
        "theVillain" => AbilityCardQuery.Villain,
        "theMainScheme" => AbilityCardQuery.MainScheme,
        _ => null,
    };

    internal static AbilityCardQuery Query(string name, AbilityLocation location) => name switch
    {
        "otherVillainSideSchemes" => AbilityCardQuery.OtherVillainSideSchemes,
        "identitiesWithinPerPlayerLimit" => AbilityCardQuery.IdentitiesWithinPerPlayerLimit,
        "uncountedDiscarded" => AbilityCardQuery.UncountedDiscarded,
        "invocationTop" => AbilityCardQuery.InvocationTop,
        _ => AbilityGameAreaQueryNames.Lower(name) ?? throw location.Error($"'{name}' is not a card query"),
    };

    private static AbilityCardSelection.DefeatedWithProfile DefeatedProfile(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "profile", "faceUp");
        string profile = Text(Required(fields, "profile", location), location.Child("profile"));
        if (profile.Length == 0) throw location.Child("profile").Error("expected a profile id");
        return new(profile, fields.ContainsKey("faceUp") ? Boolean(fields, "faceUp", location) : null);
    }

    private static AbilityCardSelection.InPlayerArea PlayerArea(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "area", "player");
        return new(PublicPlayerArea(Required(fields, "area", location), location.Child("area")),
            LowerPlayer(Required(fields, "player", location), location.Child("player")));
    }

    private static AbilityCardSelection.WithMatchingPlayerArea MatchingPlayerArea(
        AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "cards", "area", "kind", "trait");
        return new(Selected(fields, "cards", location),
            PublicPlayerArea(Required(fields, "area", location), location.Child("area")),
            fields.TryGetValue("kind", out var kind) ? ConditionCardKind(kind, location.Child("kind")) : null,
            OptionalText(fields, "trait", location));
    }

    private static DeckType PublicPlayerArea(AbilityValue value, AbilityLocation location) => Text(value, location) switch
    {
        "identity" => DeckType.HeroArea,
        "discardPile" => DeckType.DiscardPile,
        "upgrades" => DeckType.UpgradesArea,
        "allies" => DeckType.AlliesArea,
        "supports" => DeckType.SupportsArea,
        "engagedEnemies" => DeckType.EngagedEnemiesArea,
        "obligations" => DeckType.ObligationsArea,
        var name => throw location.Error($"'{name}' is not a public player area"),
    };

    internal static AbilityCardSelection.WithTrait WithTrait(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "cards", "trait");
        return new(SelectCards(Required(fields, "cards", location), location.Child("cards")),
            Text(Required(fields, "trait", location), location.Child("trait")));
    }

    private static AbilityCardSelection.WithStatus WithStatus(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "cards", "status");
        string status = Text(Required(fields, "status", location), location.Child("status"));
        if (status is not (Statuses.Tough or Statuses.Stunned or Statuses.Confused))
            throw location.Child("status").Error($"'{status}' is not a status");
        return new(SelectCards(Required(fields, "cards", location), location.Child("cards")), status);
    }

    internal static AbilityCardSelection.Ranked Ranked(
        AbilityValue value, AbilityLocation location, bool maximum)
    {
        var fields = Fields(value, location, "of", "by", "on", "printed");
        string by = Text(Required(fields, "by", location), location.Child("by"));
        var rank = AbilityStatisticLowering.Named(by, AbilityStatisticLowering.Printed(fields, location), location.Child("by"));
        if (rank is null || !AbilityStatisticLowering.Ranks(rank))
            throw location.Child("by").Error($"'{by}' is not a card ranking");
        var cards = SelectCards(Required(fields, "of", location), location.Child("of"));
        bool onCorresponding = fields.TryGetValue("on", out var on) && OnCorresponding(on, location.Child("on"));
        if (!onCorresponding) RankedKindsHave(cards, rank, location);
        return new(cards, rank, maximum) { OnCorresponding = onCorresponding };
    }

    // Ruling e42804287abaeed1: "Since Alter-Egos do not have an ATK value, they are not valid
    // targets" for the character with the highest ATK. So a ranking by a characteristic names
    // only kinds that have it; a kind that has none is left out by the row, not ranked as zero.
    // Asking the engine's field catalog is ours.
    private static void RankedKindsHave(AbilityCardSelection cards, AbilityStatistic rank, AbilityLocation location)
    {
        if (cards is not AbilityCardSelection.Filtered { Filter.Kinds: var kinds } || rank is not AbilityStatistic.Characteristic field) return;
        foreach (var kind in kinds.Where(kind => !StateFieldCatalog.Registers(kind, field.Field)))
            throw location.Child("of").Error($"a {kind} has no {field.Field} to rank by; leave that kind out");
    }

    // The value is read on the card itself unless the row says on its corresponding card.
    private static bool OnCorresponding(AbilityValue value, AbilityLocation location) =>
        Text(value, location) == "corresponding" ? true : throw location.Error("expected 'corresponding'");

    internal static AbilitySearchArea SearchArea(AbilityValue value, AbilityLocation location) =>
        Text(value, location) switch
        {
            "encounterDeck" => AbilitySearchArea.EncounterDeck,
            "encounterDiscardPile" => AbilitySearchArea.EncounterDiscardPile,
            "scenarioSetAside" => AbilitySearchArea.ScenarioSetAside,
            "yourDeck" => AbilitySearchArea.YourDeck,
            "yourDiscardPile" => AbilitySearchArea.YourDiscardPile,
            "yourHand" => AbilitySearchArea.YourHand,
            var name => throw location.Error($"'{name}' is not a supported search area"),
        };

    internal static AbilityNode Operation(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.Map { Entries.Count: 1 } map)
        {
            throw location.Error("expected exactly one named operation");
        }
        var (kind, argument) = map.Entries.First();
        return new(kind, argument);
    }

    internal static IReadOnlyDictionary<string, AbilityValue> Fields(
        AbilityValue value, AbilityLocation location, params string[] names)
    {
        if (value is not AbilityValue.Map map)
        {
            throw location.Error("expected named arguments");
        }
        foreach (string name in map.Entries.Keys)
        {
            if (!names.Contains(name, StringComparer.Ordinal))
            {
                throw location.Child(name).Error($"unknown argument '{name}'");
            }
        }
        return map.Entries;
    }

    internal static AbilityValue Required(
        IReadOnlyDictionary<string, AbilityValue> fields, string name, AbilityLocation location) =>
        fields.TryGetValue(name, out var value)
            ? value
            : throw location.Child(name).Error($"missing argument '{name}'");

    internal static string? OptionalText(
        IReadOnlyDictionary<string, AbilityValue> fields, string name, AbilityLocation location) =>
        fields.TryGetValue(name, out var value) ? Text(value, location.Child(name)) : null;
}

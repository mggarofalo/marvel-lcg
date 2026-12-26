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
            return new AbilityCardSelection.Bound(word.Value switch
            {
                "this" => AbilityCardBinding.This,
                "that" => AbilityCardBinding.That,
                "trigger.actor" => AbilityCardBinding.TriggerActor,
                "trigger.target" => AbilityCardBinding.TriggerTarget,
                "chosen" => AbilityCardBinding.Chosen,
                "yourHero" => AbilityCardBinding.YourHero,
                "yourAlterEgo" => AbilityCardBinding.YourAlterEgo,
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
        return node.Kind switch
        {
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
            "faceDown" => new AbilityCardSelection.FaceDown(SelectCards(node.Argument, child)),
            "firstAvailable" => FirstAvailable(node.Argument, child),
            "last" => new AbilityCardSelection.Last(SelectCards(node.Argument, child)),
            "inPlayerArea" => PlayerArea(node.Argument, child),
            "withMatchingPlayerArea" => MatchingPlayerArea(node.Argument, child),
            "withoutAnotherCopyAttached" => new AbilityCardSelection.WithoutAnotherCopyAttached(SelectCards(node.Argument, child)),
            "discardable" => new AbilityCardSelection.Discardable(SelectCards(node.Argument, child)),
            "minBy" or "maxBy" => Ranked(node.Argument, child, node.Kind == "maxBy"),
            "cardsIn" => InAreas(node.Argument, child),
            _ => throw child.Error($"'{node.Kind}' is not a card selector"),
        };
    }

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

    internal static AbilityCardQuery Query(string name, AbilityLocation location) => name switch
    {
        "villain" => AbilityCardQuery.Villain,
        "otherVillainSideSchemes" => AbilityCardQuery.OtherVillainSideSchemes,
        "activeVillainSideScheme" => AbilityCardQuery.ActiveVillainSideScheme,
        "villainOfAttachedScheme" => AbilityCardQuery.VillainOfAttachedScheme,
        "villains" => AbilityCardQuery.Villains,
        "villainsWithLeastSchemeThreat" => AbilityCardQuery.VillainsWithLeastSchemeThreat,
        "villainsWithMostSchemeThreat" => AbilityCardQuery.VillainsWithMostSchemeThreat,
        "mainScheme" => AbilityCardQuery.MainScheme,
        "yourAsideMinion" => AbilityCardQuery.YourAsideMinion,
        "yourAsideSideScheme" => AbilityCardQuery.YourAsideSideScheme,
        "minionsEngagedWithYou" => AbilityCardQuery.MinionsEngagedWithYou,
        "identitiesWithinPerPlayerLimit" => AbilityCardQuery.IdentitiesWithinPerPlayerLimit,
        "attachedToThis" => AbilityCardQuery.AttachedToThis,
        "attachmentsOnVillain" => AbilityCardQuery.AttachmentsOnVillain,
        "attachmentsOnThis" => AbilityCardQuery.AttachmentsOnThis,
        "upgradesOnThis" => AbilityCardQuery.UpgradesOnThis,
        "uncountedDiscarded" => AbilityCardQuery.UncountedDiscarded,
        "beneathThis" => AbilityCardQuery.BeneathThis,
        "invocationTop" => AbilityCardQuery.InvocationTop,
        "statusCards" => AbilityCardQuery.StatusCards,
        "heroesAndAllies" => AbilityCardQuery.HeroesAndAllies,
        "heroAndAllyTargets" => AbilityCardQuery.HeroAndAllyTargets,
        "sideSchemes" => AbilityCardQuery.SideSchemes,
        "minions" => AbilityCardQuery.Minions,
        "enemies" => AbilityCardQuery.Enemies,
        "attackableEnemies" => AbilityCardQuery.AttackableEnemies,
        "attackableMinions" => AbilityCardQuery.AttackableMinions,
        "schemes" => AbilityCardQuery.Schemes,
        "thwartableSchemes" => AbilityCardQuery.ThwartableSchemes,
        "powerTargets" => AbilityCardQuery.PowerTargets,
        "yourAsidePile" => AbilityCardQuery.YourAsidePile,
        "upgradesAndSupportsYouControl" => AbilityCardQuery.UpgradesAndSupportsYouControl,
        "alliesAndSupportsYouControl" => AbilityCardQuery.AlliesAndSupportsYouControl,
        "identitySpecificInYourHand" => AbilityCardQuery.IdentitySpecificInYourHand,
        "supportsYouControl" => AbilityCardQuery.SupportsYouControl,
        "supports" => AbilityCardQuery.Supports,
        "cardsInPlay" => AbilityCardQuery.CardsInPlay,
        "charactersYouControl" => AbilityCardQuery.CharactersYouControl,
        "charactersYouControlExceptCost" => AbilityCardQuery.CharactersYouControlExceptCost,
        "upgradesYouControl" => AbilityCardQuery.UpgradesYouControl,
        "enemiesEngagedWithChosenPlayer" => AbilityCardQuery.EnemiesEngagedWithChosenPlayer,
        "villainAndMinionsEngagedWithYou" => AbilityCardQuery.VillainAndMinionsEngagedWithYou,
        "upgradesOnYourHero" => AbilityCardQuery.UpgradesOnYourHero,
        "alliesYouControl" => AbilityCardQuery.AlliesYouControl,
        "allies" => AbilityCardQuery.Allies,
        "heroes" => AbilityCardQuery.Heroes,
        "identities" => AbilityCardQuery.Identities,
        "characters" => AbilityCardQuery.Characters,
        "otherEnvironments" => AbilityCardQuery.OtherEnvironments,
        "cardsYouControl" => AbilityCardQuery.CardsYouControl,
        _ => AbilityGameAreaQueryNames.Lower(name) ?? throw location.Error($"'{name}' is not a card query"),
    };

    private static AbilityCardSelection.DefeatedWithProfile DefeatedProfile(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "profile", "faceDown");
        string profile = Text(Required(fields, "profile", location), location.Child("profile"));
        if (profile.Length == 0) throw location.Child("profile").Error("expected a profile id");
        return new(profile, Boolean(fields, "faceDown", location));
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
        var fields = Fields(value, location, "of", "by");
        string by = Text(Required(fields, "by", location), location.Child("by"));
        var rank = by switch
        {
            "cost" => AbilityCardRank.Cost,
            "attack" => AbilityCardRank.Attack,
            "scheme" => AbilityCardRank.Scheme,
            "printedHealth" => AbilityCardRank.PrintedHealth,
            "remainingHealth" => AbilityCardRank.RemainingHealth,
            "threat" => AbilityCardRank.Threat,
            _ => throw location.Child("by").Error($"'{by}' is not a card ranking"),
        };
        return new(SelectCards(Required(fields, "of", location), location.Child("of")), rank, maximum);
    }

    internal static AbilityCardSelection.InAreas InAreas(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "area", "areas", "kind", "trait", "title", "top", "aspectOnly", "cardClass", "set",
            "differentTitleFromRevealed");
        if (fields.ContainsKey("area") == fields.ContainsKey("areas"))
        {
            throw location.Error("expected exactly one of 'area' and 'areas'");
        }
        ImmutableArray<AbilitySearchArea> areas;
        if (fields.TryGetValue("area", out var area))
        {
            areas = [SearchArea(area, location.Child("area"), allowPlayArea: true)];
        }
        else
        {
            var several = Required(fields, "areas", location);
            if (several is not AbilityValue.List list)
            {
                throw location.Child("areas").Error("expected a list of search areas");
            }
            var builder = ImmutableArray.CreateBuilder<AbilitySearchArea>(list.Values.Count);
            for (int index = 0; index < list.Values.Count; index++)
            {
                builder.Add(SearchArea(list.Values[index], location.Child("areas").Item(index), allowPlayArea: true));
            }
            areas = builder.MoveToImmutable();
        }
        CardKind? kind = null;
        if (fields.TryGetValue("kind", out var kindValue))
        {
            string name = Text(kindValue, location.Child("kind"));
            if (!Enum.TryParse<CardKind>(name, out var parsed)
                || !string.Equals(Enum.GetName(parsed), name, StringComparison.Ordinal))
            {
                throw location.Child("kind").Error($"'{name}' is not a printed card kind");
            }
            kind = parsed;
        }
        return AbilitySearchFilters.Lower(new(areas, kind, OptionalText(fields, "trait", location), OptionalText(fields, "title", location)), fields, location);
    }

    internal static AbilitySearchArea SearchArea(AbilityValue value, AbilityLocation location, bool allowPlayArea = false) =>
        Text(value, location) switch
        {
            "encounterDeck" => AbilitySearchArea.EncounterDeck,
            "encounterDiscardPile" => AbilitySearchArea.EncounterDiscardPile,
            "scenarioSetAside" => AbilitySearchArea.ScenarioSetAside,
            "yourDeck" => AbilitySearchArea.YourDeck,
            "yourDiscardPile" => AbilitySearchArea.YourDiscardPile,
            "yourHand" => AbilitySearchArea.YourHand,
            "yourPlayArea" when allowPlayArea => AbilitySearchArea.YourPlayArea,
            "playerPlayAreas" when allowPlayArea => AbilitySearchArea.PlayerPlayAreas,
            "villainPlayArea" when allowPlayArea => AbilitySearchArea.VillainPlayArea,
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

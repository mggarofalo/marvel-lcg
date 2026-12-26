using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>How an effect's phrase names the cards a selection selects.</summary>
/// <remarks>
/// Every selection record has its own arm and the phrase is read from the
/// record alone: a selection over a hidden area is named by where it looks,
/// as in "the top card of your deck", never by what is there. The wording is
/// ours; it follows the words printed text uses.
/// </remarks>
internal static class AbilitySelectionPhrase
{
    /// <summary>The selected cards as the object of an instruction: "this card", "all allies".</summary>
    internal static string Of(AbilityCardSelection selection) => selection switch
    {
        AbilityCardSelection.Bound bound => Binding(bound.Binding),
        AbilityCardSelection.Query query => AbilityQueryPhrase.Of(query.Kind),
        AbilityCardSelection.Filtered filtered => AbilityCardFilterPhrases.Every(filtered.Filter),
        AbilityCardSelection.StatusCardsOn statuses => $"the {Statuses(statuses)}status cards on {Binding(statuses.Host)}",
        AbilityCardSelection.Titled titled => titled.Title,
        AbilityCardSelection.EnemiesWithTrait trait => $"all {Trait(trait.Trait)} enemies",
        AbilityCardSelection.WithTrait { Exclude: true } trait => $"{Of(trait.Cards)} without the {Trait(trait.Trait)} trait",
        AbilityCardSelection.WithTrait trait => $"{Of(trait.Cards)} with the {Trait(trait.Trait)} trait",
        AbilityCardSelection.WithStatus status => $"{Of(status.Cards)} that are {status.Status}",
        AbilityCardSelection.FaceDown facedown => $"{Of(facedown.Cards)} that are facedown",
        AbilityCardSelection.FirstAvailable first => "the first available of " + string.Join(" or ", first.Options.Select(Of)),
        AbilityCardSelection.Last last => $"the last of {Of(last.Cards)}",
        AbilityCardSelection.InPlayerArea area => $"the cards in {AbilityValuePhrase.Possessive(area.Player)} {Area(area.Area)}",
        AbilityCardSelection.WithMatchingPlayerArea matching =>
            $"{Of(matching.Cards)} whose player has a {Kinded(matching.Kind, matching.Trait)} in their {Area(matching.Area)}",
        // A profile is named by an id, not a title, so the card is named by what happened to it.
        AbilityCardSelection.DefeatedWithProfile => "the defeated card",
        AbilityCardSelection.DefeatedAllyInYourDiscardPile => "a defeated ally in your discard pile",
        AbilityCardSelection.InObjectIdOrder ordered => Of(ordered.Cards),
        AbilityCardSelection.WithoutAnotherCopyAttached cards => $"{Of(cards.Cards)} without another copy attached",
        AbilityCardSelection.Discardable cards => $"{Of(cards.Cards)} that can be discarded",
        AbilityCardSelection.Ranked ranked =>
            $"{Definite(Candidate(ranked.Cards))} with the {(ranked.Maximum ? "highest" : "lowest")} {Rank(ranked.By)}",
        AbilityCardSelection.TopOf top => $"the top card of {Deck(top.Deck)}",
        AbilityCardSelection.AtRandom random =>
            $"{AbilityValuePhrase.Count(random.Count, "random card")} from {AbilityValuePhrase.Hands(random.Players)}",
        AbilityCardSelection.InAreas areas => InAreas(areas),
        _ => throw new InvalidOperationException($"selection '{selection.GetType().Name}' has no phrase"),
    };

    /// <summary>One card of the selection: "an ally in play", "an enemy in play", "the villain".</summary>
    internal static string Candidate(AbilityCardSelection selection) => selection switch
    {
        AbilityCardSelection.Filtered filtered => AbilityCardFilterPhrases.Candidate(filtered.Filter),
        AbilityCardSelection.StatusCardsOn statuses =>
            AbilityConditionPhrase.Article($"{Statuses(statuses)}status card on {Binding(statuses.Host)}"),
        AbilityCardSelection.InPlayerArea area => $"a card in {AbilityValuePhrase.Possessive(area.Player)} {Area(area.Area)}",
        AbilityCardSelection.Query { Kind: AbilityCardQuery.VillainAndMinionsEngagedWithYou } =>
            "the villain or a minion engaged with you",
        // An identity is chosen as its player.
        AbilityCardSelection.Query { Kind: AbilityCardQuery.Identities } => "a player",
        // Every phrase of a set opens "all" or "each", by this class's own wording, so
        // one card of it is named by swapping that opening for an article and the
        // set's plural nouns for their singulars; any other names one card.
        _ => Of(selection) switch
        {
            ['a', 'l', 'l', ' ', .. var rest] => One(AbilityNounPhrase.Singular(rest)),
            ['e', 'a', 'c', 'h', ' ', .. var rest] => One(rest),
            var one => one,
        },
    };

    /// <summary>What one selected card is, as the chosen card is named: "enemy", "upgrade or support"; null when only "card" says it.</summary>
    internal static string? Noun(AbilityCardSelection selection) => selection switch
    {
        AbilityCardSelection.Filtered filtered => AbilityCardFilterPhrases.Noun(filtered.Filter),
        AbilityCardSelection.Query { Kind: AbilityCardQuery.Identities } => "player's identity",
        AbilityCardSelection.Query query when AbilityQueryPhrase.Of(query.Kind) is ['a', 'l', 'l', ' ', .. var rest] =>
            AbilityNounPhrase.Head(rest),
        AbilityCardSelection.WithTrait trait => Noun(trait.Cards),
        AbilityCardSelection.WithStatus status => Noun(status.Cards),
        AbilityCardSelection.Discardable cards => Noun(cards.Cards),
        AbilityCardSelection.InObjectIdOrder ordered => Noun(ordered.Cards),
        AbilityCardSelection.InAreas { Kind: { } kind } => Kind(kind),
        AbilityCardSelection.StatusCardsOn => "status card",
        _ => null,
    };

    // One card named definitely: "a card in your hand" becomes "the card in your hand".
    private static string Definite(string one) => one switch
    {
        ['a', ' ', .. var rest] => "the " + rest,
        ['a', 'n', ' ', .. var rest] => "the " + rest,
        _ => "the one of " + one,
    };

    // "other" takes "another"; any other noun its article.
    private static string One(string noun) =>
        noun.StartsWith("other ", StringComparison.Ordinal) ? "an" + noun : AbilityConditionPhrase.Article(noun);

    /// <summary>A card a binding names: "this card", "your identity".</summary>
    internal static string Binding(AbilityCardBinding binding) => binding switch
    {
        AbilityCardBinding.This => "this card",
        AbilityCardBinding.That => "that card",
        AbilityCardBinding.TriggerActor => "the card that acted",
        AbilityCardBinding.TriggerTarget => "the card it targeted",
        AbilityCardBinding.Chosen => "the chosen card",
        AbilityCardBinding.YourHero => "your hero",
        AbilityCardBinding.YourAlterEgo => "your alter-ego",
        AbilityCardBinding.Defeater => "the card that defeated it",
        AbilityCardBinding.ActivatingEnemy => "the activating enemy",
        AbilityCardBinding.Defeated => "the defeated card",
        AbilityCardBinding.You => "your identity",
        AbilityCardBinding.AttachedTo => "the card this is attached to",
        AbilityCardBinding.TriggerSubject => "the triggering card",
        AbilityCardBinding.DefendingCharacter => "the defending character",
        AbilityCardBinding.DiscardedEvent => "the played event",
        AbilityCardBinding.Revealed => "the revealed card",
        AbilityCardBinding.AttachedThis => "this card",
        _ => throw new InvalidOperationException($"binding '{binding}' has no phrase"),
    };

    /// <summary>A deck named by where it is: "your deck", "the encounter deck".</summary>
    internal static string Deck(AbilityDeck deck) => deck switch
    {
        AbilityDeck.Encounter => "the encounter deck",
        AbilityDeck.Yours => "your deck",
        AbilityDeck.Auxiliary auxiliary => auxiliary.Kind switch
        {
            AuxiliaryDeckKind.ExperimentalWeapons => "the Experimental Weapons deck",
            AuxiliaryDeckKind.SideSchemes => "the side-scheme deck",
            _ => throw new InvalidOperationException($"auxiliary deck '{auxiliary.Kind}' has no phrase"),
        },
        AbilityDeck.VillainDeckOf villain => $"the villain deck of {Of(villain.Villain)}",
        _ => throw new InvalidOperationException($"deck '{deck.GetType().Name}' has no phrase"),
    };

    /// <summary>A searchable area: "your discard pile".</summary>
    internal static string Area(AbilitySearchArea area) => area switch
    {
        AbilitySearchArea.EncounterDeck => "the encounter deck",
        AbilitySearchArea.EncounterDiscardPile => "the encounter discard pile",
        AbilitySearchArea.ScenarioSetAside => "the set-aside cards",
        AbilitySearchArea.YourDeck => "your deck",
        AbilitySearchArea.YourDiscardPile => "your discard pile",
        AbilitySearchArea.YourHand => "your hand",
        AbilitySearchArea.YourPlayArea => "your play area",
        AbilitySearchArea.PlayerPlayAreas => "each player's play area",
        AbilitySearchArea.VillainPlayArea => "the villain's play area",
        _ => throw new InvalidOperationException($"area '{area}' has no phrase"),
    };

    internal static string Trait(string trait) => trait.Replace('_', ' ');

    private static string Statuses(AbilityCardSelection.StatusCardsOn statuses) =>
        statuses.Statuses.IsDefaultOrEmpty ? "" : string.Join(" or ", statuses.Statuses) + " ";

    internal static string Kinded(CardKind? kind, string? trait) =>
        (trait is null ? "" : Trait(trait) + " ") + (kind is { } named ? Kind(named) : "card");

    internal static string Kind(CardKind kind) => kind == CardKind.AlterEgo ? "alter-ego" : kind.ToString().ToLowerInvariant();

    private static string InAreas(AbilityCardSelection.InAreas selection)
    {
        string where = string.Join(" or ", selection.Areas.Select(Area));
        if (selection.Top is { } top) where = $"the top {top} cards of {where}";
        string?[] words = [selection.AspectOnly ? "aspect" : null, selection.CardClass, Kinded(selection.Kind, selection.Trait)];
        string cards = string.Join(' ', words.OfType<string>());
        if (selection.Title is { } title) cards += $" titled {title}";
        if (selection.Set is { } set) cards += $" from the {Trait(set)} set";
        if (selection.DifferentTitleFromRevealed) cards += " with a title not yet revealed";
        return $"each {cards} in {where}";
    }

    private static string Rank(AbilityCardRank rank) => rank switch
    {
        AbilityCardRank.Cost => "printed cost",
        AbilityCardRank.Attack => "ATK",
        AbilityCardRank.Scheme => "SCH",
        AbilityCardRank.PrintedHealth => "printed hit points",
        AbilityCardRank.RemainingHealth => "remaining hit points",
        AbilityCardRank.Threat => "threat",
        _ => throw new InvalidOperationException($"rank '{rank}' has no phrase"),
    };

    // A player area is named by what it holds, as the rules name it. Only
    // player areas reach a selection; any other is named by the word alone.
    private static string Area(DeckType area) => area switch
    {
        DeckType.PlayerDeck => "deck",
        DeckType.DiscardPile => "discard pile",
        DeckType.HandsArea => "hand",
        DeckType.AlliesArea or DeckType.SupportsArea or DeckType.UpgradesArea or DeckType.HeroArea => "play area",
        DeckType.EngagedEnemiesArea => "engaged enemies",
        DeckType.ObligationsArea => "obligations",
        DeckType.AsideDeck => "set-aside cards",
        _ => "area",
    };
}

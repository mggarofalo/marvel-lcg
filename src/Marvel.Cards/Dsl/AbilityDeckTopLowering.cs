using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers <c>topOf</c>, the top card of a named deck.</summary>
/// <remarks>
/// <c>rr:deck.1</c>: "The order of cards within a deck cannot be altered unless a
/// player is instructed to do so". The top card is a position, not a search
/// (<c>rr:search</c>), so selecting it shows nobody the card. Only the action that
/// takes the card reads it, because taking it applies the deck's own empty-deck
/// rule: <c>reveal</c> takes from the encounter, auxiliary and villain decks, and
/// <c>moveCard</c> takes from your deck and the encounter deck. Any other place
/// refuses the selector, which is our choice.
/// </remarks>
internal static class AbilityDeckTopLowering
{
    /// <summary>Lowers the card a <c>reveal</c> names.</summary>
    internal static AbilityCardSelection Revealed(AbilityValue value, AbilityLocation location) =>
        TopOf(value, location) is { } top
            ? top.Deck is AbilityDeck.Yours
                ? throw location.Child("topOf").Error("a reveal takes the top of an encounter, villain or auxiliary deck")
                : top
            : SelectCards(value, location);

    /// <summary>Lowers the card a <c>moveCard</c> names.</summary>
    internal static AbilityCardSelection Moved(AbilityValue value, AbilityLocation location) =>
        TopOf(value, location) is { } top
            ? top.Deck is AbilityDeck.Yours or AbilityDeck.Encounter
                ? top
                : throw location.Child("topOf").Error("a move takes the top of your deck or the encounter deck")
            : SelectCards(value, location);

    private static AbilityCardSelection.TopOf? TopOf(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.Map { Entries.Count: 1 } map
            || !map.Entries.TryGetValue("topOf", out var deck)) return null;
        return new(Deck(deck, location.Child("topOf")));
    }

    private static AbilityDeck Deck(AbilityValue value, AbilityLocation location)
    {
        if (value is AbilityValue.Word word)
        {
            return word.Value switch
            {
                "encounterDeck" => new AbilityDeck.Encounter(),
                "yourDeck" => new AbilityDeck.Yours(),
                _ => throw location.Error($"'{word.Value}' is not a deck"),
            };
        }
        var node = Operation(value, location);
        var child = location.Child(node.Kind);
        return node.Kind switch
        {
            "auxiliaryDeck" => new AbilityDeck.Auxiliary(AbilityAuxiliaryDeckLowering.Deck(node.Argument, child)),
            "villainDeckOf" => new AbilityDeck.VillainDeckOf(SelectCards(node.Argument, child)),
            _ => throw child.Error($"'{node.Kind}' is not a deck"),
        };
    }
}

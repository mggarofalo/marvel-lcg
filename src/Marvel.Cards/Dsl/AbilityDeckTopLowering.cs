using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers <c>topOf</c>, the top card of a named deck.</summary>
/// <remarks>
/// <c>rr:deck.1</c>: "The order of cards within a deck cannot be altered unless a
/// player is instructed to do so". The top card is a position, not a search
/// (<c>rr:search</c>), so selecting it shows nobody the card. Only the action that
/// takes the card reads it (<see cref="AbilityTakenCardsLowering"/>).
/// </remarks>
internal static class AbilityDeckTopLowering
{
    /// <summary>The selector, if <paramref name="value"/> is one.</summary>
    internal static AbilityCardSelection.TopOf? TryLower(AbilityValue value, AbilityLocation location)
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
            // A declared deck: the id is the row's data, and the binder answers it.
            "area" => new AbilityDeck.Declared(location.Areas.Resolve(Text(node.Argument, child), Binding.AbilityAreaUse.Deck, child)),
            "villainDeckOf" => new AbilityDeck.VillainDeckOf(SelectCards(node.Argument, child)),
            _ => throw child.Error($"'{node.Kind}' is not a deck"),
        };
    }
}

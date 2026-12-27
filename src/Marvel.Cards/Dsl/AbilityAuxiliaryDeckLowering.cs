using Marvel.Rules.Play;
using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

internal static class AbilityAuxiliaryDeckLowering
{
    internal static AbilityEffect.InitializeAuxiliaryDeck Initialize(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "deck", "cards");
        return new(Deck(Required(fields, "deck", location), location.Child("deck")),
            Cards(Required(fields, "cards", location), location.Child("cards")));
    }

    // pack:mc10:side-scheme-deck: "search the encounter deck for each side scheme and shuffle them
    // together into their own deck." The instruction takes each card a selection outside play
    // finds, so it may read a deck, which rr:search.3 then shuffles.
    private static AbilityCardSelection Cards(AbilityValue value, AbilityLocation location) =>
        AbilityCardFilterLowering.TryLowerTaken(value, location) ?? SelectCards(value, location);

    internal static AuxiliaryDeckKind Deck(AbilityValue value, AbilityLocation location) => Text(value, location) switch
    {
        "experimentalWeapons" => AuxiliaryDeckKind.ExperimentalWeapons,
        "sideSchemes" => AuxiliaryDeckKind.SideSchemes,
        _ => throw location.Error("expected experimentalWeapons or sideSchemes"),
    };
}

using static Marvel.Cards.Dsl.AbilityEffectLowering;
using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers <c>{"flip": {"card": …, "to": {"faceUp": …}}}</c>.</summary>
/// <remarks>
/// rr:flip: "turn that card upside down so that the face that was faceup is now facedown."
/// Without <c>to</c> the card is turned over. With <c>to</c> it is turned faceup or facedown
/// where it lies, "flip that card faceup"; a card already lying that way is not flipped. The
/// spelling is ours.
/// </remarks>
internal static class AbilityFlipLowering
{
    internal static AbilityEffect.Flip Lower(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "card", "to");
        var cards = SelectCards(Required(fields, "card", location), location.Child("card"));
        if (!fields.TryGetValue("to", out var to)) return new(cards, null);
        var destination = Fields(to, location.Child("to"), "faceUp");
        _ = Required(destination, "faceUp", location.Child("to"));
        return new(cards, Boolean(destination, "faceUp", location.Child("to")));
    }
}

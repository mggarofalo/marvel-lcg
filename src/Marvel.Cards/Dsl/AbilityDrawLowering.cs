using static Marvel.Cards.Dsl.AbilityConditionLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;
using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers drawing a number of cards and drawing up to a hand size.</summary>
internal static class AbilityDrawLowering
{
    internal static AbilityEffect.Draw Draw(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "player", "count");
        return new(Players(Required(fields, "player", location), location.Child("player")),
            NonnegativeCount(Required(fields, "count", location), location.Child("count")));
    }

    // A word names the player; {"player": P, "printed": "true"} draws up to the
    // printed hand size instead, which rr:printed says excludes modifiers. The
    // object form is the engine's spelling.
    internal static AbilityEffect.DrawToHandSize ToHandSize(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.Map) return new(LowerPlayer(value, location), Printed: false);
        var fields = Fields(value, location, "player", "printed");
        if (fields.TryGetValue("printed", out var printed)) FixedWord(printed, location.Child("printed"), "true");
        return new(LowerPlayer(Required(fields, "player", location), location.Child("player")),
            Printed: fields.ContainsKey("printed"));
    }
}

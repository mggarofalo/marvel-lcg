using static Marvel.Cards.Dsl.AbilityEffectLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers <c>atRandom</c>, cards drawn at random from players' hands.</summary>
/// <remarks>
/// No rule defines "at random"; the draw is ours. <c>docs/rng-contract.md</c>: it
/// takes one card at a time from the one seeded stream, each from the hand that
/// remains, player by player. Drawing when the ability is checked would consume
/// the stream, so only the action that takes the cards reads the selector:
/// <c>discard</c>, and <c>moveCard</c> out of the game. Any other place refuses it,
/// which is our choice.
/// </remarks>
internal static class AbilityRandomCardsLowering
{
    /// <summary>The selector, if <paramref name="value"/> is one.</summary>
    internal static AbilityCardSelection.AtRandom? TryLower(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.Map { Entries.Count: 1 } map
            || !map.Entries.TryGetValue("atRandom", out var argument)) return null;
        var child = location.Child("atRandom");
        var fields = Fields(argument, child, "player", "count");
        return new(Players(Required(fields, "player", child), child.Child("player")), Numeric(fields, "count", child));
    }
}

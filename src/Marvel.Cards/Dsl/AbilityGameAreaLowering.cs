using static Marvel.Cards.Dsl.AbilitySelectorLowering;
using static Marvel.Cards.Dsl.AbilityConditionLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers <c>createGameArea</c>: <c>{"createGameArea": {"player", "scheme"}}</c>.</summary>
/// <remarks>
/// <c>pack:mc11:areas</c>: "create your own game area and place this scheme in it.
/// To do this, place your stage 3A on the table directly in front of your play
/// area." Creating the area and placing its scheme are one instruction because
/// the rule defines the one by the other. The field names are ours.
/// </remarks>
internal static class AbilityGameAreaLowering
{
    internal static AbilityGameAreaEffect.CreateGameArea Create(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "player", "scheme");
        return new(LowerPlayer(Required(fields, "player", location), location.Child("player")),
            Selected(fields, "scheme", location));
    }
}

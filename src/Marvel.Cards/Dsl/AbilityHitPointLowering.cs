using static Marvel.Cards.Dsl.AbilityBookLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;
using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers <c>setHitPoints</c>: the dial of one card, and the value it is set to.</summary>
/// <remarks>
/// rr:hit-points.2: "An identity's or villain's hit point dial represents their remaining hit
/// points." A card sets a dial to a number it writes, or to "its printed hit point value"
/// (rr:printed, rr:base-value). So the amount is a written positive integer, a written per-player
/// value, or a measure of one printed characteristic of one bound card. Refusing every other
/// amount is ours: no printed text sets a dial to a value that modifiers or tokens change.
/// </remarks>
internal static class AbilityHitPointLowering
{
    internal static AbilityEffect.SetHitPoints Lower(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "card", "amount");
        var amount = location.Child("amount");
        var remaining = Number(Required(fields, "amount", location), amount);
        return Admitted(remaining)
            ? new(Selected(fields, "card", location), remaining)
            : throw amount.Error(
                "a hit-point dial is set to a positive integer, a positive per-player value, or a measure of a printed characteristic of one bound card");
    }

    private static bool Admitted(AbilityNumber remaining) => remaining switch
    {
        AbilityNumber.Constant written => written.Value > 0,
        AbilityNumber.PerPlayer written => written.Value > 0,
        AbilityNumber.Measure measure => measure is
        {
            Recorded: null, Reading: AbilityMeasureReading.Total, Field: AbilityStatistic.Characteristic { Base: true },
            Of: AbilityCardSelection.Bound or AbilityCardSelection.Named,
        },
        _ => false,
    };
}

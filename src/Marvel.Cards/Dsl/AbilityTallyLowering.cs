using System.Collections.Immutable;
using Marvel.Cards.Run;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers a measure over a tally: <c>removed</c>.</summary>
/// <remarks>
/// A tally is one number, so a measure over one takes <c>of</c> alone: it has no cards to read a
/// statistic from and nothing to filter. Each limit on where it may be read is ours.
/// </remarks>
internal static class AbilityTallyLowering
{
    /// <summary>The tally a measure names, or null when it names cards or a payment.</summary>
    internal static AbilityTally? Of(AbilityValue measure) =>
        measure is AbilityValue.Map map && map.Entries.TryGetValue("of", out var of) && of is AbilityValue.Word word
            ? word.Value switch
            {
                "removed" => AbilityTally.Removed,
                _ => null,
            }
            : null;

    /// <summary>A tally measure standing where any number stands.</summary>
    internal static AbilityNumber Lower(AbilityValue value, AbilityTally tally, AbilityLocation location)
    {
        Fields(value, location, "of");
        return new AbilityNumber.Tallied(tally);
    }

    /// <summary>Refuses a tally read in an ability that cannot produce one number for it.</summary>
    internal static void Validate(ImmutableArray<AbilityEffect> cost, AbilityLocation location, IReadOnlyList<AbilityEffect> nodes)
    {
        bool read = nodes.SelectMany(node => AbilityEffectStructure.EffectNumbers(node).SelectMany(AbilityPaymentMeasureLowering.Leaves)
            .Concat(AbilityEffectStructure.EffectConditions(node).SelectMany(AbilityPaymentMeasureLowering.Leaves)))
            .Any(number => number is AbilityNumber.Tallied { Of: AbilityTally.Removed });
        if (!read) return;
        string[] counters = [.. cost.Concat(nodes).Select(node => node switch
            {
                AbilityCounterEffect.RemoveCounters removal => removal.Counter,
                AbilityCostEffect.RemoveChosenCounters removal => removal.Counter,
                _ => null,
            }).OfType<string>().Distinct(StringComparer.Ordinal)];
        if (counters.Length == 0)
            throw location.Error("'removed' is the number of counters this ability removed: no removeCounters stands in its cost or its effect");
        // One number cannot say how many of each kind left.
        if (counters.Length > 1)
            throw location.Error("'removed' is one number: this ability removes counters of more than one name");
    }
}

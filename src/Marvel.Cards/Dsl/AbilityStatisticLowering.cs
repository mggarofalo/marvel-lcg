using Marvel.Cards.Run;
using Marvel.Rules.Play;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers the name of a statistic of a card: the one closed set an amount reads of cards.</summary>
/// <remarks>
/// A statistic is a fact a card prints (rr:printed), a token on it or a quantity derived from one,
/// or a characteristic. A characteristic is no DSL word: the engine's own catalog says which
/// fields a card prints a value for, and any of them is read. Its current value takes every
/// active modifier (rr:modifiers); <c>printed</c> reads the base value alone (rr:base-value: "a
/// defined value before modifiers are applied"). The names of the others are ours.
/// </remarks>
internal static class AbilityStatisticLowering
{
    /// <summary>The statistic <paramref name="name"/> spells, or null when it spells none.</summary>
    internal static AbilityStatistic? Named(string name, bool printed, AbilityLocation location)
    {
        var statistic = name switch
        {
            "cost" => AbilityStatistics.Cost,
            "printedResources" => new AbilityStatistic.Printed(AbilityPrintedStatistic.PrintedResources),
            "boostIcons" => AbilityStatistics.BoostIcons,
            "type" => new AbilityStatistic.Printed(AbilityPrintedStatistic.CardType),
            "traits" => new AbilityStatistic.Printed(AbilityPrintedStatistic.Traits),
            "star" => new AbilityStatistic.Printed(AbilityPrintedStatistic.Star),
            "threat" => AbilityStatistics.Threat,
            "damage" => AbilityStatistics.Damage,
            "remainingHealth" => AbilityStatistics.RemainingHealth,
            // "that power", of any character, while a basic power is in use (BasicUse.Power); no state field.
            BasicUse.InUse => AbilityStatistics.Current(name),
            _ => AbilityPrintedCharacteristics.Prints(name) ? new AbilityStatistic.Characteristic(name, printed) : null,
        };
        // One spelling: a cost, an icon, a type and a trait are printed facts already, and a
        // token and the power in use have no printed value.
        if (printed && statistic is not (null or AbilityStatistic.Characteristic { Base: true }))
            throw location.Error($"'{name}' has no printed value apart from the one it reads; 'printed' is for a characteristic modifiers change");
        return statistic;
    }

    /// <summary>Whether the row asks for the printed value: the yes of draw's slot of the same name. A no is not written (one spelling).</summary>
    internal static bool Printed(IReadOnlyDictionary<string, AbilityValue> fields, AbilityLocation location)
    {
        if (!fields.TryGetValue("printed", out var printed)) return false;
        AbilityLowering.FixedWord(printed, location.Child("printed"), "true");
        return true;
    }

    /// <summary>Whether cards are ranked by the statistic: one number of one card, which the power in use is not.</summary>
    internal static bool Ranks(AbilityStatistic statistic) => statistic
        is AbilityStatistic.Quantity or AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Cost }
        or AbilityStatistic.Characteristic { Field: not BasicUse.InUse };

    /// <summary>Whether the statistic is read of the board: a token, or a value modifiers change.</summary>
    internal static bool IsCurrent(AbilityStatistic statistic) =>
        statistic is AbilityStatistic.Quantity or AbilityStatistic.Characteristic { Base: false };
}

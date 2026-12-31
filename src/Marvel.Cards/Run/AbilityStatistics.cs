using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>The statistics the engine itself names, so that no lowering or analysis spells one twice.</summary>
internal static class AbilityStatistics
{
    internal static readonly AbilityStatistic Cards = new AbilityStatistic.Cards();
    internal static readonly AbilityStatistic Cost = new AbilityStatistic.Printed(AbilityPrintedStatistic.Cost);
    internal static readonly AbilityStatistic BoostIcons = new AbilityStatistic.Printed(AbilityPrintedStatistic.BoostIcons);
    internal static readonly AbilityStatistic Threat = new AbilityStatistic.Quantity(AbilityCardQuantity.Threat);
    internal static readonly AbilityStatistic Damage = new AbilityStatistic.Quantity(AbilityCardQuantity.Damage);
    internal static readonly AbilityStatistic RemainingHealth = new AbilityStatistic.Quantity(AbilityCardQuantity.RemainingHealth);

    /// <summary>The hit points a card prints (rr:hit-points.1: an identity's "starting hit points").</summary>
    internal static readonly AbilityStatistic PrintedHealth =
        new AbilityStatistic.Characteristic(AbilityPrintedCharacteristics.Health, Base: true);

    /// <summary>The current value of an engine field.</summary>
    internal static AbilityStatistic Current(string field) => new AbilityStatistic.Characteristic(field, Base: false);

    /// <summary>Whether the statistic gives a card values a count tells apart, where every other gives it one number.</summary>
    internal static bool HasValues(AbilityStatistic statistic) => statistic is AbilityStatistic.Cards
        or AbilityStatistic.Printed { Kind: not (AbilityPrintedStatistic.Cost or AbilityPrintedStatistic.BoostIcons) };

    /// <summary>The total of one statistic over the cards of a selection that is not a receipt of recorded cards.</summary>
    internal static AbilityNumber.Measure Total(AbilityCardSelection cards, AbilityStatistic statistic) =>
        new(cards, statistic, AbilityMeasureReading.Total, null);
}

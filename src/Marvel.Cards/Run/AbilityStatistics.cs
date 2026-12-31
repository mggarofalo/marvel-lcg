using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>Names the statistic each older value record reads, so that one reader answers them all.</summary>
internal static class AbilityStatistics
{
    internal static readonly AbilityStatistic Cost = new AbilityStatistic.Printed(AbilityPrintedStatistic.Cost);

    internal static AbilityStatistic Of(AbilityCardRank rank) => rank switch
    {
        AbilityCardRank.Cost => Cost,
        AbilityCardRank.Attack => new AbilityStatistic.Characteristic("attack", Base: false),
        AbilityCardRank.Scheme => new AbilityStatistic.Characteristic("scheme", Base: false),
        AbilityCardRank.PrintedHealth => new AbilityStatistic.Characteristic(AbilityPrintedCharacteristics.Health, Base: true),
        AbilityCardRank.RemainingHealth => new AbilityStatistic.Quantity(AbilityCardQuantity.RemainingHealth),
        AbilityCardRank.Threat => new AbilityStatistic.Quantity(AbilityCardQuantity.Threat),
        _ => throw new InvalidOperationException("Unknown compiled card rank"),
    };

    internal static AbilityStatistic Of(AbilityCardNumberProperty property) => property switch
    {
        AbilityCardNumberProperty.Threat => new AbilityStatistic.Quantity(AbilityCardQuantity.Threat),
        AbilityCardNumberProperty.Damage => new AbilityStatistic.Quantity(AbilityCardQuantity.Damage),
        AbilityCardNumberProperty.RemainingHealth => new AbilityStatistic.Quantity(AbilityCardQuantity.RemainingHealth),
        AbilityCardNumberProperty.StartingHealth => new AbilityStatistic.Characteristic(AbilityPrintedCharacteristics.Health, Base: true),
        AbilityCardNumberProperty.BoostIcons => new AbilityStatistic.Printed(AbilityPrintedStatistic.BoostIcons),
        _ => throw new InvalidOperationException("Unknown compiled card number"),
    };

    internal static AbilityStatistic Of(AbilityReceiptField field) => field switch
    {
        AbilityReceiptField.Cards => new AbilityStatistic.Cards(),
        AbilityReceiptField.PrintedResources => new AbilityStatistic.Printed(AbilityPrintedStatistic.PrintedResources),
        AbilityReceiptField.PrintedCost => Cost,
        AbilityReceiptField.BoostIcons => new AbilityStatistic.Printed(AbilityPrintedStatistic.BoostIcons),
        AbilityReceiptField.CardType => new AbilityStatistic.Printed(AbilityPrintedStatistic.CardType),
        AbilityReceiptField.Traits => new AbilityStatistic.Printed(AbilityPrintedStatistic.Traits),
        AbilityReceiptField.StarIcon => new AbilityStatistic.Printed(AbilityPrintedStatistic.Star),
        _ => throw new InvalidOperationException("Unknown compiled receipt field"),
    };
}

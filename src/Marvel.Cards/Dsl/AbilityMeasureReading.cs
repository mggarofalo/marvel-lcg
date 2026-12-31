namespace Marvel.Cards.Dsl;

/// <summary>How a measure combines the values its statistic gives each card.</summary>
public enum AbilityMeasureReading
{
    /// <summary>Every value, added up: icons and traits count one each, a cost counts its amount.</summary>
    Total,
    /// <summary>The number of different values among all the cards.</summary>
    Distinct,
    /// <summary>The size of the largest group of cards that share one value.</summary>
    MostCommon,
}

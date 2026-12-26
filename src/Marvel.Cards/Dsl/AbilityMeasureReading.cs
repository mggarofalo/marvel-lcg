namespace Marvel.Cards.Dsl;

/// <summary>How a measure combines the values its field gives each receipt card.</summary>
public enum AbilityMeasureReading
{
    /// <summary>Every value, added up: icons and traits count one each, a cost counts its amount.</summary>
    Total,
    /// <summary>The number of different values among all the receipt's cards.</summary>
    Distinct,
}

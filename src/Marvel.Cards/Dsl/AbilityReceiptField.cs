namespace Marvel.Cards.Dsl;

/// <summary>What a measure reads from each card of its receipt.</summary>
/// <remarks>
/// Each field gives a card some values: a measure totals them or counts the
/// different ones. The set of fields is the engine's choice of what printed
/// text has needed so far.
/// </remarks>
public enum AbilityReceiptField
{
    /// <summary>The card itself, one value per card, so a total counts the receipt's cards.</summary>
    Cards,
    /// <summary>Every printed resource icon on the card, wild included, without generator multipliers.</summary>
    PrintedResources,
    /// <summary>The card's printed resource cost.</summary>
    PrintedCost,
    /// <summary>The boost icons on the card, counted once per resolution.</summary>
    BoostIcons,
    /// <summary>The card's printed card type.</summary>
    CardType,
    /// <summary>The card's traits as its facts give them.</summary>
    Traits,
    /// <summary>One value when the card prints a star icon in its boost area.</summary>
    StarIcon,
}

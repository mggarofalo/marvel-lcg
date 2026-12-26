namespace Marvel.Cards.Dsl;

/// <summary>What a measure reads from each card of a receipt.</summary>
public enum AbilityReceiptField
{
    /// <summary>The card itself, so the measure counts the receipt's cards.</summary>
    Cards,
    /// <summary>Every printed resource icon on the card, wild included, without generator multipliers.</summary>
    PrintedResources,
}

namespace Marvel.Cards.Dsl;

/// <summary>Whether an effect record may stand before the arrow, and how it is paid there.</summary>
public enum AbilityPaymentPosition
{
    /// <summary>Paid with the other parts of the cost, in one decision and in full (rr:cost.5, rr:cost.10).</summary>
    Paid,
    /// <summary>Not a cost: the record is refused before the arrow when the book loads.</summary>
    NotBeforeArrow,
}

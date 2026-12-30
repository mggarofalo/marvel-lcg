namespace Marvel.Cards.Dsl;

/// <summary>The part of a payment a measure reads: what was paid, or what was generated beyond it.</summary>
/// <remarks>
/// rr:cost.3.1: "Resources generated to pay for an ability on a card are considered to have been
/// paid for that card". rr:cost.4.1: resources beyond the cost "are considered to have been
/// overpaid for that cost and were not paid for that cost".
/// </remarks>
public enum AbilityPaymentPart
{
    /// <summary>The resources paid for the cost.</summary>
    Paid,
    /// <summary>The resources generated beyond the cost.</summary>
    Overpaid,
}

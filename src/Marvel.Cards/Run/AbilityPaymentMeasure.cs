using Marvel.Cards.Dsl;
using Marvel.Rules.Play;

namespace Marvel.Cards.Run;

/// <summary>Evaluates a measure over a payment.</summary>
internal static class AbilityPaymentMeasure
{
    internal static long Amount(AbilityExpressionContext context, AbilityNumber.Payment payment) => payment switch
    {
        { Part: AbilityPaymentPart.Paid, Resource: { } resource } => AbilityPaidResourceQuery.Count(context, resource),
        { Part: AbilityPaymentPart.Overpaid } => AbilityEntryResourceQuery.Overpaid(context, payment.Resource),
        // The lowering writes the number paid without a type as the chosen number's result.
        _ => throw new RulesNotImplementedException("the number of resources paid is kept only for a cost of a chosen number"),
    };
}

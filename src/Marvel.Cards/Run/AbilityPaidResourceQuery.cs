using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>Reads the committed payment that belongs to the current ability's source.</summary>
/// <remarks>
/// rr:cost.3.1: "Resources generated to pay for an ability on a card are considered to have been
/// paid for that card". Each resource counts as the type its payer declared (rr:wild-resource.1).
/// </remarks>
internal static class AbilityPaidResourceQuery
{
    /// <summary>The kind of the lasting effect that records one paid type of a played event.</summary>
    internal const string MarkerPrefix = "paid:";

    /// <summary>The type a condition asks was paid, when it is "at least one resource of this type was paid".</summary>
    internal static char? Type(AbilityCondition condition) => condition is AbilityCondition.AtLeast
    {
        Value: AbilityNumber.Payment { Part: AbilityPaymentPart.Paid, Resource: { } resource },
        Count: AbilityNumber.Constant { Value: 1 },
    } ? resource : null;

    /// <summary>How many resources were paid as <paramref name="resource"/>.</summary>
    internal static long Count(AbilityExpressionContext context, char resource)
    {
        // Entry responses on the played card inspect its original price receipt,
        // independently of resources paid for the response itself.
        if (context.Occurrence.Entry.CardPlayPayment is { } entryPayment
            && entryPayment.Card == context.Source.ObjectId)
            return entryPayment.Count(context.Source, context.Player, resource);

        int arrow = context.Payment.Count(paid => paid == resource);
        if (arrow > 0) return arrow;
        return context.World.Effects.Active().Where(effect =>
                effect.Card == context.Source.ObjectId
                && string.Equals(effect.Kind, MarkerPrefix + resource, StringComparison.Ordinal))
            .Sum(effect => effect.Amount);
    }
}

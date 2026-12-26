using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Reads a measure from the receipt its resolution has recorded so far.</summary>
internal static class AbilityMeasureEvaluation
{
    internal static long Amount(AbilityExpressionContext context, AbilityNumber.Measure measure)
    {
        IEnumerable<Card> cards = measure.Of switch
        {
            AbilityReceipt.Discarded => context.Discarded,
            // Engine choice: object-id order, so the read never depends on set order.
            AbilityReceipt.Exhausted => context.Bindings.ExhaustedForCost.Order().Select(id => context.World.Cards[id]),
            _ => throw new InvalidOperationException("Unknown compiled receipt"),
        };
        return measure.Field switch
        {
            AbilityReceiptField.Cards => cards.LongCount(),
            AbilityReceiptField.PrintedResources => cards.Sum(card =>
                (long)Resources.GeneratedBy(card.FaceId, context.World.Facts).Length),
            _ => throw new InvalidOperationException("Unknown compiled receipt field"),
        };
    }
}

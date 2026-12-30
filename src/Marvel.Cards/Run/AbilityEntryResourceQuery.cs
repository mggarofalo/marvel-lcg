using Marvel.Rules.Play;

namespace Marvel.Cards.Run;

/// <summary>Reads excess from the exact physical source's completed entry payment.</summary>
internal static class AbilityEntryResourceQuery
{
    /// <summary>The resources generated beyond the entry cost: all of them, or those of one type.</summary>
    internal static long Overpaid(AbilityExpressionContext context, char? resource) =>
        resource is { } type ? Overpaid(context, type) : Receipt(context) is { } payment ? payment.Excess : 0;

    /// <summary>The overpaid icons usable as one type.</summary>
    /// <remarks>
    /// rr:cost.4.1: generated resources beyond the cost "were not paid for that
    /// cost". rr:wild-resource.1: when a player generates a wild resource "they may
    /// specify which resource type" it is being used as. The payment receipt records
    /// no declaration for an overpaid icon, so the engine chooses to count each
    /// overpaid wild as declared the type asked for. A paid declaration consumes its own printed
    /// type first and a wild icon otherwise. Its only reader is Wasp (13012), whose
    /// printed cost is 0, so no paid declaration reaches this order today: a mutant
    /// that always consumes a wild icon survives as equivalent for admitted content.
    /// </remarks>
    private static long Overpaid(AbilityExpressionContext context, char type)
    {
        if (Receipt(context) is not { } payment) return 0;
        var remaining = payment.Generated.GroupBy(icon => icon).ToDictionary(group => group.Key, group => group.Count());
        foreach (char paid in payment.Paid)
        {
            char consumed = paid != Resources.Wild && remaining.GetValueOrDefault(paid) > 0 ? paid : Resources.Wild;
            if (remaining.GetValueOrDefault(consumed) > 0) remaining[consumed]--;
        }
        return remaining.GetValueOrDefault(type) + (type == Resources.Wild ? 0 : remaining.GetValueOrDefault(Resources.Wild));
    }

    private static EntryPayment? Receipt(AbilityExpressionContext context)
    {
        // No receipt means no resources were generated for this entry, including free puts.
        if (context.Occurrence.Entry.EntryPayment is not { } payment) return null;
        if (!context.Bindings.SourceBindingIsCurrent(context.Source)) return null;
        return payment.MatchesPending(context.Source, context.Player)
            || payment.MatchesEntered(context.Source, context.Player) ? payment : null;
    }
}

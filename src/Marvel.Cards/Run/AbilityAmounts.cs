namespace Marvel.Cards.Run;

/// <summary>Shared arithmetic for accumulated ability amounts.</summary>
internal static class AbilityAmounts
{
    internal static long SaturatingSum(long own, IEnumerable<long> rest) => SaturatingTotal(rest.Prepend(own));

    /// <summary>The exact sum of amounts of either sign, held at the least or greatest value when it lies beyond them.</summary>
    /// <remarks>
    /// Our choice: no rule says what a value beyond the engine's range is, so it stays at the
    /// bound. Only the total is held there: the order of the amounts never changes the answer.
    /// </remarks>
    internal static long SaturatingTotal(IEnumerable<long> amounts)
    {
        Int128 total = 0;
        foreach (long amount in amounts)
        {
            total += amount;
        }
        return (long)Int128.Clamp(total, long.MinValue, long.MaxValue);
    }

    /// <summary>The exact product of amounts of either sign, held at the least or greatest value when it lies beyond them.</summary>
    /// <remarks>
    /// Our choice, as for a sum: only the product is held at the bound, so the order of the
    /// amounts never changes the answer. An empty product is one.
    /// </remarks>
    internal static long SaturatingProduct(IEnumerable<long> amounts)
    {
        // A magnitude at or beyond 2^63 already lies beyond every long but the least, and no
        // factor of one or more brings it back, so it is held there and the multiplying stops.
        Int128 limit = (Int128)long.MaxValue + 1, magnitude = 1;
        bool negative = false;
        foreach (long amount in amounts)
        {
            if (amount == 0) return 0;
            negative ^= amount < 0;
            magnitude = Int128.Min(limit, magnitude * Int128.Abs(amount));
        }
        return (long)Int128.Clamp(negative ? -magnitude : magnitude, long.MinValue, long.MaxValue);
    }

    internal static long SaturatingMultiply(long left, long right) =>
        left <= 0 || right <= 0 ? 0
        : left > long.MaxValue / right ? long.MaxValue
        : left * right;
}

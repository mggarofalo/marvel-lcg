namespace Marvel.Cards.Run;

/// <summary>Shared arithmetic for accumulated ability amounts.</summary>
internal static class AbilityAmounts
{
    internal static long SaturatingSum(long own, IEnumerable<long> rest)
    {
        foreach (long amount in rest)
        {
            own = amount > long.MaxValue - own ? long.MaxValue : own + amount;
        }
        return own;
    }

    /// <summary>The sum of amounts of either sign, held at the least or greatest value instead of wrapping.</summary>
    /// <remarks>Our choice: no rule says what a value beyond the engine's range is, so it stays at the bound.</remarks>
    internal static long SaturatingTotal(IEnumerable<long> amounts)
    {
        long total = 0;
        foreach (long amount in amounts)
        {
            total = amount > 0 && total > long.MaxValue - amount ? long.MaxValue
                : amount < 0 && total < long.MinValue - amount ? long.MinValue
                : total + amount;
        }
        return total;
    }

    internal static long SaturatingMultiply(long left, long right) =>
        left <= 0 || right <= 0 ? 0
        : left > long.MaxValue / right ? long.MaxValue
        : left * right;
}

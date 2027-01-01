namespace Marvel.Rules.Play;

/// <summary>A card-defined pool of all-purpose counters placed as it enters play.</summary>
/// <param name="Type">The name the card gives the counters.</param>
/// <param name="Fixed">The counters placed whatever the number of players.</param>
/// <param name="PerPlayer">
/// The counters placed for each player, as the per-player icon multiplies a printed value
/// (<c>rr:per-player-icon</c>).
/// </param>
/// <param name="Uses">Whether the pool comes from the Uses keyword.</param>
/// <remarks>
/// Fanaticism (16110) prints "1 fury counter, plus 1 per hero additional fury counters": one
/// fixed and one per player.
/// </remarks>
public sealed record CardCounterPool(string Type, int Fixed, int PerPlayer, bool Uses)
{
    /// <summary>The counters this pool places when its card enters play with <paramref name="players"/> players.</summary>
    public long StartingFor(int players) => checked(Fixed + ((long)PerPlayer * players));
}

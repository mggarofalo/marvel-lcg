namespace Marvel.View;

/// <summary>The one public name every presentation uses for a seat.</summary>
/// <remarks>
/// The name is the seat's public player name, which does not change with the seat's form. The fallback
/// for a seat the snapshot does not describe is our choice: its one-based number, "Player 2".
/// </remarks>
public static class PublicSeatName
{
    /// <summary>Names <paramref name="seat"/> from the public seat facts.</summary>
    public static string Of(IEnumerable<PlayerDescriptor> players, int seat)
    {
        ArgumentNullException.ThrowIfNull(players);
        return players.FirstOrDefault(player => player.Seat == seat)?.Name ?? $"Player {seat + 1}";
    }
}

namespace Marvel.Rules.Timing;

/// <summary>One attack, thwart or enemy activation, named so an effect can last exactly as long as it does.</summary>
/// <remarks>
/// <para>
/// rr:lasting-effects gives "until the end of this attack" as a duration: the bound is one
/// particular attack, not the next attack to end. rr:lasting-effects.5: such an effect "expires as
/// soon as the timing point specified by its duration is reached", which is the end of that
/// activity and of no other, however activities nest.
/// </para>
/// <para>
/// An enemy's attack or scheme is its activation (rr:activation: "Whenever an enemy attacks or
/// schemes, it is considered to have activated"), so the activation's id names it. A player's
/// attack or thwart is named by the agenda frame of its operation. Both ids, and telling the two
/// apart by <see cref="Enemy"/>, are our choices; the rulebook has no name for either.
/// </para>
/// </remarks>
/// <param name="Enemy">Whether an enemy's activation, and not a player's attack or thwart, is meant.</param>
/// <param name="Id">The activation id, or the agenda frame of the player's operation.</param>
public readonly record struct Activity(bool Enemy, long Id)
{
    /// <summary>The enemy activation with this id.</summary>
    public static Activity OfEnemy(int activation) => new(true, activation);

    /// <summary>The player attack or thwart scheduled in this agenda frame.</summary>
    public static Activity OfPlayer(long frame) => new(false, frame);
}

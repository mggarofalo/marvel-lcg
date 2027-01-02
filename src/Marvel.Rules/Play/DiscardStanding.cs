using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>Whether one scheduled discard from play still stands while its window is open.</summary>
/// <remarks>
/// <para>
/// <c>rr:replacement-effect.1</c>: "When an effect is replaced, it is no longer
/// considered imminent and no further interrupts or responses to that effect can
/// be triggered", and "the original effect is treated as if it did not occur".
/// </para>
/// <para>
/// Engine choice: a replacement that keeps the card in play is recorded here, on
/// the step, and the step stays on the agenda and applies as a discard that moves
/// nothing. The step is not cancelled, so what was scheduled behind it still runs
/// and the instruction that asked for the discard still gets its receipt.
/// </para>
/// </remarks>
/// <param name="pending">The discard.</param>
public sealed class DiscardStanding(PendingDiscard pending)
{
    /// <summary>The discard.</summary>
    public PendingDiscard Pending { get; } = pending;

    /// <summary>Whether a replacement kept the card in play.</summary>
    public bool Kept { get; private set; }

    /// <summary>Whether the discard is still about to happen: not replaced in place, and the copy still in play.</summary>
    public bool Imminent(World world) => !Kept && Pending.Imminent(world);

    internal void Keep() => Kept = true;
}

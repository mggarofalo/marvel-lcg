using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>One card's discard from play: its observed would-be-discarded interrupt window and the discard, or the discard alone.</summary>
/// <param name="Pending">The discard.</param>
/// <param name="Completion">The containing ability's receipt, or null.</param>
/// <param name="Part">Which part of the receipt this card completes.</param>
public sealed record CardDiscardOperation(PendingDiscard Pending, EffectCompletion? Completion, int Part) : AgendaOperation
{
    /// <summary>Whether this discard still stands, read by every occurrence built for this step.</summary>
    public DiscardStanding Standing { get; } = new(Pending);

    /// <summary>Whether the card's window has closed and this step only places it, after its attachments' discards.</summary>
    public bool Placing { get; init; }

    /// <inheritdoc/>
    public override string What => Placing ? CardDiscarding.Placement : CardDiscarding.WouldDiscard;
    /// <inheritdoc/>
    private protected override AgendaProcedureKind ProcedureOwner => AgendaProcedureKind.Discarding;

    internal Occurrence Occurrence(int id, State.World world) => Placing
        ? new(id, [CardDiscarding.Placement], Subject: Pending.Card)
        : CardDiscarding.Occurrence(id, world, Pending);
}

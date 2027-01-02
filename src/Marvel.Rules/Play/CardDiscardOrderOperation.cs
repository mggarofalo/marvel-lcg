namespace Marvel.Rules.Play;

/// <summary>Several cards one instruction discards from play, before the order they are taken in is settled.</summary>
/// <param name="Pendings">The discards, in the instruction's order; a card's position is its part of the receipt.</param>
/// <param name="Completion">The containing ability's receipt, one part per card, or null.</param>
/// <param name="Chosen">The cards whose place a player has already chosen, in that order.</param>
public sealed record CardDiscardOrderOperation(
    IReadOnlyList<PendingDiscard> Pendings, EffectCompletion? Completion, IReadOnlyList<int> Chosen) : AgendaOperation
{
    /// <inheritdoc/>
    public override string What => CardDiscardOrder.Ordering;
    /// <inheritdoc/>
    private protected override AgendaProcedureKind ProcedureOwner => AgendaProcedureKind.Discarding;
}

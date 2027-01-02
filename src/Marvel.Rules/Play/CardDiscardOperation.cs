using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>One card's discard from play with an observed would-be-discarded interrupt window before it.</summary>
/// <param name="Pending">The discard.</param>
/// <param name="Completion">The containing ability's receipt, or null.</param>
/// <param name="Part">Which part of the receipt this card completes.</param>
public sealed record CardDiscardOperation(PendingDiscard Pending, EffectCompletion? Completion, int Part) : AgendaOperation
{
    /// <inheritdoc/>
    public override string What => CardDiscarding.WouldDiscard;
    /// <inheritdoc/>
    private protected override AgendaProcedureKind ProcedureOwner => AgendaProcedureKind.Discarding;

    internal Occurrence Occurrence(int id, State.World world) => CardDiscarding.Occurrence(id, world, Pending);
}

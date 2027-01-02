namespace Marvel.Rules.Play;

/// <summary>The rest of the round's ending, after the Temporary cards whose discards had to wait.</summary>
/// <param name="Owner">The phase-ending step this frame finishes.</param>
/// <param name="Answered">The Temporary cards' discards already given their windows.</param>
public sealed record PhaseEndResumeOperation(PhaseStep Owner, IReadOnlyList<PendingDiscard> Answered)
    : AgendaOperation
{
    /// <summary>Engine-chosen name of the frame that ends the round after its Temporary cards' discards.</summary>
    public const string Resume = "EndRoundAfterTemporaryDiscards";

    /// <inheritdoc/>
    public override string What => Resume;

    /// <inheritdoc/>
    private protected override AgendaProcedureKind ProcedureOwner => AgendaProcedureKind.PhaseTransition;
}

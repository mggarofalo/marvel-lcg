using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>State owned by the CharacterThwart procedure.</summary>
public sealed record CharacterThwartOperation(CharacterThwart Thwart) : AgendaOperation
{
    /// <summary>Whether this activity has left through its exit, so what lasted for it has ended.</summary>
    internal bool Over { get; set; }

    /// <inheritdoc/>
    public override string What => Steps.CharacterThwarts;
    /// <inheritdoc/>
    private protected override AgendaProcedureKind ProcedureOwner => AgendaProcedureKind.Attack;
}

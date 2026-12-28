using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>State owned by the CharacterAttack procedure.</summary>
public sealed record CharacterAttackOperation(CharacterAttack Attack) : AgendaOperation
{
    internal AttackDamageReflection? Reflection { get; set; }
    internal (int Card, int Incarnation)? Prevented { get; set; }

    /// <summary>Whether this activity has left through its exit, so what lasted for it has ended.</summary>
    internal bool Over { get; set; }

    /// <inheritdoc/>
    public override string What => Steps.CharacterAttacks;
    /// <inheritdoc/>
    private protected override AgendaProcedureKind ProcedureOwner => AgendaProcedureKind.Attack;
}

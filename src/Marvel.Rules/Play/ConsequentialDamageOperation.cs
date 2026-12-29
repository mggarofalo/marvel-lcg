using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>State owned by the ConsequentialDamage procedure.</summary>
public sealed record ConsequentialDamageOperation(ConsequentialDamageKind Kind,
    int Character = -1) : AgendaOperation
{
    /// <summary>The stat substituted for this exact ally thwart.</summary>
    public bool UsesAttack { get; init; }

    /// <summary>Whether the ally used its basic power (rr:basic-power.1) and not a labelled ability.</summary>
    public bool Basic { get; init; }

    /// <summary>Whether an ability said the ally takes no consequential damage for this use (<see cref="ConsequentialDamageWaiver"/>).</summary>
    public bool Waived { get; init; }

    /// <summary>The card whose labelled ability the ally attacked or thwarted with; null for a basic power, which is made with no card.</summary>
    public int? Source { get; init; }

    /// <summary>The exact performer copy when captured by the initiating power.</summary>
    public int? PerformerIncarnation { get; init; }

    /// <inheritdoc/>
    public override string What => Kind switch
    {
        ConsequentialDamageKind.AllyConsequentialDamage => Steps.AllyConsequentialDamage,
        ConsequentialDamageKind.AllyThwartConsequentialDamage => Steps.AllyThwartConsequentialDamage,
        _ => throw new ArgumentOutOfRangeException(nameof(Kind)),
    };
    /// <inheritdoc/>
    private protected override AgendaProcedureKind ProcedureOwner => AgendaProcedureKind.Attack;
}

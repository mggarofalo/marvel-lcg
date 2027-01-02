using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>Routes suspended interpreter work without inspecting its frames.</summary>
public sealed record AbilityContinuationAgendaOperation(AbilityContinuationStage Stage)
    : AgendaOperation
{
    /// <summary>The interpreter-owned execution frame.</summary>
    public CardAbilityContinuation? Continuation { get; init; }
    /// <summary>The surrounding occurrence, retained for attack attribution.</summary>
    public Occurrence? Origin { get; init; }
    /// <summary>Whether a scheduled Special is the final Special in its sequence.</summary>
    public bool FinalSpecial { get; init; }
    /// <summary>The selected players whose each-player frames follow this one, in resolution order.</summary>
    /// <remarks>
    /// One player's frame is on the agenda at a time (<c>rr:each-player</c> resolves "one at a
    /// time"); the frame that ends a player's part schedules the next from this list. Holding
    /// the rest here rather than queueing every frame at once is the engine's choice.
    /// </remarks>
    public IReadOnlyList<int> RemainingPlayers { get; init; } = [];
    /// <summary>Whether a scheduled each-player frame is the last selected player.</summary>
    public bool FinalPlayer => RemainingPlayers.Count == 0;
    /// <summary>The reveal's one effective gained Surge instance.</summary>
    public bool SurgeGained { get; init; }
    /// <summary>Enemy activation completions that must precede resumption.</summary>
    public IReadOnlyList<int> AwaitedActivations { get; init; } = [];
    /// <inheritdoc/>
    private protected override AgendaProcedureKind ProcedureOwner => AgendaProcedureKind.AbilityContinuation;
    /// <inheritdoc/>
    public override string What => Stage switch
    {
        AbilityContinuationStage.Resume => Steps.ResumeAbility,
        AbilityContinuationStage.Choose => Steps.ChooseOption,
        AbilityContinuationStage.OrderPlayers => Steps.OrderEachPlayer,
        AbilityContinuationStage.ResolvePlayer => Steps.ResolveEachPlayer,
        AbilityContinuationStage.Special => Steps.ResolveSpecial,
        _ => throw new InvalidOperationException("unknown ability continuation stage"),
    };
}

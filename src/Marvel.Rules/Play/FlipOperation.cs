using Marvel.Rules.Events;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>A flip scheduled with its turn inside the timing window.</summary>
/// <remarks>
/// <c>rr:interrupt.3</c> resolves an interrupt before its triggering condition
/// does, so the card turns after the interrupt window and before the response
/// window. The receipt says afterwards whether the card turned; a flip that
/// could no longer happen completes with zero and has no response window
/// (<c>rr:response</c>). The payload is an engine choice.
/// </remarks>
/// <param name="Completion">Whether the flip happened, once the step has applied.</param>
public abstract record FlipOperation(EffectCompletion Completion) : AgendaOperation
{
    /// <inheritdoc/>
    private protected override AgendaProcedureKind ProcedureOwner => AgendaProcedureKind.Lifecycle;

    /// <summary>Which assignment of the receipt this flip is.</summary>
    internal virtual int Assignment => 0;

    /// <summary>Whether the step applied and the card did not turn.</summary>
    internal bool Ineffective => Completion.AppliedAt(Assignment) == 0;

    /// <summary>Completes a flip whose step is removed before it applies.</summary>
    internal void Cancel() => Completion.Complete(Assignment, 0);

    internal abstract Prompt? Apply(World world, PhaseStep step, List<GameEvent> events);
}

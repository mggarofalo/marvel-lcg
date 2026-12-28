using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

internal readonly record struct AbilityImmediateResult(bool Handled, bool ResolveEffect)
{
    internal long CancelledBoostIcons { get; init; }
    internal EffectCompletion? Completion { get; init; }
    internal bool ProcedureScheduled { get; init; }

    /// <summary>Whether the effect's outcome is the receipt of a procedure it scheduled, or nothing when it scheduled none.</summary>
    internal bool Deferred { get; init; }
}

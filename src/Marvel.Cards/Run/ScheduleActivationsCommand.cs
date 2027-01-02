using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Rules.Prompts;
using Marvel.Rules.Play;

namespace Marvel.Cards.Run;
/// <summary>The activations one <c>activate</c> effect makes, with the kind already decided.</summary>
/// <param name="Effect">The effect that makes them.</param>
/// <param name="Attack">Whether each is an attack; otherwise each is a scheme.</param>
/// <param name="Targets">Each enemy with the seat it activates against.</param>
/// <param name="Against">The attacked character's id, or -1 for the attacked player's identity.</param>
internal sealed record ScheduleActivationsCommand(
    AbilityEffect.ActivateEnemies Effect, bool Attack, ImmutableArray<ActivationTarget> Targets,
    int Against) : AbilityStructuralTransition
{
    /// <summary>Whether the effect reads its enemies again after each activation.</summary>
    internal bool Dynamic => Effect.Dynamic;
}

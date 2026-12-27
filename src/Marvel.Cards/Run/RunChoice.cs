using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Rules.Prompts;
using Marvel.Rules.Play;

namespace Marvel.Cards.Run;
internal sealed record RunChoice(
    AbilityEffect Effect, ChoiceFrame Frame, Card? Selection,
    bool BindsPlayerSelection,
    AbilityAdmissionResult Admission) : AbilityStructuralTransition
{
    internal bool RestoreOuterBinding { get; init; }

    /// <summary>The name the row gives the selected card inside <see cref="Effect"/>, if any.</summary>
    internal string? Name { get; init; }
}

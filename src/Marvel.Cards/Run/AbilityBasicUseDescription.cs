using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

/// <summary>Names the basic power a basic-use bonus adds to, from the trigger that offers it.</summary>
/// <remarks>
/// A context wrapper of the offer's description: the bonus record says only
/// "this basic use", and the trigger alone knows whether that use is an
/// attack or a thwart. The wording is ours.
/// </remarks>
internal static class AbilityBasicUseDescription
{
    /// <summary>The bonus named by its power, or null when the effect holds anything but plain bonuses.</summary>
    internal static string? Summary(AbilityEffect effect, string? trigger) => effect switch
    {
        AbilityEffect.BoostBasicUse { MatchingAlly: false, Variable: null } bonus =>
            // The condition answered says which power: one that may be either names none.
            (trigger is null ? [] : ActivityInitiation.Begins(trigger)) switch
            {
                [ActivityKind.Thwart] => $"Add {bonus.Amount} THW for this basic thwart only.",
                [ActivityKind.Attack] => $"Add {bonus.Amount} ATK for this basic attack only.",
                _ => null,
            },
        AbilityEffect.Sequence { Effects: [var first, .. var rest] } when Summary(first, trigger) is { } named
            && rest.All(other => other is AbilityEffect.BoostBasicUse or AbilityActivityEffect.Grant) =>
            named[..^1] + string.Concat(rest.Select(other => "; " + AbilityEffectPhrase.Clause(other))) + ".",
        _ => null,
    };
}

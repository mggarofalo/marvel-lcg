using Marvel.Cards.Dsl;
using Marvel.Rules.Play;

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
            trigger switch
            {
                BasicPowerTiming.HeroThwartInitiated => $"Add {bonus.Amount} THW for this basic thwart only.",
                BasicPowerTiming.HeroAttackInitiated or BasicPowerTiming.AllyAttackInitiated =>
                    $"Add {bonus.Amount} ATK for this basic attack only.",
                _ => null,
            },
        AbilityEffect.Sequence { Effects: [var first, .. var rest] } when Summary(first, trigger) is { } named
            && rest.All(other => other is AbilityEffect.BoostBasicUse or AbilityActivityEffect.Grant) =>
            named[..^1] + string.Concat(rest.Select(other => "; " + AbilityEffectPhrase.Clause(other))) + ".",
        _ => null,
    };
}

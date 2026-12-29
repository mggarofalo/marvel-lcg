using System.Collections.Frozen;
using System.Collections.Immutable;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>What a triggering condition says about the attack, thwart or activation its occurrence is.</summary>
/// <remarks>
/// <para>
/// An ability answering a condition resolves in a window of that condition's occurrence, so the
/// condition alone tells, before any game is played, which activity the ability can speak of as
/// "this attack" or "this thwart" (<see cref="Activities.For"/> finds it by the same occurrence
/// when the ability resolves). A book is checked against this when it loads, so a sentence that
/// can never have its activity is refused there and not found at a table.
/// </para>
/// <para>
/// The rulebook has no such table: it is read off where this engine produces each condition
/// (<see cref="StepConditions"/>, <see cref="BasicUse"/>, <see cref="CharacterAttackEnd"/>), and
/// keeping it as one table is our choice. A condition it does not list says nothing either way:
/// an Action, for one, may be taken while an enemy attacks.
/// </para>
/// </remarks>
public static class ActivityInitiation
{
    // The activity an occurrence carrying the condition begins.
    private static readonly FrozenDictionary<string, ImmutableArray<ActivityKind>> Begun = new Dictionary<string, ImmutableArray<ActivityKind>>
    {
        // rr:attack-player-ability-type.1 and .2; rr:attack-enemy-activation.step.1.
        [Steps.AttackInitiated] = [ActivityKind.Attack],
        // rr:thwart.1 and .2.
        [Steps.CharacterThwartsScheme] = [ActivityKind.Thwart],
        // rr:basic-power.1: the attack power or the thwart power.
        [BasicPowerTiming.Initiated] = [ActivityKind.Attack, ActivityKind.Thwart],
        // rr:activation: "Whenever an enemy attacks or schemes, it is considered to have activated".
        [Steps.EnemyActivates] = [ActivityKind.Activation],
        [Steps.EnemySchemes] = [ActivityKind.Activation],
    }.ToFrozenDictionary(StringComparer.Ordinal);

    // The activity that is over in every window of an occurrence carrying the condition.
    private static readonly FrozenDictionary<string, ActivityKind> Ended = new Dictionary<string, ActivityKind>
    {
        // rr:attack-enemy-activation.step.6, rr:attack-player-ability-type.6: responses to an attack follow its end.
        [Steps.AttackEnds] = ActivityKind.Attack,
        [Steps.BasicAttackEnds] = ActivityKind.Attack,
        [CharacterPowerTiming.ThwartEnds] = ActivityKind.Thwart,
        [BasicPowerTiming.ThwartEnds] = ActivityKind.Thwart,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>The kinds of activity an occurrence carrying this condition begins; none for any other condition.</summary>
    public static IReadOnlyList<ActivityKind> Begins(string condition) =>
        Begun.TryGetValue(condition, out var kinds) ? kinds : ImmutableArray<ActivityKind>.Empty;

    /// <summary>Whether an occurrence carrying this condition can be a character using a basic power.</summary>
    /// <remarks>rr:basic-power.1: a basic attack or a basic thwart; an enemy's activation is neither.</remarks>
    public static bool MayBeBasicPower(string condition) =>
        Begins(condition).Any(kind => kind is ActivityKind.Attack or ActivityKind.Thwart);

    /// <summary>Whether an effect begun by an ability answering this condition can never last for an activity of this kind.</summary>
    /// <remarks>
    /// rr:lasting-effects.6: such an effect "can only be initiated during that time period". The
    /// condition's own attack or thwart is over, and <see cref="Activities.For"/> then names
    /// nothing for it.
    /// </remarks>
    public static bool Over(string condition, ActivityKind kind) =>
        Ended.TryGetValue(condition, out var ended) && ended == kind;
}

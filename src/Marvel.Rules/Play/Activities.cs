using Marvel.Rules.Events;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>Finds the attack, thwart or activation in progress, and ends what it owns when it is over.</summary>
/// <remarks>
/// <para>
/// One identity (<see cref="Activity"/>) and one exit (<see cref="End"/>) serve a player's attack,
/// a player's thwart and an enemy's activation. rr:lasting-effects.5: an effect lasting for one
/// of them "expires as soon as the timing point specified by its duration is reached", so each
/// path on which an activity stops being in progress calls the exit for that activity and no
/// other: its normal end, an abort (rr:consequential-damage.2), a replaced or cancelled
/// activation (rr:activation.6).
/// </para>
/// <para>
/// Activities nest. A player's attack made while an enemy attacks, or while another player
/// attack resolves, is its own activity: what was begun for it ends with it, and what was begun
/// for the enclosing one stays. Reading the nesting off the agenda, innermost first, is our
/// choice; the agenda already holds a player's operation, and an activation's completion
/// sentinel, for exactly as long as each is in progress.
/// </para>
/// </remarks>
public static class Activities
{
    /// <summary>The activity of one kind that an effect begun in <paramref name="occurrence"/> lasts for.</summary>
    /// <remarks>
    /// rr:lasting-effects.6: such an effect "can only be initiated during that time period", so
    /// there is none once the game is over or no such activity is in progress. Which one is
    /// decided by position: the activity the occurrence itself belongs to, and otherwise the
    /// innermost one in progress. An occurrence that belongs to an activity already over names
    /// nothing, although another of that kind may enclose it; that reading is ours.
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="occurrence">The occurrence the effect is begun in.</param>
    /// <param name="kind">What the effect says it lasts for.</param>
    public static Activity? For(World world, Occurrence? occurrence, ActivityKind kind)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (world.IsOver) return null;
        if (Own(world, occurrence, kind) is { } own) return own.Over ? null : own.Activity;
        // rr:attack-enemy-activation.step.6: in the window after "The attack ends" that attack is over.
        if (kind == ActivityKind.Attack && occurrence?.Is(Steps.AttackEnds) == true) return null;
        foreach (var open in Open(world))
            if (open.Is(kind)) return open.Activity;
        return null;
    }

    /// <summary>Whether this activity is still in progress: begun, and neither ended nor aborted.</summary>
    /// <remarks>
    /// False in the response window after a player's attack ends, where
    /// <see cref="AttackScope"/> still names that attack: nothing begun there can end with it.
    /// </remarks>
    public static bool InProgress(World world, Activity activity)
    {
        ArgumentNullException.ThrowIfNull(world);
        return Open(world).Any(open => open.Activity == activity);
    }

    /// <summary>The attack whose damage is being dealt or bounded, or null outside one.</summary>
    /// <remarks>
    /// Unlike <see cref="For"/>, a player's attack still names its scope through the response
    /// window after it ends, where what the attack did is still being counted.
    /// </remarks>
    public static Activity? AttackScope(World world)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (world.Agenda.PlayerAttackScope() is { } frame) return Activity.OfPlayer(frame);
        return world.Activation is { Attacking: true } activation ? Activity.OfEnemy(activation.Id) : null;
    }

    /// <summary>The enemy activation that owns one exact initiation window, else the live one.</summary>
    public static Activity? ActivationScope(World world, Occurrence? occurrence)
    {
        ArgumentNullException.ThrowIfNull(world);
        return (world.Agenda.EnemyActivationScope(occurrence) ?? world.Activation?.Id) is >= 0 and var id
            ? Activity.OfEnemy(id) : null;
    }

    /// <summary>The one exit: an activity is over, so what lasted for it ends.</summary>
    /// <param name="world">The board.</param>
    /// <param name="activity">The activity that is over.</param>
    /// <param name="ended">
    /// The condition its ending is, when it ended as its rules describe; delayed effects waiting
    /// on that condition for this activity then resolve (rr:delayed-effect.1), after its lasting
    /// effects expire (rr:lasting-effects.5). Null when it was aborted, replaced or cancelled:
    /// it never ends that way, so what waited on its end is dropped unresolved.
    /// </param>
    /// <param name="events">Where to record what happened.</param>
    internal static void End(World world, Activity activity, string? ended, List<GameEvent> events)
    {
        world.Effects.EndActivity(activity, ended, events);
        if (ended is not null) DelayedEffects.Occur(world, ended, -1, events, activity);
    }

    /// <summary>A player's attack or thwart is over; see <see cref="End"/>.</summary>
    internal static void EndOf(World world, Occurrence occurrence, string? ended, List<GameEvent> events)
    {
        foreach (var (step, _, owner) in world.Agenda.items)
        {
            if (!ReferenceEquals(owner, occurrence) || Exited(step.Operation) is not false) continue;
            MarkOver(step.Operation);
            End(world, Activity.OfPlayer(step.FrameId), ended, events);
            return;
        }
    }

    /// <summary>A player's attack or thwart is cancelled before it resolves, so what lasted for it ends.</summary>
    /// <remarks>
    /// rr:lasting-effects.5: the period is over although the attack never ends as its rules
    /// describe, so nothing waiting on that end resolves (<see cref="End"/> with no condition).
    /// An occurrence that is no attack or thwart has no activity and nothing ends.
    /// </remarks>
    public static void Cancelled(World world, Occurrence occurrence, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(occurrence);
        ArgumentNullException.ThrowIfNull(events);
        EndOf(world, occurrence, ended: null, events);
    }

    /// <summary>The live enemy activation is over; see <see cref="End"/>.</summary>
    internal static void EndActivation(World world, string? ended, List<GameEvent> events)
    {
        if (world.Activation is { } activation) End(world, Activity.OfEnemy(activation.Id), ended, events);
    }

    // Innermost first. A player's operation is in progress from the moment its occurrence
    // exists until its exit; an activation sits where its first remaining step, at the latest
    // its completion sentinel, sits.
    private static IEnumerable<OpenActivity> Open(World world)
    {
        bool enemySeen = false;
        foreach (var (step, _, occurrence) in world.Agenda.items)
        {
            if (occurrence is not null && Over(step.Operation, occurrence) is false)
                yield return new(Activity.OfPlayer(step.FrameId), step.Operation is CharacterAttackOperation, Enemy: false);
            if (!enemySeen && world.Activation is { } live && step.ActivationId == live.Id)
            {
                enemySeen = true;
                yield return new(Activity.OfEnemy(live.Id), world.Attack is not null, Enemy: true);
            }
        }
        // A board built directly as a fixture has an activation and no agenda steps for it.
        if (!enemySeen && world.Activation is { } activation)
            yield return new(Activity.OfEnemy(activation.Id), world.Attack is not null, Enemy: true);
    }

    private static (Activity Activity, bool Over)? Own(World world, Occurrence? occurrence, ActivityKind kind)
    {
        if (occurrence is null) return null;
        foreach (var (step, _, owner) in world.Agenda.items)
        {
            if (!ReferenceEquals(owner, occurrence)) continue;
            if (Over(step.Operation, occurrence) is { } over && kind == (step.Operation is CharacterAttackOperation ? ActivityKind.Attack : ActivityKind.Thwart))
                return (Activity.OfPlayer(step.FrameId), over);
        }
        return null;
    }

    // Whether a player's attack or thwart is over: it reached its end, or left through the exit
    // without one (an abort). Null for any other operation.
    private static bool? Over(AgendaOperation operation, Occurrence occurrence) => operation switch
    {
        CharacterAttackOperation attack => attack.Over || occurrence.Is(Steps.AttackEnds),
        CharacterThwartOperation thwart => thwart.Over || occurrence.Is(CharacterPowerTiming.ThwartEnds),
        _ => null,
    };

    private static bool? Exited(AgendaOperation operation) => operation switch
    {
        CharacterAttackOperation attack => attack.Over,
        CharacterThwartOperation thwart => thwart.Over,
        _ => null,
    };

    private static void MarkOver(AgendaOperation operation)
    {
        if (operation is CharacterAttackOperation attack) attack.Over = true;
        else if (operation is CharacterThwartOperation thwart) thwart.Over = true;
    }

    private readonly record struct OpenActivity(Activity Activity, bool Attacks, bool Enemy)
    {
        internal bool Is(ActivityKind kind) => kind switch
        {
            ActivityKind.Attack => Attacks,
            ActivityKind.Thwart => !Enemy && !Attacks,
            ActivityKind.Activation => Enemy,
            _ => false,
        };
    }
}

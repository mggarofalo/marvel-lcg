using Marvel.Rules.Events;

namespace Marvel.Rules.Timing;

/// <summary>Matches effect conditions and expiry to the activity that owns them.</summary>
public static class ContinuousEffectConditions
{
    /// <summary>Bind pre-activation instructions to the activations their ability scheduled.</summary>
    public static void BindScheduledActivations(this ContinuousEffects effects,
        int occurrence, int source, IReadOnlyList<int> activations)
    {
        var pending = effects.entries.Where(entry =>
            entry.Effect.AwaitingActivation == occurrence && entry.Effect.Card == source).ToArray();
        foreach (var entry in pending)
        {
            effects.entries.Remove(entry);
            foreach (int activation in activations)
                effects.entries.Add(new ContinuousEffectEntry(entry.Effect with
                {
                    Lasts = (entry.Effect.Lasts ?? Duration.WhileInPlay) with { Activity = Activity.OfEnemy(activation) },
                    AwaitingActivation = null,
                }, entry.Origin));
        }
    }

    internal static int ExpireCore(this ContinuousEffects effects,
        string timingPoint, List<GameEvent>? events = null, int? turnPlayer = null)
    {
        ArgumentNullException.ThrowIfNull(timingPoint);
        var expired = effects.entries.Where(entry =>
            entry.Effect.Lasts?.Until == timingPoint
                || (turnPlayer is not null && entry.NextTurnStarted
                    && entry.Effect.Lasts?.NextTurnSeat == turnPlayer)).ToList();
        effects.End(expired, timingPoint, events);
        return expired.Count;
    }

    /// <summary>Record the beginning of the specified player's next turn.</summary>
    public static void BeginNextTurn(this ContinuousEffects effects, int player)
    {
        foreach (var entry in effects.entries.Where(entry => entry.Effect.Lasts?.NextTurnSeat == player))
            entry.NextTurnStarted = true;
    }

    /// <summary>Expire all effects ending at this player's turn boundary together.</summary>
    public static int ExpirePlayerTurn(this ContinuousEffects effects, int player, List<GameEvent> events) =>
        effects.ExpireCore(TimingPoints.EndOfTurn, events, player);

    /// <summary>Retire an activation's effects even when its occurrence was replaced.</summary>
    public static void CompleteActivation(this ContinuousEffects effects, int activation, List<GameEvent> events) =>
        effects.EndActivity(Activity.OfEnemy(activation), awaiting: null, events);

    /// <summary>End what one activity owns, except what waits on the condition its ending is.</summary>
    /// <remarks>
    /// rr:lasting-effects.5: effects expire as soon as their stated duration ends, and that is
    /// before a delayed effect waiting on the same point may resolve. With no
    /// <paramref name="awaiting"/> everything the activity owns ends, which is what an activity
    /// that was replaced or aborted leaves: its end never occurs, so nothing waiting on it can
    /// come due.
    /// </remarks>
    internal static void EndActivityCore(this ContinuousEffects effects,
        Activity activity, string? awaiting, string trigger, List<GameEvent> events)
    {
        var ending = effects.entries.Where(entry => entry.Effect.Activity == activity
            && (awaiting is null || entry.Effect.Lasts?.OnCondition != awaiting)).ToList();
        effects.End(ending, trigger, events);
    }

    internal static IReadOnlyList<ContinuousEffect> OccurCore(this ContinuousEffects effects,
        string condition, Activity? activity)
    {
        ArgumentNullException.ThrowIfNull(condition);
        var due = effects.entries.Where(entry => entry.Effect.Lasts?.OnCondition == condition
            && Matches(entry.Effect, activity)).ToList();
        // rr:delayed-effect.1: resolve immediately at the specified condition. An
        // attack instruction applies to each damaged character, not only the first.
        var ending = due.Where(entry => !entry.Effect.RepeatsWithinDuration
            && entry.Remaining is null or <= 1).ToList();
        effects.End(ending, condition, events: null);
        foreach (var entry in due.Except(ending).Where(entry => entry.Remaining is not null))
            entry.Remaining -= 1;
        return [.. due.Select(entry => entry.Effect)];
    }

    internal static bool HasDue(this ContinuousEffects effects, IReadOnlyList<string> conditions) =>
        effects.entries.Any(entry =>
            entry.Effect.Lasts?.OnCondition is { } condition && conditions.Contains(condition)
            && Matches(entry.Effect, activity: null));

    // An effect no activity owns answers its condition wherever it occurs; an owned one only
    // answers what its own activity did.
    private static bool Matches(ContinuousEffect effect, Activity? activity) =>
        effect.AwaitingActivation is null
        && (effect.Activity is null || effect.Activity == activity);
}

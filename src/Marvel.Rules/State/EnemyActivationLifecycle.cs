using Marvel.Rules.Play;

namespace Marvel.Rules.State;

/// <summary>
/// The one owner of the enemy activation lifecycle: every change to the
/// activation and attack being resolved, or to the last ones that finished.
/// </summary>
/// <remarks>
/// <para>
/// The rule-driven transitions are internal and named for the step that makes
/// them: an attack is prepared for its initiation window, revised while its
/// steps resolve, and finished at <c>rr:attack-enemy-activation.step.6</c>; a
/// scheme begins and finishes; and an activation completes
/// (<c>rr:activation.7</c>). Each result passes
/// <see cref="EnemyActivationState.Validate"/>.
/// </para>
/// <para>
/// <see cref="Restore"/> is the one public way to write a state directly, for
/// a board built as a fixture rather than played to; it validates the same way.
/// </para>
/// </remarks>
public sealed class EnemyActivationLifecycle
{
    /// <summary>The current lifecycle state.</summary>
    public EnemyActivationState State { get; private set; } = new();

    /// <summary>Replace the whole state with a validated one.</summary>
    /// <param name="state">The state to hold.</param>
    public void Restore(EnemyActivationState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        State = state.Validate();
    }

    /// <summary>Expose an imminent attack and its activation to the initiation window.</summary>
    /// <remarks>
    /// The initiation window prepares the attack and initiation prepares it
    /// again, so preparing the attack already prepared for the same activation
    /// changes nothing. <c>rr:activation.8</c> makes any other activation wait
    /// for the current one; reaching one here would resolve it early.
    /// </remarks>
    internal void PrepareAttack(EnemyActivation activation, EnemyAttack attack)
    {
        if (State.Attack is { } prepared)
        {
            if (prepared.Enemy == attack.Enemy && State.Activation?.Id == activation.Id) return;
            throw Nested(activation);
        }
        if (State.Activation is { } live && live.Id != activation.Id) throw Nested(activation);
        Set(State with { Activation = activation, Attack = attack, FinishedAttack = null });
    }

    /// <summary>Discard an imminent attack that a status card or cancellation replaced.</summary>
    internal void CancelPreparedAttack(int enemy)
    {
        var state = State;
        if (state.Attack?.Enemy == enemy) state = state with { Attack = null };
        if (state.Activation is { Attacking: true } activation && activation.Enemy == enemy)
            state = state with { Activation = null };
        Set(state);
    }

    /// <summary>Revise the attack being resolved, keeping its activation's player with it.</summary>
    /// <remarks>
    /// <c>rr:defend-defense.3.1</c> and <c>.5</c> move the target player, and a
    /// multi-hero attack moves to its next hero; the activation is against
    /// whichever player the attack now targets.
    /// </remarks>
    internal void ReviseAttack(EnemyAttack revised)
    {
        var attack = State.Attack
            ?? throw new RulesNotImplementedException("no attack is being resolved");
        if (revised.Enemy != attack.Enemy)
            throw new InvalidOperationException("an attack revision cannot change the attacking enemy");
        var activation = State.Activation;
        Set(State with
        {
            Attack = revised,
            Activation = activation is { Attacking: true } && activation.Player != revised.Player
                ? activation with { Player = revised.Player } : activation,
        });
    }

    /// <summary>Revise the retained facts of the attack that just finished.</summary>
    internal void ReviseFinishedAttack(EnemyAttack revised)
    {
        if (State.FinishedAttack is not { } finished || finished.Enemy != revised.Enemy)
            throw new InvalidOperationException("no finished attack by that enemy is retained");
        Set(State with { FinishedAttack = revised });
    }

    /// <summary>Revise the receipt of the activation being resolved.</summary>
    internal void ReviseActivation(EnemyActivation revised)
    {
        if (State.Activation is not { } live || live.Id != revised.Id || live.Enemy != revised.Enemy)
            throw new InvalidOperationException("no live activation has that identity");
        Set(State with { Activation = revised });
    }

    /// <summary>Revise the receipt of the activation that just finished.</summary>
    internal void ReviseFinishedActivation(EnemyActivation revised)
    {
        if (State.FinishedActivation is not { } finished
            || finished.Id != revised.Id || finished.Enemy != revised.Enemy)
            throw new InvalidOperationException("no finished activation has that identity");
        Set(State with { FinishedActivation = revised });
    }

    /// <summary>The attack ends, <c>rr:attack-enemy-activation.step.6</c>.</summary>
    /// <remarks>
    /// The live attack and its activation move to the finished slots, where the
    /// abilities after the attack and the completion of the activation read them.
    /// </remarks>
    internal void FinishAttack()
    {
        if (State.Attack is null)
            throw new RulesNotImplementedException("no attack is being resolved");
        Set(State with
        {
            FinishedActivation = State.Activation,
            Activation = null,
            FinishedAttack = State.Attack,
            Attack = null,
        });
    }

    /// <summary>A scheme activation begins, <c>rr:scheme-enemy-activation</c>.</summary>
    internal void BeginScheme(EnemyActivation activation)
    {
        if (activation.Attacking)
            throw new ArgumentException("a scheme activation is not an attack", nameof(activation));
        if (State.Attack is not null
            || State.Activation is { } live && live.Id != activation.Id) throw Nested(activation);
        Set(State with { Activation = activation });
    }

    /// <summary>A scheme activation ends, having placed <paramref name="placed"/> threat.</summary>
    /// <remarks>
    /// A scheme ended early by its minion leaving play (<c>rr:activation.6</c>)
    /// placed none.
    /// </remarks>
    internal void FinishScheme(long placed)
    {
        if (State.Activation is not { Attacking: false } activation) return;
        Set(State with { FinishedActivation = activation with { ThreatPlaced = placed }, Activation = null });
    }

    /// <summary>
    /// Begin completing the named activation, <c>rr:activation.7</c>, and return
    /// the receipt its waiting effects read.
    /// </summary>
    /// <param name="unmade">The receipt of an activation that never resolved a step.</param>
    internal EnemyActivation BeginCompletion(EnemyActivation unmade)
    {
        var result = State.FinishedActivation is { } finished && finished.Id == unmade.Id ? finished
            : State.Activation is { } live && live.Id == unmade.Id ? live : unmade;
        Set(State with { FinishedActivation = result });
        return result;
    }

    /// <summary>The named activation has completed and no longer has a receipt.</summary>
    internal void EndCompletion(int activationId)
    {
        var state = State with { FinishedActivation = null };
        if (state.Activation?.Id == activationId)
            state = state with
            {
                Activation = null,
                Attack = state.Attack?.Enemy == state.Activation.Enemy ? null : state.Attack,
            };
        Set(state);
    }

    private void Set(EnemyActivationState state) => State = state.Validate();

    private static RulesNotImplementedException Nested(EnemyActivation activation) =>
        new($"the activation of card {activation.Enemy} began while another activation "
            + "was resolving (rr:activation.8)");
}

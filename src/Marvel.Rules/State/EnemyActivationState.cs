namespace Marvel.Rules.State;

/// <summary>
/// Where the enemy activation lifecycle stands: the activation and attack
/// being resolved, and the last ones to finish.
/// </summary>
/// <remarks>
/// <para>
/// <c>rr:activation</c>: "whenever an enemy attacks or schemes, it is
/// considered to have activated." An attack is therefore always part of an
/// attack activation by the same enemy against the same player, and
/// <see cref="Validate"/> refuses an attack with no such activation.
/// </para>
/// <para>
/// <c>rr:activation.8</c>: an activation initiated during another "resolves
/// after the current activation has finished resolving", so one live slot of
/// each is enough. The finished slots hold what <c>rr:activation.7</c> and
/// <c>rr:attack-enemy-activation.step.6.a</c> still read after the live ones
/// have ended.
/// </para>
/// </remarks>
/// <param name="Activation">The enemy activation being resolved, of either kind.</param>
/// <param name="Attack">The enemy attack being resolved.</param>
/// <param name="FinishedActivation">
/// The activation whose steps have finished, while its initiating effect is
/// resumed (<c>rr:activation.7</c>).
/// </param>
/// <param name="FinishedAttack">
/// The enemy attack that just finished, for the abilities of
/// <c>rr:attack-enemy-activation.step.6.a</c> that reason about it afterwards.
/// </param>
public sealed record EnemyActivationState(
    EnemyActivation? Activation = null,
    EnemyAttack? Attack = null,
    EnemyActivation? FinishedActivation = null,
    EnemyAttack? FinishedAttack = null)
{
    /// <summary>Refuse a combination the rules cannot produce.</summary>
    /// <exception cref="InvalidOperationException">The state is not one the rules can reach.</exception>
    public EnemyActivationState Validate()
    {
        if (Attack is { } attack)
        {
            // rr:activation: an attack is an attack activation of that enemy.
            if (Activation is not { Attacking: true } activation || activation.Enemy != attack.Enemy)
                throw new InvalidOperationException(
                    $"the attack by card {attack.Enemy} has no attack activation of its own");
            // rr:defend-defense.5: the defending player becomes the target of
            // that attack, so the activation and its attack name one player.
            if (activation.Player != attack.Player)
                throw new InvalidOperationException(
                    $"the attack by card {attack.Enemy} targets player {attack.Player} but its "
                    + $"activation is against player {activation.Player}");
            // rr:defend-defense.2: only a declared hero defender reduces damage by DEF.
            if (attack.BasicDefense && !attack.IsDefended)
                throw new InvalidOperationException(
                    $"the attack by card {attack.Enemy} is basically defended without a defender");
        }
        return this;
    }
}

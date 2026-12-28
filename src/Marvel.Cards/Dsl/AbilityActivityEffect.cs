namespace Marvel.Cards.Dsl;

/// <summary>Effects whose subject is the activity in progress and no card.</summary>
public abstract record AbilityActivityEffect : AbilityEffect
{
    private AbilityActivityEffect() { }

    /// <summary>The activity in progress gains a keyword for as long as it lasts.</summary>
    /// <remarks>
    /// rr:overkill.1, rr:piercing.1 and rr:ranged.1 define each keyword on "this attack": the
    /// subject is the attack, not its attacker. Which attack is decided by where the grant
    /// stands: an attack's own effect carries it as <see cref="AbilityEffect.Power.Grants"/>,
    /// and a grant answering a basic attack's initiation names that attack.
    /// </remarks>
    public sealed record Grant(Marvel.Rules.Timing.ActivityKind Activity, string Field) : AbilityActivityEffect;
}

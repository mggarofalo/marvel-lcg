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

    /// <summary>The activity in progress ignores some things for as long as it lasts.</summary>
    /// <remarks>
    /// rr:ignore: "An ability that ignores some ability, icon, or cost treats that ability,
    /// icon, or cost as not being in effect or present while that ability is resolving." The
    /// subject is the one thwart, which carries this as <see cref="AbilityEffect.Power.Grants"/>
    /// and holds the names (<see cref="Marvel.Rules.Play.Ignorable"/>) from the moment it is
    /// scheduled.
    /// </remarks>
    public sealed record Ignore(Marvel.Rules.Timing.ActivityKind Activity,
        System.Collections.Immutable.ImmutableSortedSet<string> Things) : AbilityActivityEffect
    {
        /// <summary>Two of these are equal when they name the same things for the same kind of activity.</summary>
        public bool Equals(Ignore? other) => other is not null && Activity == other.Activity && Things.SetEquals(other.Things);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Activity, string.Join(',', Things));
    }
}

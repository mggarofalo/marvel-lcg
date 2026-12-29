using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>Resolves a keyword for an attack's actor, source, basic-power identity and its own grants.</summary>
public static class AttackKeywords
{
    /// <summary>Internal effect spelling; scoped grants never become global character keywords.</summary>
    public const string ScopedPrefix = "attackKeyword:";

    /// <summary>The attack in progress gains a keyword.</summary>
    /// <remarks>
    /// The attack itself holds it, so it is gone when the attack is and nothing expires: an
    /// enemy's on its <see cref="EnemyAttack"/> record, a player's on the occurrence that
    /// initiated it. Where each is held is our choice.
    /// </remarks>
    /// <returns>False when that attack is no longer in progress.</returns>
    public static bool Grant(World world, Activity attack, string keyword)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (attack.Enemy)
        {
            if (world.Attack is not { } live || world.Activation?.Id != attack.Id) return false;
            world.Activity.ReviseAttack(live with { Granted = live.Granted.Add(keyword) });
            return true;
        }
        foreach (var (step, _, occurrence) in world.Agenda.items)
            if (step.FrameId == attack.Id && occurrence is not null && step.Operation is CharacterAttackOperation)
            {
                occurrence.AttackGrants.Add(keyword);
                return true;
            }
        return false;
    }

    /// <summary>Whether this particular attack carries the keyword.</summary>
    /// <remarks>
    /// rr:overkill.1, rr:piercing.1 and rr:ranged.1 each define their keyword on "this attack".
    /// <paramref name="granted"/> holds the keywords the attack itself gained
    /// (<see cref="AttackGrants"/>); they are never keywords of its attacker.
    /// </remarks>
    public static bool Has(World world, Card attacker, Card source, string keyword, bool basic = false,
        IReadOnlySet<string>? granted = null)
    {
        if (granted?.Contains(keyword) == true) return true;
        if (Keywords.Has(world, attacker, keyword, world.Facts)
            || source != attacker && Keywords.Has(world, source, keyword, world.Facts)) return true;
        // A constant may give the keyword to a class of a character's attacks (ActivityClass),
        // judged here against this attack; such a grant never makes it a keyword of the character.
        // An attack's target is not asked here: a keyword for a class stated by its target is refused when the book loads.
        return world.Effects.Active().Any(effect => effect.Kind == ScopedPrefix + keyword
            && effect.Class is { Kind: ActivityKind.Attack } attacks
            && effect.AppliesTo(world, attacker) && attacks.Admits(world, source, basic));
    }
}

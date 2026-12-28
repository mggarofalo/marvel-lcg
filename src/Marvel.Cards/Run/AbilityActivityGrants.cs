using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

/// <summary>Gives the attack in progress what an ability says that attack gains.</summary>
/// <remarks>
/// rr:overkill.1, rr:piercing.1 and rr:ranged.1 define each keyword on "this attack". The grant
/// is held by the attack itself (<see cref="AttackKeywords.Grant"/>) and read with the attack's
/// damage; no card gains the keyword and nothing has to expire.
/// </remarks>
internal static class AbilityActivityGrants
{
    /// <summary>An attack takes what its own effect gives it, as the attack begins.</summary>
    internal static void Begin(ImmutableArray<AbilityEffect> grants, Occurrence attack, Func<AbilityCondition, bool> test)
    {
        foreach (string keyword in Held(grants, test)) attack.AttackGrants.Add(keyword);
    }

    /// <summary>The keywords the attack that <paramref name="attack"/> initiates has gained.</summary>
    internal static IReadOnlySet<string> Of(Occurrence? attack) => attack?.AttackGrants.Keywords ?? AttackGrants.None;

    /// <summary>What an attack's own effect gives it on the board as it stands, for a preview.</summary>
    internal static IReadOnlySet<string> Previewed(AbilityEffect.Power power, Func<AbilityCondition, bool> test) =>
        power.Grants.IsEmpty ? AttackGrants.None : new SortedSet<string>(Held(power.Grants, test), StringComparer.Ordinal);

    /// <summary>Whether the attack the ability names is in progress.</summary>
    /// <remarks>
    /// rr:lasting-effects.6: an effect lasting for a period "can only be initiated during that
    /// time period". A grant standing outside an attack's effect names the attack its ability
    /// answers, else the innermost attack in progress (<see cref="AbilityLastingDuration.Find"/>). A basic
    /// attack whose attacker has left play is about to abort, and is not in progress either.
    /// </remarks>
    internal static bool CanApply(AbilityAdmissionContext context, AbilityActivityEffect.Grant grant) =>
        AbilityLastingDuration.Find(context, grant.Activity) is not null
        && (context.Query.Occurrence.BasicUse is not { } use || use.IsCurrent(context.World));

    internal static AbilityImmediateResult Run(AbilityActivityEffect.Grant grant, AbilityImmediateContext context)
    {
        if (!CanApply(context.Admission, grant)) return new(true, false);
        var attack = AbilityLastingDuration.During(context.Admission, grant.Activity);
        return new(true, AttackKeywords.Grant(context.Admission.World, attack, grant.Field));
    }

    /// <summary>"give this attack overkill": a grant standing alone names the attack in progress. The wording is ours.</summary>
    internal static string Phrase(AbilityActivityEffect.Grant grant) => $"give this attack {grant.Field}";

    /// <summary>What an attack's own effect gives it, after the attack is named: ", with overkill".</summary>
    internal static string Suffix(AbilityEffect.Power power) => string.Concat(power.Grants.Select(Parts).Select(grant =>
        $", with {grant.Field}" + (grant.When is { } when ? $" if {AbilityConditionPhrase.Of(when)}" : "")));

    private static IEnumerable<string> Held(ImmutableArray<AbilityEffect> grants, Func<AbilityCondition, bool> test) =>
        grants.Select(Parts).Where(grant => grant.When is null || test(grant.When)).Select(grant => grant.Field);

    // The two shapes the lowering lifts: a grant alone, or under an if with no else.
    private static (string Field, AbilityCondition? When) Parts(AbilityEffect step) => step switch
    {
        AbilityActivityEffect.Grant grant => (grant.Field, null),
        AbilityEffect.Conditional { Then: AbilityActivityEffect.Grant grant, Else: null } conditional => (grant.Field, conditional.Test),
        _ => throw new InvalidOperationException("an attack carries only grants, alone or under an if with no else"),
    };
}

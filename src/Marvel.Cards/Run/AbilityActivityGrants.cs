using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

/// <summary>Gives the attack in progress what an ability says that attack gains.</summary>
/// <remarks>
/// rr:overkill.1, rr:piercing.1 and rr:ranged.1 define each keyword on "this attack". The grant
/// is held by the attack's own occurrence (<see cref="Occurrence.AttackGrants"/>) and read with
/// the attack's damage; no card gains the keyword and nothing has to expire.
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

    /// <summary>Whether the ability answers the initiation of a basic attack whose attacker is still in play.</summary>
    /// <remarks>
    /// rr:lasting-effects.6: an effect lasting for a period "can only be initiated during that
    /// time period". A grant standing outside an attack's effect names the basic attack whose
    /// initiation its ability interrupts; the lowering admits no other trigger.
    /// </remarks>
    internal static bool CanApply(AbilityAdmissionContext context) =>
        context.Query.Occurrence.BasicUse is { Field: "attack" } use && use.IsCurrent(context.World);

    internal static AbilityImmediateResult Run(AbilityActivityEffect.Grant grant, AbilityImmediateContext context)
    {
        var occurrence = context.Admission.Query.Occurrence;
        var use = occurrence.BasicUse is { Field: "attack" } basic ? basic
            : throw new RulesNotImplementedException(
                $"'{context.Admission.Source.FaceId}' grants {grant.Field} to an attack that is not the basic attack it answers");
        if (!use.IsCurrent(context.Admission.World)) return new(true, false);
        occurrence.AttackGrants.Add(grant.Field);
        return new(true, true);
    }

    /// <summary>"give this basic attack overkill": a grant standing alone answers a basic attack. The wording is ours.</summary>
    internal static string Phrase(AbilityActivityEffect.Grant grant) => $"give this basic attack {grant.Field}";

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

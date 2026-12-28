using static Marvel.Cards.Dsl.AbilityLowering;
using System.Collections.Immutable;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers a grant whose subject is the activity in progress, and places it on that activity.</summary>
/// <remarks>
/// <para>
/// <c>{"grant": {"keyword": K, "during": "attack"}}</c> names no card: the attack gains the
/// keyword, as rr:overkill.1, rr:piercing.1 and rr:ranged.1 define it on "this attack". Writing
/// the subject as the absence of <c>card</c> and the activity as the value of <c>during</c> is our
/// choice.
/// </para>
/// <para>
/// Which attack is decided by where the grant stands. In an attack's own effect it must lead that
/// effect, alone or under an <c>if</c> with no <c>else</c>, and is carried by the attack from its
/// start. Anywhere else it answers the initiation of a basic attack and names that attack. Every
/// other position is refused when the book loads.
/// </para>
/// </remarks>
internal static class AbilityActivityGrantLowering
{
    internal static AbilityActivityEffect.Grant Lower(
        IReadOnlyDictionary<string, AbilityValue> fields, AbilityValue during, AbilityLocation location)
    {
        var activity = Text(during, location.Child("during")) switch
        {
            "attack" => AbilityPowerKind.Attack,
            "thwart" => throw location.Child("during").Error("a grant during a thwart is not implemented"),
            var other => throw location.Child("during").Error($"'{other}' is not an activity a grant lasts during"),
        };
        if (fields.ContainsKey("card"))
            throw location.Error("a grant to a card during an activity is not implemented; without 'card' the activity gains the keyword");
        if (fields.Count != 2 || !fields.TryGetValue("keyword", out var keyword))
            throw location.Error("a grant during an activity takes one keyword and nothing else");
        string field = Text(keyword, location.Child("keyword"));
        // The keywords a rule defines on an attack are an engine catalog, read by membership.
        if (!Keywords.Granted.Contains(field))
            throw location.Child("keyword").Error($"'{field}' is not a keyword an attack gains");
        return new(activity, field);
    }

    /// <summary>Takes the leading grants out of an attack's effect.</summary>
    /// <remarks>
    /// Applying them when the attack begins, wherever the sentence stands in the printed text, is
    /// our choice: a keyword is a fact of the whole attack (rr:ranged.1, "This attack ignores the
    /// retaliate keyword"), and the attack's consequences are previewed before its effect runs.
    /// Each stays an effect node, so whatever reads the tests of a program reads these too.
    /// </remarks>
    internal static (ImmutableArray<AbilityEffect> Grants, AbilityEffect Body) Lift(
        AbilityEffect body, AbilityLocation location)
    {
        ImmutableArray<AbilityEffect> steps = body is AbilityEffect.Sequence { EverySentenceTargeted: false } sequence
            ? sequence.Effects : [body];
        var grants = steps.TakeWhile(Leading).ToImmutableArray();
        var rest = steps.Skip(grants.Length).ToImmutableArray();
        if (grants.Length > 0 && rest.Length == 0)
            throw location.Error("an attack's effect must do something besides what the attack gains");
        var remaining = grants.Length == 0 ? body
            : rest.Length == 1 ? rest[0] : new AbilityEffect.Sequence(rest);
        if (Contains(remaining))
            throw location.Error("what an attack gains must lead its effect, alone or under an if with no else");
        return (grants, remaining);
    }

    /// <summary>Refuses a grant that neither an attack's effect carried nor a basic attack's initiation answers.</summary>
    internal static void Validate(CardAbility ability, AbilityEffect effect, AbilityLocation location)
    {
        if (Contains(effect) && (ability.Trigger.Timing != AbilityType.Interrupt
            || ability.Trigger.Event is not (BasicPowerTiming.HeroAttackInitiated or BasicPowerTiming.AllyAttackInitiated)))
            throw location.Error("a grant during an attack must lead that attack's effect or interrupt a basic attack");
    }

    private static bool Leading(AbilityEffect step) => step is AbilityActivityEffect.Grant
        or AbilityEffect.Conditional { Then: AbilityActivityEffect.Grant, Else: null };

    // A grant an attack carries is in place; only one standing anywhere else is looked for.
    private static bool Contains(AbilityEffect effect) => effect is AbilityActivityEffect.Grant
        || AbilityEffectStructure.AllEffectChildren(effect)
            .Except(effect is AbilityEffect.Power power ? power.Grants : [], ReferenceEqualityComparer.Instance)
            .Cast<AbilityEffect>().Any(Contains);
}

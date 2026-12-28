using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;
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
/// start, and a grant standing later in that effect is refused when the book loads. Anywhere
/// else it names the attack its ability answers, and otherwise the innermost attack in progress
/// (<see cref="Marvel.Rules.Play.Activities"/>).
/// </para>
/// </remarks>
internal static class AbilityActivityGrantLowering
{
    /// <summary>Lowers a grant with <c>during</c>: the activity's own when no card is named, else the card's for that activity.</summary>
    internal static AbilityEffect During(IReadOnlyDictionary<string, AbilityValue> fields, string target,
        AbilityValue during, AbilityLocation location)
    {
        if (!fields.ContainsKey(target)) return Lower(fields, during, location);
        AbilityModifierLowering.RequireOneSubject(fields, location);
        return LowerCard(fields, AbilityEffectLowering.Selected(fields, target, location), during, location);
    }

    internal static AbilityActivityEffect.Grant Lower(
        IReadOnlyDictionary<string, AbilityValue> fields, AbilityValue during, AbilityLocation location)
    {
        var activity = Activity(during, location.Child("during"));
        // Only an attack has keywords a rule defines on it.
        if (activity != ActivityKind.Attack)
            throw location.Child("during").Error("only an attack gains a keyword; a grant during a thwart or an activation names a card");
        if (fields.Count != 2 || !fields.TryGetValue("keyword", out var keyword))
            throw location.Error("a grant during an activity takes one keyword and nothing else");
        string field = Text(keyword, location.Child("keyword"));
        // The keywords a rule defines on an attack are an engine catalog, read by membership.
        if (!Keywords.Granted.Contains(field))
            throw location.Child("keyword").Error($"'{field}' is not a keyword an attack gains");
        return new(activity, field);
    }

    /// <summary>Lowers a grant to a card that lasts for the activity in progress.</summary>
    /// <remarks>
    /// rr:modifiers.6: "gets +N" modifies the character, and rr:lasting-effects names "until the
    /// end of this attack" as its duration. The same slot that makes the attack the subject when
    /// no card is named bounds a card's grant when one is; that spelling is our choice.
    /// </remarks>
    internal static AbilityEffect LowerCard(IReadOnlyDictionary<string, AbilityValue> fields,
        AbilityCardSelection cards, AbilityValue during, AbilityLocation location)
    {
        var period = new AbilityGrantPeriod.During(Activity(during, location.Child("during")));
        if (fields.ContainsKey("attackScope"))
            throw location.Error("a grant to a card during an activity takes no attack scope");
        if (fields.TryGetValue("trait", out var trait))
            return fields.ContainsKey("amount") ? throw location.Error("a trait grant has no numeric amount")
                : new AbilityEffect.GrantTrait(cards, Text(trait, location.Child("trait")), false, period);
        string field = AbilityModifierLowering.Modifier(Required(fields, "keyword", location), location.Child("keyword"), keyword: true);
        // An attack's keywords belong to the attack (rr:overkill.1, rr:piercing.1, rr:ranged.1).
        if (Keywords.Granted.Contains(field))
            throw location.Child("keyword").Error($"'{field}' is gained by the attack, not by a card: write the grant without 'card'");
        // The amount a lasting grant takes when none is written, as grantUntil does.
        var amount = fields.TryGetValue("amount", out var number)
            ? Number(number, location.Child("amount")) : new AbilityNumber.Constant(0);
        return new AbilityEffect.GrantField(cards, field, amount, false, period);
    }

    /// <summary>The activity a <c>during</c> slot names.</summary>
    internal static ActivityKind Activity(AbilityValue during, AbilityLocation location) => Text(during, location) switch
    {
        "attack" => ActivityKind.Attack,
        "thwart" => ActivityKind.Thwart,
        "activation" => ActivityKind.Activation,
        var other => throw location.Error($"'{other}' is not an activity an effect lasts during"),
    };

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

    private static bool Leading(AbilityEffect step) => step is AbilityActivityEffect.Grant
        or AbilityEffect.Conditional { Then: AbilityActivityEffect.Grant, Else: null };

    // A grant an attack carries is in place; only one standing anywhere else is looked for.
    private static bool Contains(AbilityEffect effect) => effect is AbilityActivityEffect.Grant
        || AbilityEffectStructure.AllEffectChildren(effect)
            .Except(effect is AbilityEffect.Power power ? power.Grants : [], ReferenceEqualityComparer.Instance)
            .Cast<AbilityEffect>().Any(Contains);
}

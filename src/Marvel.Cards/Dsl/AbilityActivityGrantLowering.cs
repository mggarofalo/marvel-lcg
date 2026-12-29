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
/// An activity is granted one of two things: an attack a keyword, or a thwart what it ignores
/// (<see cref="LowerIgnored"/>). The paragraphs below describe the keyword; the second follows
/// the same placement rule and is always carried by its thwart.
/// </para>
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
        // A map names every activity meeting its criteria; a word names the one in progress.
        if (during is AbilityValue.Map every) return AbilityActivityClassLowering.Lower(fields, every, location);
        bool use = during is AbilityValue.Word { Value: AbilityActivityClassLowering.BasicPower };
        // The use of a basic power is an attack or a thwart; only one known to be an attack gains a keyword or ignores.
        if (use && !fields.ContainsKey(target))
            throw location.Child("during").Error("a grant for the use of a basic power names the card that gets it");
        if (fields.ContainsKey("ignores")) return LowerIgnored(fields, during, location);
        if (!fields.ContainsKey(target)) return Lower(fields, during, location);
        AbilityModifierLowering.RequireOneSubject(fields, location);
        AbilityGrantPeriod period = use ? new AbilityGrantPeriod.BasicPower()
            : new AbilityGrantPeriod.During(Activity(during, location.Child("during")));
        return LowerCard(fields, AbilityEffectLowering.Selected(fields, target, location), period, location);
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

    /// <summary>Lowers what the thwart in progress ignores.</summary>
    /// <remarks>
    /// <para>
    /// <c>{"grant": {"ignores": X, "during": "thwart"}}</c>, X one name or a list of names.
    /// rr:ignore: "An ability that ignores some ability, icon, or cost treats that ability, icon,
    /// or cost as not being in effect or present while that ability is resolving." The ability is
    /// the thwart, so the grant names no card and stands in that thwart's own effect, where
    /// <see cref="Lift"/> requires it to lead. Spelling it as a slot of <c>grant</c> is our choice.
    /// </para>
    /// <para>
    /// The names are those a rule of that kind of activity reads (<see cref="Ignorable.During"/>):
    /// a name none reads would be ignored to no effect, so it is refused here. No rule of an
    /// attack or an activation reads one, so only a thwart can be written.
    /// </para>
    /// </remarks>
    internal static AbilityActivityEffect.Ignore LowerIgnored(
        IReadOnlyDictionary<string, AbilityValue> fields, AbilityValue during, AbilityLocation location)
    {
        var activity = Activity(during, location.Child("during"));
        if (fields.Count != 2)
            throw location.Error("what an activity ignores is granted to the activity: 'ignores' and 'during' and nothing else");
        var at = location.Child("ignores");
        string[] names = fields["ignores"] is AbilityValue.List list
            ? [.. list.Values.Select((value, index) => Text(value, at.Item(index)))] : [Text(fields["ignores"], at)];
        if (names.Length == 0) throw at.Error("expected at least one thing to ignore");
        var ignorable = Ignorable.During(activity);
        foreach (string name in names)
            if (!ignorable.Contains(name))
                throw at.Error($"'{name}' is not something {AbilityLastingDuration.Name(activity)} can ignore");
        if (names.Distinct(StringComparer.Ordinal).Count() != names.Length) throw at.Error("the same thing is ignored twice");
        if (!location.InThwart) throw location.Error("what a thwart ignores must lead that thwart's effect");
        return new(activity, ImmutableSortedSet.Create(StringComparer.Ordinal, names));
    }

    /// <summary>Lowers what a card ignores in everything it performs.</summary>
    /// <remarks>
    /// <para>
    /// <c>{"grant": {"card": C, "ignores": X}}</c>, X one name or a list of names, with no
    /// <c>during</c>: the card ignores each name whoever it attacks, thwarts or removes threat
    /// from (rr:ignore; "Shadowcat ignores the guard and patrol keywords, and any crisis icons in
    /// play"). It is a grant with no duration, so it belongs to a constant ability
    /// (<see cref="AbilityConstantGrants"/>), under whatever test its text states. With
    /// <c>during</c> the same slot says what one thwart ignores (<see cref="LowerIgnored"/>).
    /// </para>
    /// <para>
    /// Each name is one grant of the kind <see cref="Ignorable.Granted"/> gives it, which the
    /// judges of the rules read through <see cref="Ignorable.For"/>. A name no judge asks a
    /// performer for (<see cref="Ignorable.ByCard"/>) is refused. The spelling is ours.
    /// </para>
    /// </remarks>
    internal static AbilityEffect LowerCardIgnores(
        IReadOnlyDictionary<string, AbilityValue> fields, string target, AbilityLocation location)
    {
        if (fields.Count != 2 || !fields.ContainsKey(target))
            throw location.Error($"what a card ignores is granted to one card: '{target}' and 'ignores' and nothing else, or 'ignores' and 'during' for a thwart");
        if (target != "card") throw location.Error("what a card ignores is granted to one card");
        var at = location.Child("ignores");
        string[] names = fields["ignores"] is AbilityValue.List list
            ? [.. list.Values.Select((value, index) => Text(value, at.Item(index)))] : [Text(fields["ignores"], at)];
        if (names.Length == 0) throw at.Error("expected at least one thing to ignore");
        foreach (string name in names)
            if (!Ignorable.ByCard.Contains(name)) throw at.Error($"'{name}' is not something a card can ignore");
        if (names.Distinct(StringComparer.Ordinal).Count() != names.Length) throw at.Error("the same thing is ignored twice");
        var cards = AbilityEffectLowering.Selected(fields, target, location);
        ImmutableArray<AbilityEffect> grants = [.. names.Order(StringComparer.Ordinal).Select(name =>
            (AbilityEffect)new AbilityEffect.GrantField(cards, Ignorable.Granted(name), new AbilityNumber.Constant(1), false, null))];
        return grants.Length == 1 ? grants[0] : new AbilityEffect.Sequence(grants);
    }

    /// <summary>Lowers a grant to a card that lasts for the activity in progress.</summary>
    /// <remarks>
    /// rr:modifiers.6: "gets +N" modifies the character, and rr:lasting-effects names "until the
    /// end of this attack" as its duration. The same slot that makes the attack the subject when
    /// no card is named bounds a card's grant when one is; that spelling is our choice.
    /// <para>
    /// <c>"keyword": "basicPower"</c> is the statistic the answered use of a basic power is made
    /// with: "+2 to that power for this use". rr:assault.3: "Abilities that increase a
    /// character's 'basic power' can be used to increase that character's ATK when that character
    /// thwarts a scheme with assault", so the word is not THW or ATK until the use is known
    /// (<see cref="Marvel.Rules.Play.BasicUse.Statistic"/>). <c>"during": "basicPower"</c> is
    /// that use, whichever activity it is. Reading the statistic once, when the grant is made,
    /// is our choice.
    /// </para>
    /// </remarks>
    internal static AbilityEffect LowerCard(IReadOnlyDictionary<string, AbilityValue> fields,
        AbilityCardSelection cards, AbilityGrantPeriod period, AbilityLocation location)
    {
        if (fields.TryGetValue("trait", out var trait))
            return fields.ContainsKey("amount") ? throw location.Error("a trait grant has no numeric amount")
                : new AbilityEffect.GrantTrait(cards, Text(trait, location.Child("trait")), false, period);
        var named = Required(fields, "keyword", location);
        string field = named is AbilityValue.Word { Value: AbilityActivityClassLowering.BasicPower }
            ? BasicUse.InUse
            : AbilityModifierLowering.Modifier(named, location.Child("keyword"), keyword: true, use: period is AbilityGrantPeriod.BasicPower);
        // rr:consequential-damage.2's "does not take consequential damage" is a step that does not happen, not an amount.
        if (field == ConsequentialDamageWaiver.Field && fields.ContainsKey("amount"))
            throw location.Child("amount").Error($"'{field}' has no amount");
        // The statistic in use means nothing past the use; holding the two together is our choice.
        if (field == BasicUse.InUse && period is not AbilityGrantPeriod.BasicPower)
            throw location.Child("keyword").Error("the basic power in use is granted for that use: expected 'during' to be 'basicPower'");
        // An attack's keywords belong to the attack (rr:overkill.1, rr:piercing.1, rr:ranged.1).
        if (Keywords.Granted.Contains(field))
            throw location.Child("keyword").Error($"'{field}' is gained by the attack, not by a card: write the grant without 'card'");
        // The amount a lasting grant takes when none is written, as grantUntil does.
        var amount = !fields.TryGetValue("amount", out var number) ? new AbilityNumber.Constant(0)
            : Number(number, location.Child("amount"));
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

    /// <summary>Takes out of an attack's or a thwart's effect what that attack gains or that thwart ignores.</summary>
    /// <remarks>
    /// Applying them when the activity begins, wherever the sentence stands in the printed text,
    /// is our choice: a keyword is a fact of the whole attack (rr:ranged.1, "This attack ignores
    /// the retaliate keyword"), what a thwart ignores decides whether it may be made against its
    /// target at all (rr:patrol.1, rr:crisis-icon.1), and both are previewed before the effect
    /// runs. Each stays an effect node, so whatever reads the tests of a program reads these too.
    /// </remarks>
    internal static (ImmutableArray<AbilityEffect> Grants, AbilityEffect Body) Lift(
        AbilityEffect body, AbilityPowerKind kind, AbilityLocation location)
    {
        if (Of(kind) is not { } activity) return ([], body);
        ImmutableArray<AbilityEffect> steps = body is AbilityEffect.Sequence { EverySentenceTargeted: false } sequence
            ? sequence.Effects : [body];
        var grants = steps.TakeWhile(step => Leading(step, activity)).ToImmutableArray();
        var rest = steps.Skip(grants.Length).ToImmutableArray();
        // "an attack ... gains", "a thwart ... ignores": what each kind of activity carries.
        var (a, verb) = activity == ActivityKind.Attack ? ("an attack", "the attack gains") : ("a thwart", "the thwart ignores");
        if (grants.Length > 0 && rest.Length == 0)
            throw location.Error($"{a}'s effect must do something besides what {verb}");
        var remaining = grants.Length == 0 ? body
            : rest.Length == 1 ? rest[0] : new AbilityEffect.Sequence(rest);
        if (Contains(remaining, activity))
            throw location.Error($"what {a}{verb[verb.LastIndexOf(' ')..]} must lead its effect, alone or under an if with no else");
        return (grants, remaining);
    }

    /// <summary>Whether a step a power carries says what the power ignores, alone or under a test.</summary>
    internal static bool Ignores(AbilityEffect step) =>
        step is AbilityActivityEffect.Ignore or AbilityEffect.Conditional { Then: AbilityActivityEffect.Ignore };

    // The kind of activity a labelled power is; a defense is none (rr:defend-defense: it is a role in an enemy's attack).
    private static ActivityKind? Of(AbilityPowerKind kind) => kind switch
    {
        AbilityPowerKind.Attack => ActivityKind.Attack,
        AbilityPowerKind.Thwart => ActivityKind.Thwart,
        _ => null,
    };

    private static bool Leading(AbilityEffect step, ActivityKind activity) => Names(step, activity)
        || step is AbilityEffect.Conditional { Then: { } then, Else: null } && Names(then, activity);

    private static bool Names(AbilityEffect step, ActivityKind activity) =>
        step is AbilityActivityEffect.Grant grant && grant.Activity == activity
        || step is AbilityActivityEffect.Ignore ignore && ignore.Activity == activity;

    // What a power carries is in place; only one standing anywhere else in its effect is looked for.
    private static bool Contains(AbilityEffect effect, ActivityKind activity) => Names(effect, activity)
        || AbilityEffectStructure.AllEffectChildren(effect)
            .Except(effect is AbilityEffect.Power power ? power.Grants : [], ReferenceEqualityComparer.Instance)
            .Cast<AbilityEffect>().Any(child => Contains(child, activity));
}

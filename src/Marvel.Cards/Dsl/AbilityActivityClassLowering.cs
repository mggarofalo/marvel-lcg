using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers a grant to a class of activities: every attack meeting stated criteria, not the one in progress.</summary>
/// <remarks>
/// <para>
/// <c>{"grant": {"keyword": K, "during": {"attack": {"actor": X, "source": S}}}}</c>: each attack
/// X makes with S gains K. "Black Knight's basic attack gains piercing", "each of your Arrow
/// attacks gain ranged": the subject is still the attack (rr:piercing.1, rr:ranged.1,
/// rr:overkill.1), so no card is named and no card reads as having the keyword. Where
/// <c>during</c> is a word it names the one activity in progress; where it is a map of one
/// activity to criteria it names every activity of that kind meeting them. That spelling is
/// our choice.
/// </para>
/// <para>
/// <c>actor</c> is who makes the attack and takes what <c>card</c> takes. <c>source</c> is what
/// it is made with: <c>basicPower</c> (rr:attack-player-ability-type.1), or the criteria of the
/// card whose labelled ability the attack is (rr:attack-player-ability-type.2). Without
/// <c>source</c> every attack by the actor is meant. <c>target</c> takes the criteria
/// <c>source</c> takes, of the enemy or scheme.
/// </para>
/// <para>
/// A class is stated by a constant ability with no condition, cost or limit of its own: it is
/// re-read at every attack and is in force while its card is. A class of attacks gains a
/// keyword. A class of attacks or thwarts adds to the consequential damage its ally takes
/// (rr:consequential-damage.1): <c>"keyword": "attack_consequential_damage", "amount": 1</c>,
/// and such a class may state a <c>target</c>, the criteria of the enemy or scheme attacked or
/// thwarted ("after he attacks the villain"). What a class ignores, any other statistic and a
/// keyword for a class stated by its target are refused when the book loads, each by name.
/// </para>
/// </remarks>
internal static class AbilityActivityClassLowering
{
    /// <summary>The source that is a character's basic power, as rows and triggers write it (rr:basic-power.1).</summary>
    internal const string BasicPower = "basicPower";

    internal static AbilityEffect.GrantField Lower(IReadOnlyDictionary<string, AbilityValue> fields,
        AbilityValue.Map during, AbilityLocation location)
    {
        var at = location.Child("during");
        if (during.Entries.Count != 1)
            throw at.Error("a class of activities names one kind of activity and its criteria");
        var (name, stated) = during.Entries.Single();
        var kind = AbilityActivityGrantLowering.Activity(new AbilityValue.Word(name), at);
        at = at.Child(name);
        var criteria = Fields(stated, at, "actor", "source", "target");
        if (!criteria.ContainsKey("actor"))
            throw at.Error("a class of activities says whose they are: expected 'actor'");
        var actor = AbilityEffectLowering.Selected(criteria, "actor", at);
        var source = criteria.TryGetValue("source", out var made) ? Source(made, at.Child("source")) : null;
        var target = criteria.TryGetValue("target", out var aimed)
            ? new AbilityCardTest(AbilityCardFilterLowering.Source(aimed, at.Child("target"))) : null;
        Refuse(fields, location);
        var (field, amount) = fields.ContainsKey("amount")
            ? Statistic(fields, kind, source, location)
            : (Keyword(fields, kind, target, at, location), new AbilityNumber.Constant(1));
        return new(actor, field, amount, false, null) { Class = new(kind, source) { Target = target } };
    }

    private static void Refuse(IReadOnlyDictionary<string, AbilityValue> fields, AbilityLocation location)
    {
        if (fields.ContainsKey("ignores"))
            throw location.Error("what a class of activities ignores is not implemented");
        if (fields.ContainsKey("card") || fields.ContainsKey("trait"))
            throw location.Error("a class of activities names no card: its 'actor' says whose they are");
    }

    // A keyword an attack gains. An attack's target is not asked where a keyword is read
    // (an offer is made before one is chosen), so a keyword for a class stated by its target is refused.
    private static string Keyword(IReadOnlyDictionary<string, AbilityValue> fields, ActivityKind kind,
        AbilityCardTest? target, AbilityLocation at, AbilityLocation location)
    {
        if (kind != ActivityKind.Attack)
            throw at.Error("only a class of attacks gains a keyword");
        if (fields.Count != 2 || !fields.TryGetValue("keyword", out var keyword))
            throw location.Error("a grant to a class of attacks takes one keyword and nothing else");
        string field = Text(keyword, location.Child("keyword"));
        if (!Keywords.Granted.Contains(field))
            throw location.Child("keyword").Error($"'{field}' is not a keyword an attack gains");
        return target is null ? field
            : throw at.Child("target").Error("a keyword for a class of attacks stated by its target is not implemented");
    }

    // The one statistic a class has: the consequential damage its ally takes after each such
    // attack or thwart (rr:consequential-damage.1), read by the step that deals it. That step
    // records whether a basic power was used and not which card a labelled ability was on, so
    // the criteria of a source card are refused.
    private static (string Field, AbilityNumber Amount) Statistic(IReadOnlyDictionary<string, AbilityValue> fields,
        ActivityKind kind, ActivitySource? source, AbilityLocation location)
    {
        if (fields.Count != 3 || !fields.TryGetValue("keyword", out var keyword))
            throw location.Error("a statistic for a class of activities takes one keyword and its amount");
        string field = Text(keyword, location.Child("keyword"));
        if (!Marvel.Rules.Play.ConsequentialDamageAmount.Reads(kind, field))
            throw location.Child("keyword").Error($"'{field}' is not a statistic of this class of activities: "
                + $"expected '{Marvel.Rules.Play.ConsequentialDamageAmount.Field(kind)}'");
        if (source is ActivitySource.Meeting)
            throw location.Error("consequential damage for a class of activities made with a card meeting criteria is not implemented");
        return (field, Number(fields["amount"], location.Child("amount")) is AbilityNumber.Constant constant ? constant
            : throw location.Child("amount").Error("a statistic for a class of activities is a written number"));
    }

    /// <summary>What an activity is made with: the word for a basic power, or the criteria of a card.</summary>
    internal static ActivitySource Source(AbilityValue value, AbilityLocation location) => value switch
    {
        AbilityValue.Map => new ActivitySource.Meeting(new AbilityCardTest(AbilityCardFilterLowering.Source(value, location))),
        _ => BasicPowerSource(Text(value, location), location),
    };

    internal static ActivitySource.BasicPower BasicPowerSource(string word, AbilityLocation location) =>
        word == BasicPower ? new ActivitySource.BasicPower()
            : throw location.Error($"'{word}' is not what an activity is made with; expected '{BasicPower}' or the criteria its card must meet");

    /// <summary>Refuses a class stated anywhere but an unconditional, cost-free constant.</summary>
    internal static void Validate(CardAbility ability, int ordinal,
        IEnumerable<KeyValuePair<AbilityEffectAddress, AbilityEffect>> effects, AbilityLocation location)
    {
        if (ability.Trigger.Timing == AbilityType.Constant && ability.When is null && ability.Cost is null
            && ability.Limit is null && ability.Maximum is null) return;
        if (effects.Any(entry => entry.Key.Card == ability.Card && entry.Key.Ability == ordinal
            && entry.Value is AbilityEffect.GrantField { Class: not null }))
            throw location.Error("a class of activities is stated by an unconditional, cost-free constant");
    }
}

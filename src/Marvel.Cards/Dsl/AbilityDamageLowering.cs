using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Validates authored damage, movement and prevention instruction shapes.</summary>
internal static class AbilityDamageLowering
{
    internal static AbilityEffect.Damage DamageEffect(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "cards", "amount", "attack", "ignoresTough", "maximum");
        var amount = Numeric(fields, "amount", location);
        bool attack = Marker(fields, "attack", location);
        int? maximum = fields.TryGetValue("maximum", out var bound)
            ? AbilityCostLowering.PositiveCount(bound, location.Child("maximum")) : null;
        if (maximum is not null && (attack || amount is not AbilityNumber.Constant { Value: > 0 }))
            throw location.Error("bounded recipients require positive constant ordinary damage");
        return new(Selected(fields, "cards", location), amount, attack)
        { IgnoresTough = Marker(fields, "ignoresTough", location), Maximum = maximum };
    }

    /// <summary>Lowers <c>dealDamage</c> where it stands.</summary>
    /// <remarks>
    /// rr:attack-player-ability-type.2.1: an ability labeled as an attack "is considered a single
    /// attack, even if that attack deals multiple instances of damage", so dealDamage in an
    /// attack's effect is that attack's damage. rr:attack-player-ability-type.5 counts the
    /// attacker as having "attacked each of those enemies": the attack's damage is dealt to
    /// enemies. Damage whose recipient is written as <c>you</c> can reach no enemy, and stays
    /// ordinary damage the player takes; reading only that one word here is our choice, and
    /// <see cref="Marvel.Cards.Run.AbilityAttackRecipients"/> raises for any other recipient
    /// that turns out not to be an enemy. Bounded recipients and ignoring tough are not
    /// implemented for attack damage, and the fields are refused there.
    /// </remarks>
    internal static AbilityEffect Placed(AbilityValue value, AbilityLocation location) =>
        location.InAttack && !(value is AbilityValue.Map map && map.Entries.TryGetValue("cards", out var cards)
            && cards is AbilityValue.Word { Value: "you" })
            ? AttackDamageEffect(value, location) : DamageEffect(value, location);

    internal static AbilityEffect.AttackDamage AttackDamageEffect(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "cards", "amount", "simultaneous");
        return new(Selected(fields, "cards", location), Numeric(fields, "amount", location))
        { SimultaneousPlacement = Marker(fields, "simultaneous", location) };
    }

    internal static AbilityEffect.MoveDamage MoveDamageEffect(AbilityValue value, AbilityLocation location, bool attack)
    {
        var fields = Fields(value, location, "from", "to", "amount");
        return new(Selected(fields, "from", location), Selected(fields, "to", location), Numeric(fields, "amount", location), attack);
    }

    internal static AbilityEffect.IndirectDamage IndirectEffect(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "among", "amount");
        return new(Selected(fields, "among", location), Numeric(fields, "amount", location));
    }

    internal static AbilityEffect.PreventDamage PreventDamageEffect(AbilityValue value, AbilityLocation location)
    {
        if (value is AbilityValue.Word)
        {
            FixedWord(value, location, "trigger.target");
            return new(new AbilityNumber.Constant(long.MaxValue));
        }
        var fields = Fields(value, location, "card", "amount");
        FixedWord(Required(fields, "card", location), location.Child("card"), "trigger.target");
        return new(fields.ContainsKey("amount") ? Numeric(fields, "amount", location) : new AbilityNumber.Constant(long.MaxValue));
    }

    // Engine choice: this spelling removes as many counters as damage remains and
    // prevents one damage per counter removed.
    internal static AbilityEffect.PreventDamage CounterPreventionEffect(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "card", "counter");
        var holder = Selected(fields, "card", location);
        string counter = Text(Required(fields, "counter", location), location.Child("counter"));
        return new(new AbilityNumber.Counters(holder, counter), new AbilityCounterPayment(holder, counter));
    }

}

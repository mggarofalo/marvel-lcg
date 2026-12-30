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

    /// <summary>Lowers <c>takeDamage</c> standing after the arrow.</summary>
    /// <remarks>
    /// A card that prints "take N damage" names who takes it, and the damage is not the damage of
    /// an attack, so the word takes a selection and an amount and nothing else. Once it resolves
    /// it places damage as <c>dealDamage</c> does (rr:damage); what differs is whether it can be
    /// chosen and how completely it resolves, which the runtime tables answer from
    /// <see cref="AbilityEffect.Damage.Taken"/>.
    /// </remarks>
    internal static AbilityEffect.Damage TakenEffect(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "cards", "amount");
        return new(Selected(fields, "cards", location), Numeric(fields, "amount", location), AttackVerb: false) { Taken = true };
    }

    /// <summary>Lowers <c>dealDamage</c> where it stands.</summary>
    /// <remarks>
    /// <para>
    /// rr:attack-player-ability-type.2.1: an ability labeled as an attack "is considered a single
    /// attack, even if that attack deals multiple instances of damage", so dealDamage in an
    /// attack's effect is that attack's damage. rr:attack-player-ability-type.5 counts the
    /// attacker as having "attacked each of those enemies": the attack's damage is dealt to
    /// enemies.
    /// </para>
    /// <para>
    /// Damage the resolving player's own identity takes there is not the attack's damage. Ruling
    /// 1a4413236d2a28d8: "using Aggressive Energy to pay for Berserker Barrage will not increase
    /// the damage Wolverine takes from its ability, just the damage he deals with it." It stays
    /// ordinary damage, read from the lowered selection so every spelling of that identity is
    /// classed alike. <see cref="Marvel.Cards.Run.AbilityAttackRecipients"/> raises for any other
    /// recipient that turns out not to be an enemy, and a selection that can keep no enemy is
    /// refused here. Bounded recipients and ignoring tough are not implemented for attack damage,
    /// and the fields are refused there.
    /// </para>
    /// </remarks>
    internal static AbilityEffect Placed(AbilityValue value, AbilityLocation location) =>
        location.InAttack && !(value is AbilityValue.Map map && map.Entries.TryGetValue("cards", out var cards)
            && SelectCards(cards, location.Child("cards")) is AbilityCardSelection.Bound
                { Binding: AbilityCardBinding.You or AbilityCardBinding.IdentityInForm })
            ? AttackDamageEffect(value, location) : DamageEffect(value, location);

    /// <summary>Lowers the damage of an attack.</summary>
    /// <remarks>
    /// One instruction is one sentence, and one sentence that damages several cards places all of
    /// it at once. No Rules Reference clause says so; rulings do. Ruling 4856d56ac3ed46f1: "You
    /// cannot target the villain with Shield Toss if you are engaged with a Guard minion because
    /// the damage is dealt simultaneously. Melee works different because it is split into two
    /// effects that each deal 3 damage." Ruling 4272a331899c0afd: "single-sentence abilities have
    /// their effects resolve simultaneously in MC, e.g. 'Deal 2 damage to each enemy.'" So the
    /// placement is read from the kind of selection the instruction names
    /// (<see cref="AbilitySelectionSorts.Several"/>), when the book loads: a selection that can
    /// keep several cards is one placement even when it keeps one. Deciding by the kind and not
    /// by a count taken during play is ours.
    /// </remarks>
    internal static AbilityEffect.AttackDamage AttackDamageEffect(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "cards", "amount", "total");
        var cards = Selected(fields, "cards", location);
        if (AbilitySelectionSorts.KeepsNoEnemy(cards))
            throw location.Child("cards").Error("an attack's damage is dealt to enemies; this selection keeps none");
        long? total = AbilityPowerLowering.DividedTotal(fields, attackOrThwart: true, location);
        return new(cards, total is null ? Numeric(fields, "amount", location) : new AbilityNumber.Constant(total.Value))
        { SimultaneousPlacement = AbilitySelectionSorts.Several(cards), Distributed = total is not null };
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

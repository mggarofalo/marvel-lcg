using static Marvel.Rules.Play.BasicPowers;
using static Marvel.Rules.Play.BasicPowerInitiation;
using static Marvel.Rules.Play.BasicPowerResolution;
using static Marvel.Rules.Play.BasicThwartPowers;
using static Marvel.Rules.Play.AllyBasicPowers;
using static Marvel.Rules.Play.BasicPowerStatus;
using Marvel.Rules.Events;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>Resolves scheduled character powers and their consequential damage.</summary>
public static class BasicPowerResolution
{

    /// <summary>
    /// Takes the thwart's threat off — <c>rr:thwart.1</c>.
    /// </summary>
    /// <remarks>
    /// "This removes threat equal to the character's THW value from the
    /// scheme." The mirror of <see cref="ResolveCharacterAttack"/>, and the
    /// place a scheme thwarted to zero is defeated from.
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="facts">The printed card data.</param>
    /// <param name="events">Where to record what happened.</param>
    /// <param name="scheduled">The thwart carried by the current agenda step.</param>
    public static void ResolveCharacterThwart(
        World world, ICardFacts facts, List<GameEvent> events,
        CharacterThwart scheduled)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(events);

        ArgumentNullException.ThrowIfNull(scheduled);
        var thwart = scheduled;

        if (thwart.Continuation is null
            && (world.Agenda.Occurrence?.BasicUse is { } use && !use.IsCurrent(world)
                || !TargetRemains(world, thwart)))
        {
            world.Agenda.CancelConsequentialDamage(
                thwart.Thwarter, thwart.Scheme, attack: false);
            CharacterAttackEnd.Abort(world, world.Agenda.Occurrence, events);
            return;
        }

        if (thwart.Continuation is not null)
        {
            var occurrence = world.Agenda.Occurrence
                ?? throw new RulesNotImplementedException(
                    "a character thwart resolved without an occurrence for its response window");
            // rr:thwart.2: "resolving that ability is considered to thwart the specified
            // scheme", so the thwart ends when the effect has finished and not where it stops.
            if (world.PowerAbilities.ResolveCardThwart(world, thwart, occurrence, events))
                CharacterAttackEnd.CompleteThwart(world, occurrence, basic: false, events);
            return;
        }

        if (thwart.Amount >= 0)
        {
            Threat.Remove(
                world,
                facts,
                world.ThreatAbilities,
                new ThreatRemovalRequest(world.Cards[thwart.Scheme],
                    thwart.Amount, thwart.Trigger, ThwartVerb,
                    LabeledAbilities.IdentityPlayer(world, world.Cards[thwart.Thwarter]))
                    { ResponsiblePlayer = thwart.Player, ByThwarting = true }, events);
            CompleteThwart(world, basic: false, events);
            return;
        }

        RemoveThreat(
            world, facts, world.Cards[thwart.Thwarter], world.Cards[thwart.Scheme], events, thwart.Player);
        CompleteThwart(world, basic: true, events);
    }

    private static void CompleteThwart(World world, bool basic, List<GameEvent> events)
    {
        if (world.Agenda.Occurrence is { } occurrence) CharacterAttackEnd.CompleteThwart(world, occurrence, basic, events);
    }

    /// <summary>
    /// Deals the attack's damage — <c>rr:attack-player-ability-type.1</c>.
    /// </summary>
    /// <remarks>
    /// "This deals damage equal to the character's ATK value to the enemy."
    /// Through <see cref="Damage"/>'s attack primitive, which is the same one an
    /// enemy's attack uses: <c>rr:damage</c> is one rule however the damage
    /// arrived.
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="facts">The printed card data.</param>
    /// <param name="events">Where to record what happened.</param>
    /// <param name="scheduled">The attack carried by the current agenda step.</param>
    public static void ResolveCharacterAttack(
        World world, ICardFacts facts, List<GameEvent> events,
        CharacterAttack scheduled)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(events);

        ArgumentNullException.ThrowIfNull(scheduled);
        var attack = scheduled;

        var occurrence = world.Agenda.Occurrence
            ?? throw new RulesNotImplementedException(
                "a character attack resolved without an occurrence for its response window");
        if (attack.Continuation is null && (!TargetRemains(world, attack)
            || occurrence.BasicUse is { } use && !use.IsCurrent(world)))
        {
            // `rr:consequential-damage.2` and `.2.1`: if an ally's basic-power
            // target leaves before application, the exhausted ally neither
            // attacked nor takes consequential damage. No AttackEnds condition
            // is added because the attack itself aborted.
            world.Agenda.CancelConsequentialDamage(
                attack.Attacker, attack.Enemy, attack: true);
            CharacterAttackEnd.Abort(world, occurrence, events);
            return;
        }
        if (attack.Continuation is not null)
        {
            // rr:attack-player-ability-type.2: "resolving that ability is considered to attack
            // the specified target", so the attack ends when the effect has finished and not
            // where it stops.
            if (world.PowerAbilities.ResolveCardAttack(world, attack, occurrence, events))
                CharacterAttackEnd.Complete(world, occurrence, events);
            return;
        }

        ResolveBasicCharacterAttack(world, facts, events, attack, occurrence);
    }

    private static void ResolveBasicCharacterAttack(
        World world, ICardFacts facts, List<GameEvent> events,
        CharacterAttack attack, Occurrence occurrence)
    {
        Card attacker = world.Cards[attack.Attacker];
        var source = attack.Source >= 0 ? world.Cards[attack.Source] : attacker;
        long amount = attack.Amount >= 0
            ? attack.Amount
            : StateFields.Modified(world, attacker, "attack", facts, world.Players);

        var target = world.Cards[attack.Enemy];
        occurrence.Retaliation = new(attacker.ObjectId, attacker.Incarnation,
            AttackKeywords.Has(world, attacker, source, Keywords.Ranged,
                basic: attack.Amount < 0 && attack.Source < 0, occurrence.AttackGrants.Keywords),
            [new(Attacked.Capture(target, facts), target.Area.Id)], attack.Trigger);

        amount = MoveDamage(world, facts, attack, source, amount, events);

        DamageAttacks.Resolve(world, facts,
            new AttackDamageRequest(attacker, source, world.Cards[attack.Enemy], amount, attack.Trigger, AttackVerb, Retaliate: false)
            { Basic = attack.Amount < 0 && attack.Source < 0,
                Granted = occurrence.AttackGrants.Keywords,
                BasicRecipient = Attacked.Capture(target, facts) }, events);

        CharacterAttackEnd.Complete(world, occurrence, events);
        occurrence.Also(Steps.BasicAttackEnds);
    }

    private static bool TargetRemains(World world, CharacterThwart thwart) =>
        DeckTypes.IsInPlay(world.Cards[thwart.Scheme].Area.Type)
        && world.Cards[thwart.Scheme].Incarnation == thwart.TargetIncarnation;

    private static bool TargetRemains(World world, CharacterAttack attack) =>
        DeckTypes.IsInPlay(world.Cards[attack.Enemy].Area.Type)
        && world.Cards[attack.Enemy].Incarnation == attack.TargetIncarnation;

    private static long MoveDamage(
        World world, ICardFacts facts, CharacterAttack attack, Card source,
        long amount, List<GameEvent> events)
    {
        if (attack.MoveFrom < 0) return amount;
        Card from = world.Cards[attack.MoveFrom];
        amount = Math.Min(amount, from.Damage);
        if (amount <= 0
            || !world.DamageAbilities.CanTakeDamage(world, world.Cards[attack.Enemy], source))
            return 0;
        DamageRecovery.Heal(world, facts, from, amount, attack.Trigger, "Move_Damage", events);
        return amount;
    }

    /// <summary>
    /// An ally's consequential damage —
    /// <c>rr:attack-player-ability-type.step.9</c>.
    /// </summary>
    /// <remarks>
    /// The icons sit under the field that was used, as stars inside
    /// <c>ATK</c>/<c>THW</c> rather than an attribute of their own — so the
    /// printed half is read and the modified half is looked up, the same split
    /// as <c>Damage.Health</c>.
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="facts">The printed card data.</param>
    /// <param name="ally">The ally that attacked or thwarted.</param>
    /// <param name="byAttack">Whether the field used was <c>ATK</c>.</param>
    /// <param name="verb">What the ally did: attacked or thwarted.</param>
    /// <param name="events">Where to record what happened.</param>
    public static void Consequential(
        World world, ICardFacts facts, Card ally, bool byAttack, string verb,
        List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(ally);
        ArgumentNullException.ThrowIfNull(events);

        Consequential(world, facts,
            new ConsequentialDamageFacts(ally, string.Equals(verb, AttackVerb, StringComparison.Ordinal), byAttack, Basic: false, Target: null),
            events);
    }

    /// <summary>Deals an ally the consequential damage for what <paramref name="made"/> describes.</summary>
    /// <param name="world">The board.</param>
    /// <param name="facts">The printed card data.</param>
    /// <param name="made">What the ally did.</param>
    /// <param name="events">Where to record what happened.</param>
    public static void Consequential(World world, ICardFacts facts, ConsequentialDamageFacts made, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);
        long consequential = ConsequentialDamageAmount.Of(world, facts, made);
        string verb = made.Attacked ? AttackVerb : ThwartVerb;
        var ally = made.Ally;

        DamagePlacement.Resolve(world, facts,
            new(ally, ally, consequential, verb, "Consequential_Damage") { Consequential = true }, events);
    }
}

using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The enemies one authored attack-damage sentence deals its damage to as attacked recipients.</summary>
/// <remarks>
/// <para>
/// Every authored attack-damage recipient passes through here, whether the
/// attack named it at initiation, declared it with several others, or reaches it
/// afterwards ("deal 1 damage to each minion", or an enemy a later sentence
/// chooses: "an enemy", "another enemy"). Ruling
/// 310af249be272877 treats each such recipient as attacked, as
/// rr:attack-player-ability-type.5 does: the attacker "is considered to have
/// attacked each of those enemies".
/// </para>
/// <para>
/// rr:cannot: "The word cannot is absolute". A recipient the attacking character
/// cannot attack is not dealt the attack's damage.
/// </para>
/// <para>
/// rr:attack-player-ability-type.2.1: "An ability labeled as an attack is considered a single
/// attack, even if that attack deals multiple instances of damage", so every damage sentence of
/// one is that attack's damage. No rule says what such a sentence is when its recipient is not
/// an enemy, so one that reaches a card of another kind raises.
/// </para>
/// </remarks>
internal static class AbilityAttackRecipients
{
    internal static IReadOnlyList<Card> Admit(
        AbilityDamageAndThreatContext context, Card attacker, IReadOnlyList<Card> targets)
    {
        if (targets.FirstOrDefault(target => !CardKinds.IsEnemy(EffectiveCards.Kind(target, context.World.Facts))) is { } other)
            throw new RulesNotImplementedException(
                $"'{context.Source.FaceId}' deals an attack's damage to '{other.FaceId}', which is not an enemy; that is not implemented");
        return [.. targets.Where(target => AttackPermissions.CanAttack(context.World, attacker, target)
            && Reaches(context.World, context.Program, context.Expressions.Bindings, context.PowerOccurrence, target, begun: true))];
    }

    /// <summary>Whether the attack <paramref name="power"/> began may deal its damage to <paramref name="target"/> now.</summary>
    /// <remarks>
    /// rr:attack-player-ability-type.2.1 makes every damage sentence of a labelled attack that
    /// attack's damage, so an enemy a later sentence reaches is attacked and must be one the
    /// attack may target then: rr:guard.1, "The engaged player cannot attack any villain", and
    /// rr:target.4.1, an effect "does not resolve against any of those game elements that is not
    /// a valid target". An enemy the attack was initiated against passed that judgement when it
    /// was, and is not judged again (rulings 6fd4652a06512d03, ca713a04a3ff5491: what arrives
    /// during the attack does not stop it). An attack that is asked about before it has begun
    /// (<paramref name="begun"/> false) was initiated against nothing yet, so every enemy is judged.
    /// </remarks>
    internal static bool Reaches(World world, AbilityProgram program, AbilityQueryContext query,
        Marvel.Rules.Timing.Occurrence? power, Card target, bool begun) =>
        ((begun || world.Agenda.PlayerAttackOf(power) is not null) && !IsLate(world, power, target))
        || AbilityAttackTargets.IsLegal(world, program, AbilityCardQueries.Resolver(query), query.Source, target);

    /// <summary>Whether the attack reaches <paramref name="target"/> after its initiation window.</summary>
    /// <remarks>
    /// Such a recipient is announced by its own attack-initiated occurrence
    /// before its damage (<see cref="LateAttackRecipientOperation"/>). The
    /// recipients the initiation window offered are the attack's enemy and any it
    /// declared alongside it. Authored attack damage is always dealt within a
    /// labelled attack; outside one there is no attack to announce a recipient in.
    /// </remarks>
    internal static bool IsLate(AbilityDamageAndThreatContext context, Card target) =>
        IsLate(context.World, context.PowerOccurrence, target);

    private static bool IsLate(World world, Marvel.Rules.Timing.Occurrence? power, Card target)
    {
        if (world.Agenda.PlayerAttackOf(power) is not { } attack) return false;
        return !SameCharacter(world, attack.Enemy, target)
            && !(attack.Continuation is AbilityPowerContinuation { DeclaredRecipients: { IsDefault: false } declared }
                && declared.Any(recipient => SameCharacter(world, recipient.Card, target)));
    }

    // rr:villain-defeat.3.1: a villain's next stage "is considered the same
    // character", so damage carried to it reaches no new enemy (ruling
    // 9aa6221cd0950fbb: "No, different stages of the same villain are not
    // different enemies."). Both
    // cards must be villains: no authored minion shares a villain's title today,
    // and one that did would be a different character.
    private static bool SameCharacter(World world, int initiated, Card target)
    {
        if (initiated == target.ObjectId) return true;
        if (initiated < 0) return false;
        var first = world.Cards[initiated];
        return CardKinds.IsVillain(EffectiveCards.Kind(target, world.Facts))
            && CardKinds.IsVillain(EffectiveCards.Kind(first, world.Facts))
            && EffectiveCards.Title(first, world.Facts) == EffectiveCards.Title(target, world.Facts);
    }

    /// <summary>
    /// Raises for a simultaneous late recipient that a card answers being attacked.
    /// </summary>
    /// <remarks>
    /// Simultaneous placement has no per-recipient announcement. Its only late
    /// recipients are the minions of an attack that names no enemy, and
    /// every admitted "when attacked" attachment attaches to a villain, so no
    /// admitted card reaches this raise.
    /// </remarks>
    internal static void RequireNoSimultaneousLateAnswer(
        AbilityDamageAndThreatContext context, IReadOnlyList<Card> targets)
    {
        foreach (var target in targets)
            if (IsLate(context, target) && AnswersItsAttack(context, target) is { } source)
                throw new RulesNotImplementedException(
                    $"'{source.FaceId}' answers its host being attacked, and simultaneous attack damage reaches '{target.FaceId}' after the attack's initiation");
    }

    private static Card? AnswersItsAttack(AbilityDamageAndThreatContext context, Card target) =>
        context.World.Cards.FirstOrDefault(card => card.FaceUp && card.Area.Host == target.ObjectId
            && context.Program.On(card.FaceId).Any(ability => AnswersHostAttack(ability.Trigger)));

    // Only the simultaneous splash guard reads this, and splash recipients are
    // minions. Every authored attachment keyed to its host on any event (an
    // attack, damage, or an attack's end, as Distracting Taunts) attaches to a
    // villain or an identity, so the event clause changes no current outcome.
    internal static bool AnswersHostAttack(AbilityTrigger trigger) =>
        (trigger.Event == Steps.AttackInitiated || trigger.Also == Steps.AttackInitiated)
        && trigger.Target is { IsAttachedTo: true };
}

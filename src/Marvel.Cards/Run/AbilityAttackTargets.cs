using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The enemies a card ability's attack may target: the attack effect's one answer.</summary>
/// <remarks>
/// rr:attack-player-ability-type.4: "Hero and ally attacks can target any enemy, unless a card
/// ability (such as guard) is preventing that enemy from being attacked." A card selector names
/// enemies by what they are; whether one may be attacked is decided here, for the attack that
/// would target it, on the live board (<see cref="Legal"/>) and on a projected one
/// (<see cref="Projected"/>). A choice keeps only the candidates its attack may target, so no
/// selector repeats this rule.
/// </remarks>
internal static class AbilityAttackTargets
{
    /// <summary>
    /// <see cref="BasicPowers.Attackable(World, ICardFacts, int)"/> narrowed by
    /// <see cref="Permits"/> for the character that performs <paramref name="source"/>'s attack.
    /// </summary>
    internal static IReadOnlyList<Card> For(World world, int player, Card source) =>
        [.. BasicPowers.Attackable(world, world.Facts, player, AbilityIgnores.Performed(world, player, source, Ignorable.None))
            .Where(card => Permits(world, player, source, card))];

    /// <summary>The enemies <paramref name="source"/>'s attack may target and damage, as the board holds them.</summary>
    /// <remarks>
    /// rr:target.3: "A target is valid for an ability or game function if any part of that ability
    /// can affect that target." An enemy that cannot take damage from this source is left out.
    /// </remarks>
    internal static IReadOnlyList<Card> Legal(World world, AbilityProgram program, int player, Card source) =>
        [.. For(world, player, source).Where(enemy => AbilityProgramQueries.CanTakeDamage(world, program, enemy, source))];

    /// <summary>Whether <paramref name="source"/>'s attack may target <paramref name="enemy"/> on the live board.</summary>
    internal static bool IsLegal(World world, AbilityProgram program, int player, Card source, Card enemy) =>
        Legal(world, program, player, source).Any(candidate => candidate.ObjectId == enemy.ObjectId);

    /// <summary>Whether the attack may target <paramref name="enemy"/> on the board an ability's earlier steps leave.</summary>
    /// <remarks>
    /// The same rule as <see cref="Legal"/>, read from the projection: rr:guard.1, "The engaged
    /// player cannot attack any villain", by the guard and engagement the projection holds, and
    /// the scenario's restriction to one villain by the villains it holds. What binds a single
    /// attacking character (<see cref="Permits"/>) and what protects an enemy from damage are
    /// read from the live board, which no projected step changes.
    /// </remarks>
    internal static bool Projected(Card enemy, AreaProjectionState state, AbilityAdmissionContext context)
    {
        var world = context.World;
        int player = AbilityCardQueries.Resolver(context.Query);
        var enemies = AbilityCardFilters.Projected(AbilityCardFilters.Enemies.Filter, state, context);
        if (enemies.All(candidate => candidate.ObjectId != enemy.ObjectId)
            || !AbilityProgramQueries.CanTakeDamage(world, context.Program, enemy, context.Source)
            || !Permits(world, player, context.Source, enemy))
            return false;
        if (!CardKinds.IsVillain(EffectiveCards.Kind(enemy, world.Facts))) return true;
        var restricting = enemies.Where(card => CardKinds.IsVillain(EffectiveCards.Kind(card, world.Facts))
            && state.ModifiedOf(context, card, VillainAttackRestrictions.OtherVillains) > 0);
        // rr:ignore: guard is not in effect for an attack whose performer ignores it.
        bool guarded = !AbilityIgnores.Performed(world, player, context.Source, Ignorable.None).Contains(Ignorable.Guard)
            && enemies.Any(card => GuardsAgainst(card, player, state, context));
        return !guarded && VillainAttackRestrictions.Allows(enemy, restricting);
    }

    // A minion the projection leaves engaged with the player, or one it has not moved.
    private static bool GuardsAgainst(Card card, int player, AreaProjectionState state, AbilityAdmissionContext context) =>
        EffectiveCards.Kind(card, context.World.Facts) == CardKind.Minion
        && state.ModifiedOf(context, card, "guard") > 0
        && (state.EngagedWith.GetValueOrDefault(card.ObjectId, -1) == player
            || !state.EngagedWith.ContainsKey(card.ObjectId) && card.Area.PlayArea == PlayArea.Of(player));

    /// <summary>
    /// Whether the character performing <paramref name="source"/>'s attack may attack
    /// <paramref name="enemy"/>. Live and projected attack-target reads both ask this one question.
    /// </summary>
    internal static bool Permits(World world, int player, Card source, Card enemy) =>
        Attacker(world, player, source) is not { } attacker || AttackPermissions.CanAttack(world, attacker, enemy);

    /// <summary>The character that would perform <paramref name="source"/>'s attack.</summary>
    /// <remarks>
    /// rr:you-your.12 and .14 make an event's or upgrade's attack one "performed by
    /// that player's identity"; rr:you-your.15 says an ally's attacks "are not
    /// considered to be performed by that player's identity". A prohibition that
    /// binds only an identity (<see cref="AttackPermissions"/>) therefore leaves an
    /// ally's attack untouched. A source no player resolves has no performer.
    /// </remarks>
    internal static Card? Attacker(World world, int player, Card source) =>
        player < 0
            ? null : LabeledAbilities.Performer(world, world.Facts, player, source);
}

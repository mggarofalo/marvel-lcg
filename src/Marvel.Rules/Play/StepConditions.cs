using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using static Marvel.Rules.Play.Steps;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>Maps scheduled procedures to their triggering conditions.</summary>
public static class StepConditions
{
    private static readonly ReadOnlyDictionary<string, ImmutableArray<string>> Conditions = new(
        new Dictionary<string, ImmutableArray<string>>(StringComparer.Ordinal)
    {
        [VillainPhaseBeginning.Begins] = [VillainPhaseBeginning.Begins],
        [PlaceThreat] = [ThreatWouldBePlaced],
        [PlaceThreatEffect] = [ThreatWouldBePlaced],
        [MainSchemeCompletionOperation.Completed] = [MainSchemeCompletionOperation.Completed],

        // Two conditions at one moment again: an attack *is* an activation
        // (`rr:activation`, "whenever an enemy attacks or schemes, it is
        // considered to have activated"), so both are true of the same
        // occurrence and `rr:triggering-condition.2` gives them one window
        // pair between them.
        [Steps.Attack] = [EnemyActivates, AttackInitiated],
        [Scheme] = [EnemyActivates, EnemySchemes],
        [SchemeThreat] = [ThreatWouldBePlaced],
        [EndSchemeEarly] = [SchemeEnds],
        [GiveBoostCard] = ["WhenBoostCardGiven"],
        [DeclareDefender] = ["WhenDefenderDeclared"],
        [HeroDefenseTiming.Defends] = [HeroDefenseTiming.Defends],
        [BoostFaceupOperation.Faceup] = [BoostFaceupOperation.Faceup],
        [BoostAbilityOperation.Resolve] = [],
        [FlipBoostCards] = ["WhenBoostCardsFlipped"],
        // Damage from an attack is imminent before this step applies. Whether
        // it was dealt is known only afterwards: Tough may prevent it, so the
        // completed attack adds `DamageDealt` only when damage actually lands.
        // rr:attack-enemy-activation.step.6 groups its damage responses with
        // the other attack-end responses after the attack finishes.
        [DealAttackDamage] = [DamageWouldBeDealt],
        [PrepareIndirectAttackDamage] = [DamageWouldBeDealt],
        [EndAttack] = [AttackEnds],
        [DealEncounterCards] = ["WhenEncounterCardsDealt"],
        [RevealEncounterCard] = [CardRevealed],
        [SurgeKeywordOperation.Condition] = [SurgeKeywordOperation.Condition],
        [TurnAction] = [TurnAction],
        [CardDefeated] = [CardDefeated],
        [CharacterAttacks] = [AttackInitiated],
        [LateAttackRecipientOperation.Step] = [AttackInitiated],
        [CharacterThwarts] = [CharacterThwartsScheme],
        [DamageWouldBeDealt] = [DamageWouldBeDealt],
        [CardWouldBeDefeated] = [CardWouldBeDefeated],
        // Playing a non-event card is one occurrence that both plays the card
        // and makes it enter play. `rr:triggering-condition.2` gives a single
        // occurrence that creates several triggering conditions one pair of
        // windows rather than one pair per description of the moment.
        [CardPlayed] = [CardPlayed, CardEntersPlay],
        [EventPlayed] = [CardPlayed],
        [EventPlayTiming.Initiated] = [EventPlayTiming.Initiated],
        [CardEntersPlay] = [CardEntersPlay],
        // Two conditions at one moment: a form change is a flip of the card
        // that grants the form (`rr:form-change-form.1`, `.6`), so "after you
        // change form" and "when a character flips" are both true of it and
        // `rr:triggering-condition.2` gives them one window pair.
        [FormChanged] = [FormChanged, CardFlipOperation.Flipped],
        [CardFlipOperation.Flipped] = [CardFlipOperation.Flipped],
        [PlayerTurnTiming.Ends] = [PlayerTurnTiming.Ends],
        [PlayerTurnTiming.Begins] = [PlayerTurnTiming.Begins],
        [BasicPowerTiming.RecoveryUsed] = [BasicPowerTiming.RecoveryUsed],
        [ChooseOption] = ["WhenOptionChosen"],
        [PassFirstPlayerToken] = ["WhenFirstPlayerTokenPassed"],
        [VillainStepOneTiming.Completed] = [VillainStepOneTiming.Completed],

        // Two conditions at one moment, because `rr:villain-phase.step.6` is
        // titled "End of Villain Phase and Round" and both are reached there.
        // `rr:triggering-condition.2` gives them one interrupt window and one
        // response window between them.
        [EndVillainPhase] = [PhaseEnd.VillainPhaseEnds, PhaseEnd.RoundEnds],
        [EndPlayerPhase] = [PhaseEnd.PlayerPhaseEnds],
        [CardReadying.WouldReady] = [CardReadying.WouldReady],
        [CardDiscarding.WouldDiscard] = [CardDiscarding.WouldDiscard],
        [BoostIconCounting.Counted] = [BoostIconCounting.Counted],
    });

    /// <summary>The triggering conditions a step creates.</summary>
    /// <param name="what">One of the step names here.</param>
    public static IReadOnlyList<string> ConditionsOf(string what) =>
        Conditions.TryGetValue(what, out var conditions) ? conditions : [what];

    /// <summary>
    /// Every triggering condition any step in this engine produces.
    /// </summary>
    /// <remarks>
    /// Derived from the table above rather than listed again, so that it cannot
    /// fall behind it. What it is for: an authored card names the condition it
    /// answers, and a card naming one nothing ever produces would sit in the
    /// dataset looking implemented and never fire. Holding the two sets against
    /// each other turns that into a failing test.
    /// </remarks>
    public static IReadOnlySet<string> EveryCondition { get; } =
        Conditions.Values.SelectMany(each => each).Concat(
                // These depend on the concrete occurrence rather than solely
                // on its scheduled step name.
                [ResourceSpentWindow.Condition, PreparationAbilityResolvedOperation.Condition, BasicPowerTiming.Initiated, DamageDealt, ThreatPlaced, MinionEngagement.Engaged, VillainStepOneTiming.ThreatPlaced, SchemeEnds, BasicAttackEnds, BasicPowerTiming.ThwartEnds,
                    CharacterPowerTiming.ThwartEnds, CharacterPowerTiming.HeroClearedScheme, BoostFaceupOperation.AttackFaceup, CardReadying.Readied,
                    ExcessDamageTiming.ExcessDamageDealt, ExcessDamageTiming.AttackExcessDamageWouldBeDealt,
                    AttackDealtDamageTiming.AttackDealtDamage]).ToFrozenSet(StringComparer.Ordinal);

    /// <summary>The label of the occurrence an enemy's completed activation is delivered as.</summary>
    /// <remarks>
    /// Not a step's condition: the engine hands a completed activation to the
    /// activating card's own text directly, as the result of the suspended
    /// activation. The spelling is the engine's.
    /// </remarks>
    public const string ActivationCompleted = "WhenActivationCompleted";

    /// <summary>Whether the engine ever produces an occurrence a trigger naming this could answer.</summary>
    /// <param name="condition">The condition a trigger names.</param>
    public static bool Produces(string condition) =>
        EveryCondition.Contains(condition) || condition is ActivationCompleted or DamageConditions.ConsequentialDamageWouldBeDealt;
}

using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityInitiationConstraints;
using static Marvel.Cards.Run.AbilityInstructionAdmissions;
using static Marvel.Cards.Run.AbilityLeafAdmissions;
using static Marvel.Cards.Run.AbilityStructureAdmissions;
using static Marvel.Cards.Run.AbilityTokenAdmissions;
using static Marvel.Cards.Run.AbilityTargetAdmission;

namespace Marvel.Cards.Run;

/// <summary>How one compiled effect record answers admission.</summary>
/// <remarks>
/// Every concrete <see cref="AbilityEffect"/> record has exactly one arm in
/// <see cref="For"/>, and no lookup falls back to an answer: a record without
/// an arm raises, and <c>AbilityEffectAdmissionTests</c> fails for it.
/// A row states both answers, so a record that affects nothing says so
/// through <see cref="NoTarget"/> and <see cref="Unconstrained"/> rather than
/// by being absent.
/// </remarks>
/// <param name="Target">
/// Whether the effect has no target of its own, an invalid one, or a valid
/// one (<c>rr:target.2</c>, <c>rr:target.3</c>).
/// </param>
/// <param name="Initiation">
/// Whether every choice and constraint the effect needs before it begins has
/// an answer (<c>rr:initiating-abilities</c>).
/// </param>
/// <param name="OwnsCandidates">
/// Whether the effect reads a changing prior binding itself, so its target is
/// not judged once per prior candidate.
/// </param>
internal sealed record AbilityEffectAdmission(
    AbilityEffectAdmission.TargetRule Target,
    AbilityEffectAdmission.InitiationRule Initiation,
    bool OwnsCandidates)
{
    internal delegate TargetLegality TargetRule(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange);

    internal delegate bool InitiationRule(AbilityEffect node, AbilityAdmissionScope cast);

    /// <summary>The row of this effect's record.</summary>
    /// <remarks>
    /// The one switch over effect records. Its only fallback raises before any
    /// offer is made, and <c>AbilityEffectAdmissionTests</c> holds every record
    /// to an arm of its own.
    /// </remarks>
    internal static AbilityEffectAdmission For(AbilityEffect node) => node switch
    {
        AbilityEffect.Sequence => Frame(SequenceTargetLegality, CanInitiateSequence),
        AbilityEffect.Simultaneous => Frame(SimultaneousTargetLegality, CanInitiateAnd),
        AbilityEffect.Conditional => Frame(ConditionalTargetLegality, CanInitiateIf),
        AbilityEffect.Dependent => Frame(DependentTargetLegality, CanInitiateThenOrOtherwise),
        AbilityEffect.EachPlayer => Leaf(NoTarget, Unconstrained),
        AbilityEffect.ForEach => Frame(ForEachTargetLegality, CanInitiateForEach),
        // A future-target lasting effect has no target node in this tree.
        AbilityEffect.EachTime => Frame(NoTarget, CanInitiateEachTime),
        // The choice itself is validated by CanInitiateChoice and OptionIsLegal.
        AbilityEffect.Choose => Frame(NoTarget, CanInitiateChoice),
        AbilityEffect.ChooseCard => Frame(ChooseCardTargetLegality, CanInitiateChooseCard),
        AbilityEffect.AfterActivation => Leaf(BodyTargetLegality, Unconstrained),
        AbilityEffect.DelayedDiscard => Frame(NoTarget, Unconstrained),
        AbilityEffect.DelayedStun => Frame(NoTarget, Unconstrained),
        AbilityEffect.Power { Kind: AbilityPowerKind.Defense } => Frame(PowerTargetLegality, CanInitiatePower),
        AbilityEffect.Power => Leaf(PowerTargetLegality, CanInitiatePower),
        AbilityEffect.ThwartGroup => Leaf(NoTarget, CanInitiateThwartGroup),
        AbilityEffect.ActivateEnemies => Leaf(ActivatedEnemiesTargetLegality, Unconstrained),

        AbilityEffect.Heal => Leaf(DamageAndThreat, Unconstrained),
        AbilityEffect.SetHitPoints => Leaf(DamageAndThreat, Unconstrained),
        AbilityEffect.Damage => Leaf(DamageAndThreat, Unconstrained),
        AbilityEffect.AttackDamage => Leaf(DamageAndThreat, Unconstrained),
        AbilityEffect.IndirectDamage => Leaf(DamageAndThreat, Unconstrained),
        AbilityEffect.MoveDamage => Leaf(DamageAndThreat, Unconstrained),
        AbilityEffect.PlaceThreat => Leaf(DamageAndThreat, Unconstrained),
        AbilityEffect.RemoveThreat => Leaf(DamageAndThreat, Unconstrained),
        AbilityEffect.MoveThreat => Leaf(DamageAndThreat, Unconstrained),
        AbilityEffect.PreventThreat => Leaf(ThreatPrevention, Unconstrained),
        AbilityEffect.PreventDamage => Leaf(NoTarget, Unconstrained),
        AbilityEffect.PreventDamageFrom => Leaf(NoTarget, Unconstrained),
        AbilityEffect.PreventDamageWhile => Leaf(NoTarget, Unconstrained),
        AbilityCounterEffect.PlaceCounters => Leaf(CounterPlacement, CanInitiateCounterPlacement),
        AbilityCounterEffect.RemoveCounters => Leaf(CounterRemoval, Unconstrained),
        AbilityCounterEffect.MoveCounters => Leaf(CounterMovement, Unconstrained),
        AbilityEnemyDamageEffect.HealOnEnemyDamage => Leaf(NoTarget, Unconstrained),
        AbilityEnemyDamageEffect.IncreaseExcessDamage => Leaf(NoTarget, Unconstrained),
        AbilityEffect.DealEncounterCard => Leaf(DamageAndThreat, Unconstrained),
        AbilityGameAreaEffect.CreateGameArea => Leaf(DamageAndThreat, Unconstrained),

        AbilityEffect.ResolveInvocation => Leaf(NoTarget, CanResolveInvocation),
        // ruling:8c9c9d30f4c01189: an Invocation can affect itself by
        // entering its discard pile even when its other targets are invalid.
        AbilityEffect.DiscardInvocation => Leaf(InvocationDiscard, Unconstrained),
        AbilityEffect.ReturnInvocation => Leaf(NoTarget, Unconstrained),
        AbilityEffect.AttackAnotherEnemy => Leaf(NoTarget, Unconstrained),
        AbilityEffect.BoostBasicUse => Leaf(BasicUse, Unconstrained),
        AbilityEffect.ModifyPlayedEvent => Leaf(PlayedEventModification, Unconstrained),
        // rr:target.1 includes "you"; rr:target.3.5 excludes a target
        // that "cannot perform" the requested game function.
        AbilityEffect.ChangeForm => Leaf(FormChange, Unconstrained),
        AbilityEffect.ReplaceStatus => Leaf(StatusReplacement, Unconstrained),
        AbilityEffect.RemoveStatuses => Leaf(StatusRemoval, Unconstrained),
        AbilityEffect.GiveStatus => Leaf(CardAction, Unconstrained),
        AbilityEffect.Draw => Leaf(Drawing, CanInitiateDraw),
        AbilityEffect.DrawToHandSize => Leaf(NoTarget, Unconstrained),
        AbilityEffect.GainSurge => Leaf(NoTarget, Unconstrained),
        AbilityCardPlayEffect.PlayFromHand => Leaf(NoTarget, ScopedPlay),
        AbilityRoundEffect.MarkThisRound => Leaf(NoTarget, Unconstrained),
        AbilityEffect.Generate => Leaf(NoTarget, Unconstrained),
        AbilityEffect.DoubleResourceFor => Leaf(NoTarget, Unconstrained),
        AbilityPricingEffect.ReduceSelfCostPerControlledTrait => Leaf(NoTarget, Unconstrained),
        AbilityPricingEffect.ReduceSelfCostPerEngagedMinion => Leaf(NoTarget, Unconstrained),
        AbilityPricingEffect.ReduceUpgradeCostOnThis => Leaf(NoTarget, Unconstrained),
        AbilityPricingEffect.ReduceFirstAllyCost => Leaf(NoTarget, Unconstrained),
        AbilityPricingEffect.IncreaseNextEventCost => Leaf(NoTarget, Unconstrained),
        AbilityPricingEffect.ReduceNextCardCost => Leaf(NoTarget, Unconstrained),
        AbilityEffect.AllowPlayBeneath => Leaf(NoTarget, Unconstrained),
        AbilityEffect.AllowPlayFromDiscard => Leaf(NoTarget, Unconstrained),
        AbilityEffect.AttachCards => Leaf(Attachment, Unconstrained),
        AbilityEffect.ReleaseBeneath => Leaf(BeneathRelease, Unconstrained),
        AbilityEffect.StoreBeneath => Leaf(BeneathStorage, Unconstrained),
        AbilityEffect.ChooseStatusRecipients => Leaf(StatusRecipients, Unconstrained),
        AbilityRecipientEffect.ChooseHealRecipients => Leaf(HealRecipients, Unconstrained),
        AbilityEffect.ChooseCardsToHand => Leaf(GroupRetrieval, Unconstrained),
        AbilityEffect.ExhaustAnyNumber => Leaf(NoTarget, Unconstrained),
        AbilityEffect.InitializeAuxiliaryDeck => Leaf(NoTarget, Unconstrained),
        AbilityEffect.Shuffle => Leaf(NoTarget, Unconstrained),
        AbilityEffect.GrantTrait { Until: not null } => Leaf(CardAction, CanInitiateLastingGrant),
        AbilityEffect.GrantField { Until: not null } => Leaf(CardAction, CanInitiateLastingGrant),
        AbilityEffect.GrantTrait => Leaf(NoTarget, Unconstrained),
        AbilityEffect.GrantField => Leaf(NoTarget, Unconstrained),
        AbilityEffect.DefineBaseValue => Leaf(NoTarget, Unconstrained),
        AbilityEffect.DefineProfile => Leaf(NoTarget, Unconstrained),
        AbilityEffect.GrantTraitCharacters => Leaf(TraitGroup, Unconstrained),
        AbilityEffect.GrantControlledCharacters => Leaf(NoTarget, Unconstrained),
        AbilityEffect.DealEncounterCards => Leaf(NoTarget, Unconstrained),
        AbilityEffect.EngageTopAsMinion => Leaf(NoTarget, Unconstrained),
        AbilityEffect.DiscardTop => Leaf(NoTarget, Unconstrained),
        AbilityEffect.DiscardUntil => Leaf(DiscardingUntil, Unconstrained),
        AbilityEffect.MoveCard => Leaf(CardAction, Unconstrained),
        AbilityEffect.Search => Leaf(Searching, Unconstrained),
        AbilityEffect.RecruitDiscarded => Leaf(NoTarget, Unconstrained),
        AbilityEffect.PutIntoPlay => Leaf(AllyEntry, Unconstrained),
        AbilityEffect.ChooseTopForHand => Leaf(NoTarget, Unconstrained),
        AbilityEffect.InspectEncounterTop => Leaf(EncounterTop, Unconstrained),
        AbilityEffect.InspectDiscardOrderEncounterTop => Leaf(EncounterTop, Unconstrained),
        AbilityEffect.ChooseDiscardToShuffle => Leaf(DiscardShuffle, Unconstrained),
        AbilityEffect.DiscardResourceIcons => Leaf(NoTarget, Unconstrained),
        AbilityEffect.DiscardHandCards => Leaf(NoTarget, Unconstrained),
        AbilityEffect.DiscardHandWithResource => Leaf(NoTarget, Unconstrained),
        AbilityEffect.DiscardHandOfKind => Leaf(NoTarget, Unconstrained),
        AbilityEffect.RecoverDiscardedByResource => Leaf(NoTarget, Unconstrained),
        AbilityEffect.PayOrEffect => Leaf(NoTarget, Unconstrained),

        AbilityEffect.CardAction action => Leaf(CardActionTarget(action.Instruction), Unconstrained),
        AbilityEffect.Fixed instruction => Leaf(FixedTarget(instruction.Instruction), FixedInitiation(instruction.Instruction)),
        _ => throw new RulesNotImplementedException(
            $"effect record '{node.GetType().Name}' does not answer admission"),
    };

    /// <summary>The effect names no target of its own.</summary>
    /// <remarks>
    /// <c>rr:target.3.4</c> needs only one effect of an ability able to affect
    /// a target, so an effect with none neither supplies nor spoils one.
    /// </remarks>
    internal static TargetLegality NoTarget(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        TargetLegality.None;

    /// <summary>The effect needs no choice or condition answered before it begins.</summary>
    internal static bool Unconstrained(AbilityEffect node, AbilityAdmissionScope cast) => true;

    /// <summary>A row for a record that is judged once per prior candidate.</summary>
    private static AbilityEffectAdmission Leaf(TargetRule target, InitiationRule initiation) =>
        new(target, initiation, OwnsCandidates: false);

    /// <summary>A row for a record that reads a changing prior binding itself.</summary>
    private static AbilityEffectAdmission Frame(TargetRule target, InitiationRule initiation) =>
        new(target, initiation, OwnsCandidates: true);

    /// <summary>A target rule judged only from whether the effect can apply.</summary>
    internal static TargetLegality ValidWhen(bool canApply) =>
        canApply ? TargetLegality.Valid : TargetLegality.Invalid;
}

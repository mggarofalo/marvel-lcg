using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityInitiationConstraints;
using static Marvel.Cards.Run.AbilityInstructionAdmissions;
using static Marvel.Cards.Run.AbilityInstructionAreas;
using static Marvel.Cards.Run.AbilityLeafAdmissions;
using static Marvel.Cards.Run.AbilityStructureAdmissions;
using static Marvel.Cards.Run.AbilityTokenAdmissions;
using static Marvel.Cards.Run.AbilityTargetAdmission;
using Writes = Marvel.Cards.Run.AbilityAreaWrites;

using static Marvel.Cards.Run.AbilitySequenceAdmission;
namespace Marvel.Cards.Run;

/// <summary>How one compiled effect record answers admission and the areas it writes.</summary>
/// <remarks>
/// Every concrete <see cref="AbilityEffect"/> record has exactly one arm in
/// <see cref="For"/>, and no lookup falls back to an answer: a record without
/// an arm raises, and <c>AbilityEffectAdmissionTests</c> fails for it.
/// A row states every answer, so a record that affects nothing says so
/// through <see cref="NoTarget"/>, <see cref="Unconstrained"/> and
/// <see cref="AbilityAreaWrites.Nothing"/> rather than by being absent.
/// The areas answer lives in the same row because admission is what asks it:
/// whether an earlier step can change what a later one reads.
/// </remarks>
/// <param name="Target">
/// Whether the effect has no target of its own, an invalid one, or a valid
/// one (<c>rr:target.2</c>, <c>rr:target.3</c>).
/// </param>
/// <param name="Initiation">
/// Whether every choice and constraint the effect needs before it begins has
/// an answer (<c>rr:initiating-abilities</c>).
/// </param>
/// <param name="Areas">
/// Whether the effect may change any area a query names, asked before it
/// resolves; <see cref="AbilityAreaWrites"/> holds the answers.
/// </param>
/// <param name="OwnsCandidates">
/// Whether the effect reads a changing prior binding itself, so its target is
/// not judged once per prior candidate.
/// </param>
internal sealed record AbilityEffectAdmission(
    AbilityEffectAdmission.TargetRule Target,
    AbilityEffectAdmission.InitiationRule Initiation,
    AbilityEffectAdmission.AreaRule Areas,
    bool OwnsCandidates)
{
    internal delegate TargetLegality TargetRule(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange);

    internal delegate bool InitiationRule(AbilityEffect node, AbilityAdmissionScope cast);

    internal delegate bool AreaRule(AbilityEffect node, AbilityAreaMutationQuery query);

    /// <summary>The row of this effect's record.</summary>
    /// <remarks>
    /// The one switch over effect records. Its only fallback raises before any
    /// offer is made, and <c>AbilityEffectAdmissionTests</c> holds every record
    /// to an arm of its own.
    /// </remarks>
    internal static AbilityEffectAdmission For(AbilityEffect node) => node switch
    {
        AbilityEffect.Sequence => Frame(SequenceTargetLegality, CanInitiateSequence, Writes.Ordered),
        AbilityEffect.Simultaneous => Frame(SimultaneousTargetLegality, CanInitiateAnd, Writes.Ordered),
        AbilityEffect.Conditional => Frame(ConditionalTargetLegality, CanInitiateIf, Writes.Branches),
        AbilityEffect.Dependent => Frame(DependentTargetLegality, CanInitiateThenOrOtherwise, Writes.Dependent),
        AbilityEffect.EachPlayer => Leaf(NoTarget, Unconstrained, Writes.PerPlayer),
        AbilityEffect.ForEach => Frame(ForEachTargetLegality, CanInitiateForEach, Writes.Repeated),
        // A future-target lasting effect has no target node in this tree.
        AbilityEffect.EachTime => Frame(NoTarget, CanInitiateEachTime, Writes.Children),
        // The choice itself is validated by CanInitiateChoice and OptionIsLegal.
        AbilityEffect.Choose => Frame(NoTarget, CanInitiateChoice, Writes.Options),
        AbilityEffect.ChooseCard => Frame(ChooseCardTargetLegality, CanInitiateChooseCard, Writes.ChosenBody),
        // A record of a cost alone is performed while paying; the payment asks it, and no effect holds one.
        AbilityCostEffect => Leaf(NoTarget, OnlyBeforeTheArrow, Writes.Nothing),
        AbilityEffect.AfterActivation => Leaf(BodyTargetLegality, Unconstrained, Writes.Body),
        AbilityEffect.DelayedDiscard => Frame(NoTarget, Unconstrained, Writes.Body),
        AbilityEffect.DelayedStun => Frame(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.Power { Kind: AbilityPowerKind.Defense } => Frame(PowerTargetLegality, CanInitiatePower, Writes.Body),
        AbilityEffect.Power => Leaf(PowerTargetLegality, CanInitiatePower, Writes.Body),
        AbilityEffect.ThwartGroup => Leaf(NoTarget, CanInitiateThwartGroup, Writes.Nothing),
        AbilityEffect.ActivateEnemies => Leaf(ActivatedEnemiesTargetLegality, Unconstrained, Writes.Anything),

        AbilityEffect.Heal => Leaf(DamageAndThreat, Unconstrained, Writes.Nothing),
        AbilityEffect.SetHitPoints => Leaf(DamageAndThreat, Unconstrained, Writes.Nothing),
        AbilityEffect.Damage { Taken: true } => Leaf(AbilityTakenDamage.TargetLegalityOf, Unconstrained, Writes.Damaged),
        AbilityEffect.Damage => Leaf(DamageAndThreat, Unconstrained, Writes.Damaged),
        AbilityEffect.AttackDamage => Leaf(DamageAndThreat, Unconstrained, Writes.Damaged),
        AbilityEffect.IndirectDamage => Leaf(DamageAndThreat, Unconstrained, Writes.IndirectlyDamaged),
        AbilityEffect.MoveDamage => Leaf(DamageAndThreat, Unconstrained, Writes.DamageMoved),
        AbilityEffect.PlaceThreat => Leaf(DamageAndThreat, Unconstrained, Writes.Nothing),
        AbilityEffect.RemoveThreat => Leaf(DamageAndThreat, Unconstrained, Writes.ThreatRemoved),
        AbilityEffect.MoveThreat => Leaf(DamageAndThreat, Unconstrained, Writes.Nothing),
        AbilityEffect.PreventThreat => Leaf(ThreatPrevention, Unconstrained, Writes.Nothing),
        AbilityEffect.PreventDamage => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.PreventDamageFrom => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.PreventDamageWhile => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityCounterEffect.PlaceCounters => Leaf(CounterPlacement, CanInitiateCounterPlacement, Writes.Nothing),
        AbilityCounterEffect.RemoveCounters => Leaf(CounterRemoval, Unconstrained, Writes.Nothing),
        AbilityCounterEffect.MoveCounters => Leaf(CounterMovement, Unconstrained, Writes.Nothing),
        AbilityEnemyDamageEffect.HealOnEnemyDamage => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEnemyDamageEffect.IncreaseExcessDamage => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.DealEncounterCard => Leaf(DamageAndThreat, Unconstrained, Writes.EncounterDeck),
        AbilityGameAreaEffect.CreateGameArea => Leaf(DamageAndThreat, Unconstrained, Writes.GameAreaCreated),

        AbilityEffect.ResolveInvocation => Leaf(NoTarget, CanResolveInvocation, Writes.Nothing),
        // ruling:8c9c9d30f4c01189: an Invocation can affect itself by
        // entering its discard pile even when its other targets are invalid.
        AbilityEffect.DiscardInvocation => Leaf(InvocationDiscard, Unconstrained, Writes.Anything),
        AbilityEffect.ReturnInvocation => Leaf(NoTarget, Unconstrained, Writes.Anything),
        // rr:lasting-effects.6: an effect lasting for a period "can only be initiated during that
        // time period". An attack's own grants are carried by its Power record and need no arm.
        AbilityActivityEffect.Grant => Leaf(ActivityGrant, Unconstrained, Writes.Nothing),
        // What a thwart ignores is carried by the thwart and judged with its target; it has no target of its own.
        AbilityActivityEffect.Ignore => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.ModifyPlayedEvent => Leaf(PlayedEventModification, Unconstrained, Writes.Nothing),
        // rr:target.1 includes "you"; rr:target.3.5 excludes a target
        // that "cannot perform" the requested game function.
        AbilityEffect.ChangeForm => Leaf(FormChange, Unconstrained, Writes.Nothing),
        AbilityEffect.Flip => Leaf(AbilityFlips.Target, Unconstrained, AbilityFlips.Writes),
        AbilityEffect.ReplaceStatus => Leaf(StatusReplacement, Unconstrained, Writes.StatusCards),
        AbilityEffect.RemoveStatuses => Leaf(StatusRemoval, Unconstrained, Writes.StatusCards),
        AbilityEffect.GiveStatus => Leaf(CardAction, Unconstrained, Writes.StatusCards),
        AbilityEffect.Draw => Leaf(Drawing, CanInitiateDraw, Writes.Drawn),
        AbilityEffect.DrawToHandSize => Leaf(NoTarget, Unconstrained, Writes.DrawnToHandSize),
        AbilityEffect.GainSurge => Leaf(NoTarget, Unconstrained, Writes.Anything),
        AbilityCardPlayEffect.PlayFromHand => Leaf(NoTarget, ScopedPlay, Writes.Anything),
        AbilityRoundEffect.MarkThisRound => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.Generate => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.DoubleResourceFor => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityPricingEffect.ReduceSelfCostPerControlledTrait => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityPricingEffect.ReduceSelfCostPerEngagedMinion => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityPricingEffect.ReduceUpgradeCostOnThis => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityPricingEffect.ReduceFirstAllyCost => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityPricingEffect.IncreaseNextEventCost => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityPricingEffect.ReduceNextCardCost => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.AllowPlayBeneath => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.AllowPlayFromDiscard => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.AttachCards => Leaf(Attachment, Unconstrained, Writes.Attached),
        AbilityEffect.ReleaseBeneath => Leaf(BeneathRelease, Unconstrained, Writes.Anything),
        AbilityEffect.StoreBeneath => Leaf(BeneathStorage, Unconstrained, Writes.StoredBeneath),
        AbilityEffect.ChooseStatusRecipients => Leaf(StatusRecipients, Unconstrained, Writes.StatusCards),
        AbilityRecipientEffect.ChooseHealRecipients => Leaf(HealRecipients, Unconstrained, Writes.Nothing),
        AbilityEffect.ChooseCardsToHand => Leaf(GroupRetrieval, Unconstrained, Writes.Anything),
        AbilityEffect.ExhaustAnyNumber => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.InitializeAuxiliaryDeck => Leaf(NoTarget, Unconstrained, Writes.Anything),
        AbilityEffect.Shuffle => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.GrantTrait { Lasts: not null } => Leaf(CardAction, CanInitiateLastingGrant, Writes.Nothing),
        AbilityEffect.GrantField { Lasts: not null } => Leaf(CardAction, CanInitiateLastingGrant, Writes.Nothing),
        AbilityEffect.GrantTrait => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.GrantField => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.DefineBaseValue => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.DefineProfile => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.GrantTraitCharacters => Leaf(TraitGroup, Unconstrained, Writes.Nothing),
        AbilityEffect.GrantControlledCharacters => Leaf(NoTarget, Unconstrained, Writes.Nothing),
        AbilityEffect.DealEncounterCards => Leaf(NoTarget, Unconstrained, Writes.EncounterDeck),
        AbilityEffect.EngageTopAsMinion => Leaf(NoTarget, Unconstrained, Writes.EngagedTop),
        AbilityEffect.DiscardTop => Leaf(NoTarget, Unconstrained, Writes.EncounterDeck),
        AbilityEffect.DiscardUntil => Leaf(DiscardingUntil, Unconstrained, Writes.DiscardedUntil),
        AbilityEffect.MoveCard => Leaf(CardAction, Unconstrained, Writes.Moved),
        AbilityEffect.Search => Leaf(Searching, Unconstrained, Writes.Searched),
        AbilityEffect.RecruitDiscarded => Leaf(NoTarget, Unconstrained, Writes.Recruited),
        AbilityEffect.PutIntoPlay => Leaf(AllyEntry, Unconstrained, Writes.EnteredPlay),
        AbilityEffect.ChooseTopForHand => Leaf(NoTarget, Unconstrained, Writes.TopChosenForHand),
        AbilityEffect.InspectEncounterTop => Leaf(EncounterTop, Unconstrained, Writes.Nothing),
        AbilityEffect.InspectDiscardOrderEncounterTop => Leaf(EncounterTop, Unconstrained, Writes.Nothing),
        AbilityEffect.ChooseDiscardToShuffle => Leaf(DiscardShuffle, Unconstrained, Writes.DiscardShuffled),
        AbilityEffect.DiscardResourceIcons => Leaf(NoTarget, Unconstrained, Writes.HandDiscard),
        AbilityEffect.DiscardHandCards => Leaf(NoTarget, Unconstrained, Writes.HandDiscard),
        AbilityEffect.DiscardHandWithResource => Leaf(NoTarget, Unconstrained, Writes.HandMatchesDiscarded),
        AbilityEffect.DiscardHandOfKind => Leaf(NoTarget, Unconstrained, Writes.HandMatchesDiscarded),
        AbilityEffect.RecoverDiscardedByResource => Leaf(NoTarget, Unconstrained, Writes.DiscardRecovered),
        AbilityEffect.Spend => Leaf(NoTarget, AbilitySpendOption.CanSpend, Writes.HandDiscard),

        AbilityEffect.CardAction action => Leaf(CardActionTarget(action.Instruction), Unconstrained, CardActionAreas(action.Instruction)),
        AbilityEffect.Fixed instruction => Leaf(FixedTarget(instruction.Instruction), FixedInitiation(instruction.Instruction), FixedAreas(instruction.Instruction)),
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

    private static bool OnlyBeforeTheArrow(AbilityEffect node, AbilityAdmissionScope cast) =>
        throw new RulesNotImplementedException(
            $"'{cast.Source.FaceId}' holds '{node.OperationName()}' as a cost writes it in an effect; it is performed only while paying a cost");

    /// <summary>A row for a record that is judged once per prior candidate.</summary>
    private static AbilityEffectAdmission Leaf(TargetRule target, InitiationRule initiation, AreaRule areas) =>
        new(target, initiation, areas, OwnsCandidates: false);

    /// <summary>A row for a record that reads a changing prior binding itself.</summary>
    private static AbilityEffectAdmission Frame(TargetRule target, InitiationRule initiation, AreaRule areas) =>
        new(target, initiation, areas, OwnsCandidates: true);

    /// <summary>A target rule judged only from whether the effect can apply.</summary>
    internal static TargetLegality ValidWhen(bool canApply) =>
        canApply ? TargetLegality.Valid : TargetLegality.Invalid;
}

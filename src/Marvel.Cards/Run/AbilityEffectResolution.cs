using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityEffectStructure;
using static Marvel.Cards.Run.AbilityInitiation;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityPartialResolution;
using static Marvel.Cards.Run.AbilityProjection;
using static Marvel.Cards.Run.AbilityResolutionAdmission;

namespace Marvel.Cards.Run;

/// <summary>How completely each compiled effect record resolves: not at all, in part or in full.</summary>
/// <remarks>
/// <para>
/// rr:then: "the text preceding the word "then" must be fully true or resolved before the
/// remainder of the effect described after the word "then" can be resolved." rr:otherwise.1.2
/// resolves its text when the preceding effect "cannot at least partially resolve". Every
/// concrete <see cref="AbilityEffect"/> record has exactly one arm in <see cref="For"/>, as it
/// has in <see cref="AbilityEffectAdmission.For"/>, and <c>AbilityEffectResolutionTests</c>
/// holds each record to it. It is its own switch because only dependent text asks.
/// </para>
/// <para>
/// The rules do not define "fully resolve" (ruling:d7c29493c75f9d8a: "We hear your notes about
/// the "Then" entry"), so an arm answers only where a rule or a ruling decides, and every other
/// arm raises by name before the ability is offered: <see cref="Suspends"/> for an effect whose
/// outcome a player's later choice decides, <see cref="Undecided"/> for the rest. An effect on
/// several cards is measured across the cards it can affect (rr:target.4.1: it "does not
/// resolve against any of those game elements that is not a valid target"). Which arms answer
/// is ours.
/// </para>
/// </remarks>
internal static class AbilityEffectResolution
{
    internal delegate AdmissionResolution Rule(AbilityEffect node, AbilityAdmissionScope cast);

    /// <summary>The rule of this effect's record.</summary>
    internal static Rule For(AbilityEffect node) => node switch
    {
        AbilityEffect.Sequence or AbilityEffect.Simultaneous => Combined,
        AbilityEffect.Conditional => TakenBranch,
        AbilityEffect.ForEach => Repeated,
        AbilityEffect.ChangeForm => FormChange,
        AbilityEffect.Flip => AbilityFlips.Resolution,
        AbilityEffect.ReplaceStatus or AbilityEffect.RemoveStatuses => Statuses,
        AbilityEffect.MoveCard or AbilityEffect.PutIntoPlay { AllyUnderYourControl: true } => Cards,
        AbilityCounterEffect.PlaceCounters or AbilityCounterEffect.RemoveCounters or AbilityCounterEffect.MoveCounters => Counters,
        AbilityEffect.ResolveInvocation => Invocation,
        AbilityEffect.Draw => Drawn,
        AbilityEffect.Heal => Healed,
        AbilityEffect.SetHitPoints => AbilityHitPointAssignment.Outcome,
        AbilityEffect.RemoveThreat => ResolutionOfThreat,
        AbilityEffect.MoveThreat => ThreatMoved,
        AbilityEffect.PlaceThreat => ThreatPlaced,
        AbilityEffect.Damage { Taken: true } => AbilityTakenDamage.Resolution,
        // ruling:e4fb5b0b155bb23f tells dealing damage from taking it: damage is dealt to a
        // character that can be dealt it, whether or not a tough status card then prevents it.
        AbilityEffect.Damage { Maximum: null } => WholeWhereItApplies,
        AbilityEffect.GiveStatus => StatusGiven,
        AbilityEffect.CardAction action => CardAction(action.Instruction),
        AbilityEffect.Fixed instruction => Fixed(instruction.Instruction),
        AbilityEffect.ThwartGroup { Selection: AbilityThwartSelection.All } => Undecided,

        AbilityEffect.Choose or AbilityEffect.ChooseCard or AbilityCostEffect.ChooseCards or AbilityCostEffect.SpendChosen or AbilityCostEffect.RemoveChosenCounters or AbilityEffect.IndirectDamage
            or AbilityEffect.ChooseTopForHand or AbilityEffect.InspectEncounterTop
            or AbilityEffect.InspectDiscardOrderEncounterTop or AbilityEffect.DiscardHandCards
            or AbilityEffect.DiscardResourceIcons or AbilityEffect.ChooseStatusRecipients
            or AbilityRecipientEffect.ChooseHealRecipients or AbilityEffect.ChooseCardsToHand
            or AbilityEffect.ChooseDiscardToShuffle or AbilityEffect.ExhaustAnyNumber or AbilityEffect.ThwartGroup
            or AbilityCardPlayEffect.PlayFromHand or AbilityEffect.Spend => Suspends,

        // A group of damage with a maximum, an activation, a window or a lasting effect: no rule
        // or ruling says what resolving one of these in full is.
        AbilityEffect.Damage or AbilityEffect.AttackDamage or AbilityEffect.MoveDamage or AbilityEffect.Dependent or AbilityEffect.EachPlayer
            or AbilityEffect.EachTime or AbilityEffect.AfterActivation or AbilityEffect.DelayedDiscard
            or AbilityEffect.DelayedStun or AbilityEffect.Power or AbilityEffect.ActivateEnemies
            or AbilityEffect.PreventThreat or AbilityEffect.PreventDamage or AbilityEffect.PreventDamageFrom
            or AbilityEffect.PreventDamageWhile or AbilityEnemyDamageEffect.HealOnEnemyDamage
            or AbilityEnemyDamageEffect.IncreaseExcessDamage or AbilityEffect.DealEncounterCard
            or AbilityEffect.DealEncounterCards or AbilityGameAreaEffect.CreateGameArea
            or AbilityEffect.DiscardInvocation or AbilityEffect.ReturnInvocation
            or AbilityActivityEffect.Grant or AbilityActivityEffect.Ignore or AbilityEffect.ModifyPlayedEvent or AbilityEffect.DrawToHandSize
            or AbilityEffect.GainSurge or AbilityRoundEffect.MarkThisRound or AbilityEffect.Generate
            or AbilityEffect.DoubleResourceFor or AbilityPricingEffect.ReduceSelfCostPerControlledTrait
            or AbilityPricingEffect.ReduceSelfCostPerEngagedMinion or AbilityPricingEffect.ReduceUpgradeCostOnThis
            or AbilityPricingEffect.ReduceFirstAllyCost or AbilityPricingEffect.IncreaseNextEventCost
            or AbilityPricingEffect.ReduceNextCardCost or AbilityEffect.AllowPlayBeneath
            or AbilityEffect.AllowPlayFromDiscard or AbilityEffect.Attach or AbilityEffect.ReleaseBeneath
            or AbilityEffect.StoreBeneath or AbilityEffect.InitializeAuxiliaryDeck or AbilityEffect.Shuffle
            or AbilityEffect.GrantTrait or AbilityEffect.GrantField or AbilityEffect.DefineBaseValue
            or AbilityEffect.DefineProfile or AbilityEffect.GrantTraitCharacters
            or AbilityEffect.GrantControlledCharacters or AbilityEffect.EngageTopAsMinion or AbilityEffect.DiscardTop
            or AbilityEffect.DiscardUntil or AbilityEffect.Search or AbilityEffect.RecruitDiscarded or AbilityEffect.PutIntoPlay
            or AbilityEffect.DiscardHandWithResource or AbilityEffect.DiscardHandOfKind
            or AbilityEffect.RecoverDiscardedByResource or AbilityCostEffect.InvocationTop
            or AbilityCostEffect.DiscardUntilMinionEngaged or AbilityCostEffect.DealEncounterToYou
            or AbilityCostEffect.ConsumeCampaignCard => Undecided,
        _ => throw new RulesNotImplementedException(
            $"effect record '{node.GetType().Name}' does not answer how completely it resolves"),
    };

    // Each switch over a closed enum has no discard, so a new member is a CS8509
    // build error. CS8524 (an unnamed numeric value) is waived: no lowering makes one.
#pragma warning disable CS8524
    private static Rule CardAction(AbilityCardInstruction instruction) => instruction switch
    {
        // A card taken from a deck top or at random is not one admission may name; Cards raises for it.
        AbilityCardInstruction.Exhaust or AbilityCardInstruction.Ready or AbilityCardInstruction.Discard
            or AbilityCardInstruction.DeclareDefender or AbilityCardInstruction.Reveal
            or AbilityCardInstruction.MoveActiveCounter => Cards,
        AbilityCardInstruction.ResolveSpecials => Suspends,
        AbilityCardInstruction.DiscardEach or AbilityCardInstruction.GiveAdditionalBoost or AbilityCardInstruction.SoakDamage
            or AbilityCardInstruction.ReplaceThreatWithDamage or AbilityCardInstruction.PreventThreatRemoval
            or AbilityCardInstruction.PreventThwarting or AbilityCardInstruction.PreventReady => Undecided,
    };

    private static Rule Fixed(AbilityFixedInstruction instruction) => instruction switch
    {
        // Each changes the triggering occurrence or it does not.
        AbilityFixedInstruction.CancelOccurrence or AbilityFixedInstruction.ReplaceReady => TriggerChanged,
        AbilityFixedInstruction.CancelBoostAbility => BoostAbilityCancelled,
        AbilityFixedInstruction.CancelBoostIcons => BoostIconsCancelled,
        AbilityFixedInstruction.IncreaseBoostCount or AbilityFixedInstruction.DecreaseBoostCount
            or AbilityFixedInstruction.CountDiscardedInstead => BoostCountChanged,
        AbilityFixedInstruction.PeekAnyDeck or AbilityFixedInstruction.MakeTheCall
            or AbilityFixedInstruction.PlaySharedHeroTraitCard or AbilityFixedInstruction.PlayIgnoringResourceCost => Suspends,
        AbilityFixedInstruction.PlayersWin or AbilityFixedInstruction.CaptureKangStageOneDefeat
            or AbilityFixedInstruction.CaptureKangStageTwoDefeat or AbilityFixedInstruction.CaptureKangLocalCompletion
            or AbilityFixedInstruction.SplitKangStageTwo or AbilityFixedInstruction.RevealKangStageThree
            or AbilityFixedInstruction.PutKangNemesesIntoPlay or AbilityFixedInstruction.AdvanceMainScheme
            or AbilityFixedInstruction.UseAttackForThwart or AbilityFixedInstruction.ReadyUndamagedDefender
            or AbilityFixedInstruction.CancelWhenRevealed or AbilityFixedInstruction.AlsoAttackEachOtherHero
            or AbilityFixedInstruction.MakeAttackIndirect or AbilityFixedInstruction.PreventAttackDamage
            or AbilityFixedInstruction.ReflectAttackDamage or AbilityFixedInstruction.PreventPlayerAttackDamage
            or AbilityFixedInstruction.PlaceAccelerationToken or AbilityFixedInstruction.GenerateTopDiscard
            or AbilityFixedInstruction.RequireAllyDefender or AbilityFixedInstruction.RequireAttackedPlayerAllyDefender
            or AbilityFixedInstruction.GainEnvironmentTraits or AbilityFixedInstruction.BlankTechPlayerCards
            or AbilityFixedInstruction.PreventSideSchemeDeparture
            or AbilityFixedInstruction.StunUndamagedDefendersAttacker => Undecided,
    };
#pragma warning restore CS8524

    /// <summary>An effect whose outcome a player's later choice decides; admission cannot answer before it.</summary>
    internal static AdmissionResolution Suspends(AbilityEffect node, AbilityAdmissionScope cast) =>
        throw new RulesNotImplementedException(
            $"'{cast.Source.FaceId}' uses '{node.OperationName()}' before dependent text and it "
            + "suspends for a player choice");

    /// <summary>An effect no rule or ruling says how to measure.</summary>
    internal static AdmissionResolution Undecided(AbilityEffect node, AbilityAdmissionScope cast) =>
        throw new RulesNotImplementedException(
            $"'{cast.Source.FaceId}' uses '{node.OperationName()}' before dependent text, whose "
            + "none/partial/full resolution is not implemented");

    // Each of these answers for the instructions it knows and leaves the rest undecided.
    private static AdmissionResolution Cards(AbilityEffect node, AbilityAdmissionScope cast) =>
        AbilityCardResolutionAdmission.ResolutionOf(node, cast) ?? Undecided(node, cast);

    private static AdmissionResolution Counters(AbilityEffect node, AbilityAdmissionScope cast) =>
        AbilityCounterTargetAdmission.ResolutionOf(node, cast) ?? Undecided(node, cast);

    private static AdmissionResolution Statuses(AbilityEffect node, AbilityAdmissionScope cast) =>
        AbilityCardStateAdmission.StatusResolutionOf(node, cast) ?? Undecided(node, cast);

    private static AdmissionResolution Invocation(AbilityEffect node, AbilityAdmissionScope cast) =>
        AbilityInvocationPayment.ResolutionOf(node, cast) ?? Undecided(node, cast);

    private static AdmissionResolution Whole(bool resolves) =>
        resolves ? AdmissionResolution.Full : AdmissionResolution.None;

    // An effect with no amount that can fall short: it resolves against each card it can affect.
    private static AdmissionResolution WholeWhereItApplies(AbilityEffect node, AbilityAdmissionScope cast) =>
        Whole(CanPartiallyResolve(node, cast));

    // A status card goes to each card selected that can be given one; a card that cannot leaves
    // the effect resolved in part, which is how the resolution itself counts it.
    private static AdmissionResolution StatusGiven(AbilityEffect node, AbilityAdmissionScope cast) =>
        ResolutionOfAmount(AbilityTargetAdmission.StatusTargets(node, cast).Count,
            Every(((AbilityEffect.GiveStatus)node).Cards, cast).Count);

    private static AdmissionResolution Combined(AbilityEffect node, AbilityAdmissionScope cast) =>
        CombinedOutcomes(OrderedEffects(node).Select(effect => ResolutionOf(effect, cast)));

    private static AdmissionResolution TakenBranch(AbilityEffect node, AbilityAdmissionScope cast) =>
        ConditionalBranch(node, Test(ConditionalOf(node, cast).Test, cast) ? "then" : "else") is { } branch
            ? ResolutionOf(branch, cast) : AdmissionResolution.None;

    // A repeat of none resolves nothing. Each later repetition resolves on the board the
    // earlier ones leave, which is not the board asked about.
    private static AdmissionResolution Repeated(AbilityEffect node, AbilityAdmissionScope cast) =>
        ForEachCount(node, cast) == 0 ? AdmissionResolution.None : Undecided(node, cast);

    private static AdmissionResolution FormChange(AbilityEffect node, AbilityAdmissionScope cast) =>
        Whole(CanChangeForm(FormChangeOf(node, cast), cast));

    private static AdmissionResolution Drawn(AbilityEffect node, AbilityAdmissionScope cast) =>
        CombinedOutcomes(Seats(EffectOf<AbilityEffect.Draw>(node, cast).Players, cast).Select(player =>
            ResolutionOfAmount(
                cast.World.Seats[player].Deck.Cards.Count
                + cast.World.AreaOf(DeckType.DiscardPile, PlayArea.Of(player)).Cards.Count,
                EffectOf<AbilityEffect.Draw>(node, cast).Count)));

    // The damage is read from the board asked about: a payment that projects what its earlier
    // parts leave (rr:cost-arrow-icon) asks about that board, and nothing else projects one.
    private static AdmissionResolution Healed(AbilityEffect node, AbilityAdmissionScope cast) =>
        ResolutionOfAmount(
            Find(EffectOf<AbilityEffect.Heal>(node, cast).Card, cast) is { } healed
                ? cast.Context.Query.Quantities(healed).Damage : 0,
            Amount(EffectOf<AbilityEffect.Heal>(node, cast).Amount, cast));

    private static AdmissionResolution ThreatMoved(AbilityEffect node, AbilityAdmissionScope cast) =>
        AbilityThreatMovementAdmission.Resolution((AbilityEffect.MoveThreat)node, cast);

    private static AdmissionResolution ThreatPlaced(AbilityEffect node, AbilityAdmissionScope cast) =>
        Whole(ThreatHolders(node, cast).Count > 0 && Amount(((AbilityEffect.PlaceThreat)node).Amount, cast) > 0);

    private static AdmissionResolution TriggerChanged(AbilityEffect node, AbilityAdmissionScope cast) =>
        Whole(TriggerChangeResolves(node, cast));

    private static AdmissionResolution BoostAbilityCancelled(AbilityEffect node, AbilityAdmissionScope cast) =>
        Whole(cast.Occurrence.BoostAbility is { } boost && boost.CanCancel(cast.World));

    private static AdmissionResolution BoostIconsCancelled(AbilityEffect node, AbilityAdmissionScope cast) =>
        Whole(cast.Occurrence.BoostIcons is { Remaining: > 0 } icons && icons.IsCurrent(cast.World));

    private static AdmissionResolution BoostCountChanged(AbilityEffect node, AbilityAdmissionScope cast) =>
        Whole(AbilityBoostCountEffects.CanApply(node, cast.Occurrence, cast.World));
}

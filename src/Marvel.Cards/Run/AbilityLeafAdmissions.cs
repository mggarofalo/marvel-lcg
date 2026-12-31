using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityAdmissionMutation;
using static Marvel.Cards.Run.AbilityBindingReachability;
using static Marvel.Cards.Run.AbilityCardActionTargetAdmission;
using static Marvel.Cards.Run.AbilityChoiceAnalysis;
using static Marvel.Cards.Run.AbilityEffectAdmission;
using static Marvel.Cards.Run.AbilityEffectStructure;
using static Marvel.Cards.Run.AbilityEffectTargetAdmission;
using static Marvel.Cards.Run.AbilityInitiation;
using static Marvel.Cards.Run.AbilityInitiationConstraints;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityPlayerSelectorRelations;
using static Marvel.Cards.Run.AbilityPowerProjection;
using static Marvel.Cards.Run.AbilityPowerSuspension;
using static Marvel.Cards.Run.AbilityPowerTargetAdmission;
using static Marvel.Cards.Run.AbilityPowerTrace;
using static Marvel.Cards.Run.AbilityProjection;
using static Marvel.Cards.Run.AbilityRepeatedEffectAnalysis;
using static Marvel.Cards.Run.AbilityResolutionAdmission;
using static Marvel.Cards.Run.AbilityTargetAdmission;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Admission answers for effects on cards, players, resources and lasting permissions.</summary>
internal static class AbilityLeafAdmissions
{
    internal static bool CanResolveInvocation(AbilityEffect node, AbilityAdmissionScope cast) =>
        AbilityInvocationPayment.Top(cast.World, cast.Player) is not null;

    internal static TargetLegality InvocationDiscard(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        InvocationDiscardTargetLegality(cast);

    internal static TargetLegality ActivityGrant(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ValidWhen(AbilityActivityGrants.CanApply(cast.Context, (AbilityActivityEffect.Grant)node));

    internal static TargetLegality PlayedEventModification(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ValidWhen(AbilityPlayedEventModifier.CanModify(EffectOf<AbilityEffect.ModifyPlayedEvent>(node, cast), cast.Context));

    internal static TargetLegality FormChange(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ValidWhen(CanChangeForm(FormChangeOf(node, cast), cast));

    internal static TargetLegality StatusReplacement(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ValidWhen(AbilityStatusReplacement.CanReplace((AbilityEffect.ReplaceStatus)node, cast));

    internal static TargetLegality StatusRemoval(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ValidWhen(AbilityStatusRemoval.Candidates((AbilityEffect.RemoveStatuses)node, cast).Count > 0);

    internal static TargetLegality Drawing(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        DrawTargetLegality((AbilityEffect.Draw)node, cast, bindingMayChange);

    internal static TargetLegality Attachment(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        AbilityAttachmentExecution.Target((AbilityEffect.AttachCards)node, cast);

    internal static TargetLegality BeneathRelease(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        AbilityBeneathAdmission.Target((AbilityEffect.ReleaseBeneath)node, cast);

    internal static TargetLegality BeneathStorage(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        AbilityBeneathAdmission.Target((AbilityEffect.StoreBeneath)node, cast);

    internal static TargetLegality StatusRecipients(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        AbilityStatusRecipients.Target((AbilityEffect.ChooseStatusRecipients)node, cast.Context);

    internal static TargetLegality HealRecipients(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        AbilityHealRecipients.Target((AbilityRecipientEffect.ChooseHealRecipients)node, cast.Context);

    internal static TargetLegality GroupRetrieval(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        AbilityGroupRetrieval.Target((AbilityEffect.ChooseCardsToHand)node, cast.Context);

    internal static TargetLegality TraitGroup(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        TraitGroupTargetLegality((AbilityEffect.GrantTraitCharacters)node, cast);

    internal static TargetLegality DiscardingUntil(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        DiscardUntilTargetLegality(node, cast);

    internal static TargetLegality Searching(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ValidWhen(HasSearchableArea(node, cast));

    internal static TargetLegality AllyEntry(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ValidWhen(AbilityAllyEntry.HasTarget(EffectOf<AbilityEffect.PutIntoPlay>(node, cast), cast));

    // rr:initiating-abilities.step.2: "If the card or ability does not have at least
    // one valid target, it cannot be played or initiated." The discarded cards a
    // required selection names are its targets; an optional one (min 0) has none.
    internal static TargetLegality DiscardShuffle(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        node is AbilityEffect.ChooseDiscardToShuffle { Minimum: > 0 } discard
            ? ValidWhen(AbilityDiscardShuffleDescription.Eligible(cast.World, cast.Player, discard).Count > 0)
            : TargetLegality.None;

    internal static TargetLegality CardAction(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        AbilityCardActionTargetAdmission.Of(node, cast);

    internal static bool ScopedPlay(AbilityEffect node, AbilityAdmissionScope cast) =>
        AbilityScopedPlay.CanInitiate(cast.Context, node);

    internal static TargetLegality EncounterTop(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ValidWhen(EncounterRouting.Deck(cast.World).Cards.Count > 0);

    // rr:target.3: "A target is valid ... if any part of that ability can affect that target", and
    // ruling:5bbba476a198a90c holds abilities, unlike character powers, to changing the game
    // state. A grant for an activity that adds a character's statistic adds nothing when that
    // statistic reads 0 on this board, so it cannot be initiated; a chosen cost is admitted only
    // with a selection under which it can (AbilityExhaustionReceiptAdmission). A character not yet
    // known, as one a cost has still to exhaust, may yet read above 0.
    private static bool AddsSomething(AbilityEffect node, AbilityAdmissionScope cast) =>
        // Taking no consequential damage for a use changes something only where that use would deal some.
        EffectOf<AbilityEffect>(node, cast) is AbilityEffect.GrantField { Field: ConsequentialDamageWaiver.Field } waived
            ? Find(waived.Cards, cast) is not { } spared || ConsequentialDamageWaiver.Changes(cast.World, cast.Context.Query.Occurrence, spared)
        : EffectOf<AbilityEffect>(node, cast) is not AbilityEffect.GrantField
            { Lasts: AbilityGrantPeriod.During or AbilityGrantPeriod.BasicPower, Amount: AbilityNumber.Measure { Field: AbilityStatistic.Characteristic { Base: false } } statistic }
        || Find(statistic.Of, cast) is null
        || cast.Context.Evaluator().Amount(statistic) > 0;

    // A missing dynamic target gets the resolver's specific exception
    // (for example, no activating enemy). When the target exists, the
    // lasting period itself is an initiation constraint.
    internal static bool CanInitiateLastingGrant(AbilityEffect node, AbilityAdmissionScope cast) =>
        AddsSomething(node, cast) &&
        (Find(GrantSelectionOf(node, cast), cast) is not null
            ? LastingPeriodIsOpen(node, cast)
            : !IsPlayerCard(cast)
                && !cast.Reachability.PaymentMayMutate
                && !cast.Reachability.PriorStepMayMutate);
}

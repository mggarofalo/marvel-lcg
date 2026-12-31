using Marvel.Rules.Play;

namespace Marvel.Cards.Dsl;

/// <summary>Which effect records may stand before the arrow.</summary>
/// <remarks>
/// <para>
/// rr:cost-arrow-icon: "This arrow icon is used to separate the cost of an ability from the
/// effect of the ability." The text before the arrow is written with the words of an effect;
/// rr:cost.5 has its parts "paid simultaneously" and rr:cost.10 has them paid in full or not at
/// all, so only a record whose whole outcome the payer can commit to in one decision is a
/// cost. Which records those are is ours: the ones a printed cost has used.
/// </para>
/// <para>
/// Every concrete <see cref="AbilityEffect"/> record has one arm in <see cref="For"/>, as it
/// has in <see cref="AbilitySubjectAreas.Of"/>, and <c>AbilityEffectPaymentTests</c> holds each
/// record to it. The arm is chosen by the record alone; the shapes of a paid record that a
/// payment performs are <see cref="AbilityCostAdapter"/>'s to admit.
/// </para>
/// </remarks>
internal static class AbilityEffectPayment
{
#pragma warning disable CS8524 // No lowering makes an unnamed instruction.
    /// <summary>The position of this effect's record.</summary>
    internal static AbilityPaymentPosition For(AbilityEffect node) => node switch
    {
        AbilityEffect.CardAction action => action.Instruction switch
        {
            // rr:cost-arrow-icon: each part must resolve in full; an exhausted card cannot pay
            // an exhaust (rr:exhausted.2). rr:cost.7: the payer pays with cards they control.
            AbilityCardInstruction.Exhaust or AbilityCardInstruction.Discard => AbilityPaymentPosition.Paid,
            AbilityCardInstruction.Ready or AbilityCardInstruction.Reveal or AbilityCardInstruction.DiscardEach
                or AbilityCardInstruction.AttachTo or AbilityCardInstruction.GiveAdditionalBoost
                or AbilityCardInstruction.SoakDamage or AbilityCardInstruction.ReplaceThreatWithDamage
                or AbilityCardInstruction.ResolveSpecials or AbilityCardInstruction.PreventThreatRemoval
                or AbilityCardInstruction.PreventThwarting or AbilityCardInstruction.PreventReady
                or AbilityCardInstruction.DeclareDefender or AbilityCardInstruction.MoveActiveCounter
                => AbilityPaymentPosition.NotBeforeArrow,
        },
        // rr:cost.11: damage dealt as a cost is paid even if prevented; rr:cost.12: damage taken
        // as a cost is paid only if all of it is taken. rr:cost.3: resources are spent.
        AbilityEffect.MoveCard or AbilityCounterEffect.RemoveCounters or AbilityEffect.Heal or AbilityEffect.Damage
            or AbilityEffect.PlaceThreat or AbilityEffect.DiscardTop or AbilityEffect.Spend or AbilityCostEffect.ChooseCards
            => AbilityPaymentPosition.Paid,

        AbilityEffect.Sequence or AbilityEffect.Simultaneous or AbilityEffect.Conditional or AbilityEffect.Dependent
            or AbilityEffect.EachPlayer or AbilityEffect.ForEach or AbilityEffect.EachTime or AbilityEffect.Choose
            or AbilityEffect.ChooseCard or AbilityEffect.AfterActivation or AbilityEffect.Search
            or AbilityEffect.Fixed or AbilityEffect.DelayedStun or AbilityEffect.DelayedDiscard
            or AbilityEffect.ResolveInvocation or AbilityEffect.DiscardInvocation or AbilityEffect.ReturnInvocation
            or AbilityActivityEffect.Grant or AbilityActivityEffect.Ignore or AbilityEffect.ReleaseBeneath
            or AbilityEffect.ChangeForm or AbilityEffect.Flip or AbilityEffect.AllowPlayBeneath or AbilityEffect.AllowPlayFromDiscard
            or AbilityEffect.Draw or AbilityEffect.DrawToHandSize or AbilityEffect.PreventThreat
            or AbilityEffect.PreventDamage or AbilityEffect.PreventDamageFrom or AbilityEffect.PreventDamageWhile
            or AbilityEffect.ModifyPlayedEvent or AbilityEffect.GainSurge or AbilityEffect.Generate
            or AbilityEffect.DoubleResourceFor or AbilityEffect.Shuffle or AbilityEffect.DefineBaseValue
            or AbilityEffect.DefineProfile or AbilityEffect.GrantTrait or AbilityEffect.GrantField
            or AbilityEffect.GrantTraitCharacters or AbilityEffect.GrantControlledCharacters
            or AbilityEffect.DealEncounterCard or AbilityEffect.DealEncounterCards or AbilityEffect.EngageTopAsMinion
            or AbilityEffect.DiscardUntil or AbilityEffect.RecruitDiscarded or AbilityEffect.ChooseTopForHand
            or AbilityEffect.InspectEncounterTop or AbilityEffect.InspectDiscardOrderEncounterTop
            or AbilityEffect.ChooseDiscardToShuffle or AbilityEffect.DiscardResourceIcons
            or AbilityEffect.DiscardHandCards or AbilityEffect.DiscardHandWithResource
            or AbilityEffect.DiscardHandOfKind or AbilityEffect.RecoverDiscardedByResource
            or AbilityEffect.PutIntoPlay or AbilityEffect.AttachCards or AbilityEffect.StoreBeneath
            or AbilityEffect.InitializeAuxiliaryDeck or AbilityEffect.ChooseCardsToHand
            or AbilityEffect.SetHitPoints or AbilityEffect.AttackDamage or AbilityEffect.MoveDamage
            or AbilityEffect.IndirectDamage or AbilityEffect.ReplaceStatus or AbilityEffect.GiveStatus
            or AbilityEffect.RemoveStatuses or AbilityEffect.ChooseStatusRecipients
            or AbilityRecipientEffect.ChooseHealRecipients or AbilityEffect.RemoveThreat or AbilityEffect.MoveThreat
            or AbilityCounterEffect.PlaceCounters or AbilityCounterEffect.MoveCounters
            or AbilityEffect.ExhaustAnyNumber or AbilityEffect.Power or AbilityEffect.ThwartGroup
            or AbilityEffect.ActivateEnemies or AbilityGameAreaEffect.CreateGameArea
            or AbilityEnemyDamageEffect or AbilityCardPlayEffect or AbilityRoundEffect or AbilityPricingEffect
            => AbilityPaymentPosition.NotBeforeArrow,

        _ => throw new RulesNotImplementedException(
            $"effect record '{node.GetType().Name}' does not say whether it may stand before the arrow"),
    };
#pragma warning restore CS8524
}

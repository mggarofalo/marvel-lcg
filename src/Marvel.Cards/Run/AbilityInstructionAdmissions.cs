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

/// <summary>Admission answers for the records that carry a closed instruction.</summary>
/// <remarks>
/// Each switch over an instruction has no discard, so a new instruction is a
/// CS8509 build error until it answers. CS8524 (an unnamed numeric value) is
/// waived: lowering makes only named instructions.
/// </remarks>
internal static class AbilityInstructionAdmissions
{
#pragma warning disable CS8524
    internal static AbilityEffectAdmission.TargetRule CardActionTarget(AbilityCardInstruction instruction) =>
        instruction switch
        {
            AbilityCardInstruction.Exhaust => AbilityLeafAdmissions.CardAction,
            AbilityCardInstruction.Ready => AbilityLeafAdmissions.CardAction,
            AbilityCardInstruction.MoveActiveCounter => AbilityLeafAdmissions.CardAction,
            AbilityCardInstruction.Discard => AbilityLeafAdmissions.CardAction,
            AbilityCardInstruction.Reveal => AbilityLeafAdmissions.CardAction,
            AbilityCardInstruction.AttachTo => AbilityLeafAdmissions.CardAction,
            AbilityCardInstruction.DeclareDefender => AbilityLeafAdmissions.CardAction,
            AbilityCardInstruction.DiscardEach => AbilityLeafAdmissions.CardAction,
            AbilityCardInstruction.GiveAdditionalBoost => NoTarget,
            AbilityCardInstruction.SoakDamage => NoTarget,
            AbilityCardInstruction.ReplaceThreatWithDamage => NoTarget,
            AbilityCardInstruction.ResolveSpecials => NoTarget,
            AbilityCardInstruction.PreventThreatRemoval => NoTarget,
            AbilityCardInstruction.PreventThwarting => NoTarget,
            AbilityCardInstruction.PreventReady => NoTarget,
        };

    internal static AbilityEffectAdmission.TargetRule FixedTarget(AbilityFixedInstruction instruction) =>
        instruction switch
        {
            AbilityFixedInstruction.UseAttackForThwart => (_, cast, _) =>
                ValidWhen(ThwartStatSubstitution.CanUseAttack(cast.World, cast.Occurrence)),
            AbilityFixedInstruction.ReadyUndamagedDefender => UndamagedDefender,
            AbilityFixedInstruction.StunUndamagedDefendersAttacker => UndamagedDefender,
            AbilityFixedInstruction.ReflectAttackDamage => (_, cast, _) =>
                ValidWhen(PlayerAttackReflection.CanInstall(cast.World, cast.Occurrence, cast.Source)),
            AbilityFixedInstruction.PreventPlayerAttackDamage => (_, cast, _) =>
                ValidWhen(PlayerAttackPrevention.CanInstall(cast.World, cast.Occurrence,
                    AbilityCardQueries.Named(AbilityCardBinding.TriggerTarget, cast.Context.Query))),
            AbilityFixedInstruction.PreventAttackDamage => (_, cast, _) =>
                ValidWhen(cast.World.Attack is { PreventAllDamage: false }),
            // rr:target.3.4: "at least one of those effects must be able to
            // affect the target." Deferring resolution retains the bound target.
            AbilityFixedInstruction.CancelBoostAbility => (_, cast, _) =>
                ValidWhen(cast.Occurrence.BoostAbility is { } boost && boost.CanCancel(cast.World)),
            AbilityFixedInstruction.CancelBoostIcons => (_, cast, _) =>
                ValidWhen(cast.Occurrence.BoostIcons is { Remaining: > 0 } icons && icons.IsCurrent(cast.World)),
            AbilityFixedInstruction.IncreaseBoostCount => BoostCount,
            AbilityFixedInstruction.DecreaseBoostCount => BoostCount,
            AbilityFixedInstruction.CountDiscardedInstead => BoostCount,
            AbilityFixedInstruction.PeekAnyDeck => (_, cast, _) => ValidWhen(AbilityDeckPeek.Decks(cast.World).Count > 0),
            AbilityFixedInstruction.PlayersWin => NoTarget,
            AbilityFixedInstruction.CaptureKangStageTwoDefeat => NoTarget,
            AbilityFixedInstruction.CaptureKangLocalCompletion => NoTarget,
            AbilityFixedInstruction.CaptureKangStageOneDefeat => NoTarget,
            AbilityFixedInstruction.SplitKangStageTwo => NoTarget,
            AbilityFixedInstruction.RevealKangStageThree => NoTarget,
            AbilityFixedInstruction.PutKangNemesesIntoPlay => NoTarget,
            AbilityFixedInstruction.AdvanceMainScheme => NoTarget,
            AbilityFixedInstruction.CancelOccurrence => NoTarget,
            AbilityFixedInstruction.ReplaceReady => NoTarget,
            AbilityFixedInstruction.CancelWhenRevealed => NoTarget,
            AbilityFixedInstruction.AlsoAttackEachOtherHero => NoTarget,
            AbilityFixedInstruction.MakeAttackIndirect => NoTarget,
            AbilityFixedInstruction.PlaceAccelerationToken => NoTarget,
            AbilityFixedInstruction.GenerateTopDiscard => NoTarget,
            AbilityFixedInstruction.MakeTheCall => NoTarget,
            AbilityFixedInstruction.PlaySharedHeroTraitCard => NoTarget,
            AbilityFixedInstruction.PlayIgnoringResourceCost => NoTarget,
            AbilityFixedInstruction.DiscardOtherEnvironments => NoTarget,
            AbilityFixedInstruction.BlankTechPlayerCards => NoTarget,
            AbilityFixedInstruction.GainEnvironmentTraits => NoTarget,
            AbilityFixedInstruction.PreventSideSchemeDeparture => NoTarget,
            AbilityFixedInstruction.RequireAllyDefender => NoTarget,
            AbilityFixedInstruction.RequireAttackedPlayerAllyDefender => NoTarget,
        };

    internal static AbilityEffectAdmission.InitiationRule FixedInitiation(AbilityFixedInstruction instruction) =>
        instruction switch
        {
            AbilityFixedInstruction.PlaySharedHeroTraitCard => AbilityLeafAdmissions.ScopedPlay,
            AbilityFixedInstruction.PlayIgnoringResourceCost => AbilityLeafAdmissions.ScopedPlay,
            AbilityFixedInstruction.UseAttackForThwart => Unconstrained,
            AbilityFixedInstruction.ReadyUndamagedDefender => Unconstrained,
            AbilityFixedInstruction.StunUndamagedDefendersAttacker => Unconstrained,
            AbilityFixedInstruction.ReflectAttackDamage => Unconstrained,
            AbilityFixedInstruction.PreventPlayerAttackDamage => Unconstrained,
            AbilityFixedInstruction.PreventAttackDamage => Unconstrained,
            AbilityFixedInstruction.CancelBoostAbility => Unconstrained,
            AbilityFixedInstruction.CancelBoostIcons => Unconstrained,
            AbilityFixedInstruction.IncreaseBoostCount => Unconstrained,
            AbilityFixedInstruction.DecreaseBoostCount => Unconstrained,
            AbilityFixedInstruction.CountDiscardedInstead => Unconstrained,
            AbilityFixedInstruction.PeekAnyDeck => Unconstrained,
            AbilityFixedInstruction.PlayersWin => Unconstrained,
            AbilityFixedInstruction.CaptureKangStageTwoDefeat => Unconstrained,
            AbilityFixedInstruction.CaptureKangLocalCompletion => Unconstrained,
            AbilityFixedInstruction.CaptureKangStageOneDefeat => Unconstrained,
            AbilityFixedInstruction.SplitKangStageTwo => Unconstrained,
            AbilityFixedInstruction.RevealKangStageThree => Unconstrained,
            AbilityFixedInstruction.PutKangNemesesIntoPlay => Unconstrained,
            AbilityFixedInstruction.AdvanceMainScheme => Unconstrained,
            AbilityFixedInstruction.CancelOccurrence => Unconstrained,
            AbilityFixedInstruction.ReplaceReady => Unconstrained,
            AbilityFixedInstruction.CancelWhenRevealed => Unconstrained,
            AbilityFixedInstruction.AlsoAttackEachOtherHero => Unconstrained,
            AbilityFixedInstruction.MakeAttackIndirect => Unconstrained,
            AbilityFixedInstruction.PlaceAccelerationToken => Unconstrained,
            AbilityFixedInstruction.GenerateTopDiscard => Unconstrained,
            AbilityFixedInstruction.MakeTheCall => Unconstrained,
            AbilityFixedInstruction.DiscardOtherEnvironments => Unconstrained,
            AbilityFixedInstruction.BlankTechPlayerCards => Unconstrained,
            AbilityFixedInstruction.GainEnvironmentTraits => Unconstrained,
            AbilityFixedInstruction.PreventSideSchemeDeparture => Unconstrained,
            AbilityFixedInstruction.RequireAllyDefender => Unconstrained,
            AbilityFixedInstruction.RequireAttackedPlayerAllyDefender => Unconstrained,
        };
#pragma warning restore CS8524

    private static TargetLegality UndamagedDefender(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ValidWhen(UndamagedDefenseReady.CanInstall(cast.World, cast.Occurrence, cast.Player));

    private static TargetLegality BoostCount(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ValidWhen(AbilityBoostCountEffects.CanApply(node, cast.Occurrence, cast.World));
}

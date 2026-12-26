using Marvel.Cards.Dsl;
using Writes = Marvel.Cards.Run.AbilityAreaWrites;

namespace Marvel.Cards.Run;

/// <summary>The areas each card and fixed instruction may write.</summary>
/// <remarks>
/// Every named instruction has an arm, so adding one is a CS8509 build error until it
/// answers. CS8524 (an unnamed numeric value) is waived: lowering makes only named
/// instructions.
/// </remarks>
internal static class AbilityInstructionAreas
{
#pragma warning disable CS8524
    internal static AbilityEffectAdmission.AreaRule CardActionAreas(AbilityCardInstruction instruction) =>
        instruction switch
        {
            AbilityCardInstruction.Exhaust => Writes.Nothing,
            AbilityCardInstruction.Ready => Writes.Nothing,
            AbilityCardInstruction.Discard => Writes.Discarded,
            AbilityCardInstruction.DiscardEach => Writes.EachDiscarded,
            AbilityCardInstruction.Reveal => Writes.Revealed,
            AbilityCardInstruction.AttachTo => Writes.Nothing,
            AbilityCardInstruction.GiveAdditionalBoost => Writes.Nothing,
            AbilityCardInstruction.SoakDamage => Writes.Nothing,
            AbilityCardInstruction.ReplaceThreatWithDamage => Writes.Nothing,
            AbilityCardInstruction.ResolveSpecials => Writes.Nothing,
            AbilityCardInstruction.PreventThreatRemoval => Writes.Nothing,
            AbilityCardInstruction.PreventThwarting => Writes.Nothing,
            AbilityCardInstruction.PreventReady => Writes.Nothing,
            AbilityCardInstruction.DeclareDefender => Writes.Nothing,
            AbilityCardInstruction.MoveActiveCounter => Writes.ActiveCounterMoved,
        };

    internal static AbilityEffectAdmission.AreaRule FixedAreas(AbilityFixedInstruction instruction) =>
        instruction switch
        {
            AbilityFixedInstruction.PlayersWin => Writes.Nothing,
            AbilityFixedInstruction.CaptureKangStageOneDefeat => Writes.Nothing,
            AbilityFixedInstruction.CaptureKangStageTwoDefeat => Writes.Nothing,
            AbilityFixedInstruction.CaptureKangLocalCompletion => Writes.Nothing,
            AbilityFixedInstruction.SplitKangStageTwo => Writes.Nothing,
            AbilityFixedInstruction.RevealKangStageThree => Writes.Nothing,
            AbilityFixedInstruction.PutKangNemesesIntoPlay => Writes.Nothing,
            AbilityFixedInstruction.AdvanceMainScheme => Writes.Nothing,
            AbilityFixedInstruction.UseAttackForThwart => Writes.Nothing,
            AbilityFixedInstruction.ReadyUndamagedDefender => Writes.Nothing,
            AbilityFixedInstruction.CancelOccurrence => Writes.Nothing,
            AbilityFixedInstruction.ReplaceReady => Writes.Nothing,
            AbilityFixedInstruction.CancelBoostIcons => Writes.Nothing,
            AbilityFixedInstruction.CancelBoostAbility => Writes.Nothing,
            AbilityFixedInstruction.IncreaseBoostCount => Writes.Nothing,
            AbilityFixedInstruction.DecreaseBoostCount => Writes.Nothing,
            AbilityFixedInstruction.CountDiscardedInstead => Writes.Nothing,
            AbilityFixedInstruction.CancelWhenRevealed => Writes.Nothing,
            AbilityFixedInstruction.AlsoAttackEachOtherHero => Writes.Nothing,
            AbilityFixedInstruction.MakeAttackIndirect => Writes.Nothing,
            AbilityFixedInstruction.PreventAttackDamage => Writes.Nothing,
            AbilityFixedInstruction.ReflectAttackDamage => Writes.Nothing,
            AbilityFixedInstruction.PreventPlayerAttackDamage => Writes.Nothing,
            AbilityFixedInstruction.PlaceAccelerationToken => Writes.Nothing,
            AbilityFixedInstruction.GenerateTopDiscard => Writes.Nothing,
            AbilityFixedInstruction.MakeTheCall => Writes.Nothing,
            AbilityFixedInstruction.PlaySharedHeroTraitCard => Writes.Nothing,
            AbilityFixedInstruction.PlayIgnoringResourceCost => Writes.Nothing,
            AbilityFixedInstruction.RequireAllyDefender => Writes.Nothing,
            AbilityFixedInstruction.RequireAttackedPlayerAllyDefender => Writes.Nothing,
            AbilityFixedInstruction.GainEnvironmentTraits => Writes.Nothing,
            AbilityFixedInstruction.BlankTechPlayerCards => Writes.Nothing,
            AbilityFixedInstruction.PreventSideSchemeDeparture => Writes.Nothing,
            AbilityFixedInstruction.DiscardOtherEnvironments => Writes.Nothing,
            AbilityFixedInstruction.PeekAnyDeck => Writes.Nothing,
            AbilityFixedInstruction.StunUndamagedDefendersAttacker => Writes.Nothing,
        };
#pragma warning restore CS8524
}

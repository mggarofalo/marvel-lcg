using Marvel.Cards.Dsl;
using Writes = Marvel.Cards.Run.AbilityAreaWrites;

namespace Marvel.Cards.Run;

/// <summary>The areas each card and fixed instruction may write.</summary>
/// <remarks>
/// An instruction answers <see cref="AbilityAreaWrites.Nothing"/> only when its execution moves no
/// card between areas: it cancels, prevents, requires, counts, installs a constant or a window
/// effect, or records state. One that plays a card, resolves a procedure or changes an attack or a
/// thwart in progress answers <see cref="AbilityAreaWrites.Anything"/>: what then moves depends on
/// card text or an outcome that is not known before it resolves.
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
            AbilityCardInstruction.AttachTo => Writes.AttachedSource,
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
            AbilityFixedInstruction.CaptureKangStageTwoDefeat => Writes.Anything,
            AbilityFixedInstruction.CaptureKangLocalCompletion => Writes.Anything,
            AbilityFixedInstruction.SplitKangStageTwo => Writes.Anything,
            AbilityFixedInstruction.RevealKangStageThree => Writes.Anything,
            AbilityFixedInstruction.PutKangNemesesIntoPlay => Writes.Anything,
            AbilityFixedInstruction.AdvanceMainScheme => Writes.Anything,
            AbilityFixedInstruction.UseAttackForThwart => Writes.Anything,
            AbilityFixedInstruction.ReadyUndamagedDefender => Writes.Nothing,
            AbilityFixedInstruction.CancelOccurrence => Writes.Nothing,
            AbilityFixedInstruction.ReplaceReady => Writes.Nothing,
            AbilityFixedInstruction.CancelBoostIcons => Writes.Nothing,
            AbilityFixedInstruction.CancelBoostAbility => Writes.Nothing,
            AbilityFixedInstruction.IncreaseBoostCount => Writes.Anything,
            AbilityFixedInstruction.DecreaseBoostCount => Writes.Nothing,
            AbilityFixedInstruction.CountDiscardedInstead => Writes.Anything,
            AbilityFixedInstruction.CancelWhenRevealed => Writes.Nothing,
            AbilityFixedInstruction.AlsoAttackEachOtherHero => Writes.Anything,
            AbilityFixedInstruction.MakeAttackIndirect => Writes.Anything,
            AbilityFixedInstruction.PreventAttackDamage => Writes.Nothing,
            AbilityFixedInstruction.ReflectAttackDamage => Writes.Anything,
            AbilityFixedInstruction.PreventPlayerAttackDamage => Writes.Nothing,
            AbilityFixedInstruction.PlaceAccelerationToken => Writes.Nothing,
            AbilityFixedInstruction.GenerateTopDiscard => Writes.Nothing,
            AbilityFixedInstruction.MakeTheCall => Writes.Anything,
            AbilityFixedInstruction.PlaySharedHeroTraitCard => Writes.Anything,
            AbilityFixedInstruction.PlayIgnoringResourceCost => Writes.Anything,
            AbilityFixedInstruction.RequireAllyDefender => Writes.Nothing,
            AbilityFixedInstruction.RequireAttackedPlayerAllyDefender => Writes.Nothing,
            AbilityFixedInstruction.GainEnvironmentTraits => Writes.Nothing,
            AbilityFixedInstruction.BlankTechPlayerCards => Writes.Nothing,
            AbilityFixedInstruction.PreventSideSchemeDeparture => Writes.Nothing,
            AbilityFixedInstruction.DiscardOtherEnvironments => Writes.EnvironmentsDiscarded,
            AbilityFixedInstruction.PeekAnyDeck => Writes.Nothing,
            AbilityFixedInstruction.StunUndamagedDefendersAttacker => Writes.Nothing,
        };
#pragma warning restore CS8524
}

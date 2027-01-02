using static Marvel.Cards.Run.AbilityCardStateAdmission;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityChoiceAnalysis;
using static Marvel.Cards.Run.AbilityPowerProjection;
using static Marvel.Cards.Run.AbilityPowerTrace;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityProjection;
using static Marvel.Cards.Run.AbilityRepeatedEffectAnalysis;
using static Marvel.Cards.Run.AbilityResolutionAdmission;
using static Marvel.Cards.Run.AbilityInitiation;
using static Marvel.Cards.Run.AbilityEffectStructure;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

using static Marvel.Cards.Run.AbilityAdmissionResolutionPreflight;
namespace Marvel.Cards.Run;

/// <summary>Whether an effect, resolved now, can change the current state.</summary>
/// <remarks>
/// rr:target.3: "A target is valid for an ability or game function if any part of that ability
/// can affect that target." This asks whether any part can; how completely an effect resolves
/// is <see cref="AbilityResolutionAdmission.ResolutionOf(AbilityEffect, AbilityAdmissionScope)"/>.
/// </remarks>
internal static class AbilityPartialResolution
{
    internal static bool CanPartiallyResolve(
        AbilityEffect node, AbilityAdmissionContext context) =>
        CanPartiallyResolve(node, new AbilityAdmissionScope(context));

    /// <summary>Whether a player-card option can change the current state.</summary>
    internal static bool CanPartiallyResolve(AbilityEffect node, AbilityAdmissionScope cast)
    {
        return StructuralPartialResolution(node, cast)
            ?? CardStatePartialResolution(node, cast)
            ?? DamagePartialResolution(node, cast)
            ?? OtherPartialResolution(node, cast);
    }

    private static bool? StructuralPartialResolution(
        AbilityEffect node, AbilityAdmissionScope cast) => node.OperationName() switch
        {
            "seq" or "and" => !OrderedEffects(node).Any()
                || OrderedEffects(node).Any(step => CanPartiallyResolve(step, cast)),
            "if" => ConditionalBranch(node, Test(ConditionalOf(node, cast).Test, cast) ? "then" : "else")
                is { } branch && CanPartiallyResolve(branch, cast),
            // Activation windows determine completion at runtime. Initiation asks whether
            // the activation itself can affect the game; it does not predict that receipt.
            "then" when EffectBody(node) is AbilityEffect.ActivateEnemies { Dynamic: false } =>
                CanPartiallyResolve(EffectBody(node), cast),
            "then" => ResolutionOf(EffectBody(node), cast)
                is not AdmissionResolution.None,
            "otherwise" when EffectBody(node) is AbilityEffect.ActivateEnemies { Dynamic: false } =>
                CanPartiallyResolve(EffectBody(node), cast) || CanPartiallyResolve(EffectFollowing(node), cast),
            "otherwise" => ResolutionOf(EffectBody(node), cast) switch
            {
                AdmissionResolution.None => CanPartiallyResolve(
                    EffectFollowing(node), cast),
                _ => true,
            },
            "defense" => CanPartiallyResolve(EffectBody(node), cast),
            "forEach" => ForEachCount(node, cast) > 0
                && CanPartiallyResolve(EffectBody(node), cast),
            "choose" => ((AbilityEffect.Choose)node).Options.Any(option => OptionIsLegal(option, cast)),
            "chooseCard" => LegalCardChoices(node, cast).Count > 0,
            "changeForm" => CanChangeForm(FormChangeOf(node, cast), cast),
            _ => null,
        };

    private static bool? DamagePartialResolution(
        AbilityEffect node, AbilityAdmissionScope cast) => node.OperationName() switch
        {
            "indirectDamage" => HasPartialResolutionTargets(node, cast)
                && AbilityEventModifiers.DamageAmount(cast.World, cast.Source,
                    Amount(EffectOf<AbilityEffect.IndirectDamage>(node, cast).Amount, cast)) > 0,
            "dealDamage" when node is AbilityEffect.Damage { Maximum: not null } group =>
                AbilityDamageRecipients.Candidates(group, cast.Context).Count > 0,
            "dealDamage" when node is AbilityEffect.Damage { Taken: true } taken => AbilityTakenDamage.CanBeTaken(taken, cast),
            "dealDamage" => HasPartialResolutionTargets(node, cast)
                && Amount(EffectOf<AbilityEffect.Damage>(node, cast).Amount, cast) > 0,
            "dealAttackDamage" => HasPartialResolutionTargets(node, cast)
                && Amount(EffectOf<AbilityEffect.AttackDamage>(node, cast).Amount, cast) > 0,
            "placeThreat" => HasPartialResolutionTargets(node, cast)
                && Amount(EffectOf<AbilityEffect.PlaceThreat>(node, cast).Amount, cast) > 0,
            "moveThreat" => AbilityThreatMovementAdmission.CanMove((AbilityEffect.MoveThreat)node, cast),
            "removeThreat" => CanRemoveThreat(node, cast),
            "gainSurge" => EffectOf<AbilityEffect.GainSurge>(node, cast).Instances > 0,
            "markThisRound" => true,
            "draw" => CanDraw(node, cast),
            "drawToHandSize" => EffectOf<AbilityEffect.DrawToHandSize>(node, cast) is var handSize
                && (handSize.Printed ? CanDrawToPrintedHandSize(node, cast)
                    : cast.World.Seats[Seat(handSize.Player, cast)].Hand.Cards.Count
                    < PhaseEnd.HandSize(
                        cast.World, cast.World.Seats[Seat(handSize.Player, cast)], cast.World.Facts)),
            "engageTopAsMinion" => CanEngageTopAsMinion(node, cast),
            "placeAccelerationToken" => HasPartialResolutionTargets(node, cast),
            _ => null,
        };

    private static bool OtherPartialResolution(
        AbilityEffect node, AbilityAdmissionScope cast) => node.OperationName() switch
        {
            _ when AbilityScopedPlay.IsScopedPlay(node) => AbilityScopedPlay.CanInitiate(cast.Context, node),
            // rr:choose-option.2.1: a player may not choose "a cost the player cannot pay".
            "spend" => AbilitySpendOption.CanSpend(node, cast),
            "inspectDiscardOrderEncounterTop" => EncounterRouting.Deck(cast.World).Cards.Count > 0,
            "cancelOccurrence" or "replaceReady" => TriggerChangeResolves(node, cast),
            "cancelBoostAbility" => cast.Occurrence.BoostAbility is { } boost && boost.CanCancel(cast.World),
            "cancelBoostIcons" => cast.Occurrence.BoostIcons is { Remaining: > 0 } icons && icons.IsCurrent(cast.World),
            "increaseBoostCount" or "decreaseBoostCount" or "countDiscardedInstead" =>
                AbilityBoostCountEffects.CanApply(node, cast.Occurrence, cast.World),
            "inspectEncounterTop" => AbilityEncounterInspection.Cards(cast.World,
                (AbilityEffect.InspectEncounterTop)node).Count > 0,
            "peekTop" => AbilityDeckPeek.Decks(cast.World).Count > 0,
            "preventThreat" => cast.Occurrence.Threat is { Remaining: > 0 }
                && Amount(EffectOf<AbilityEffect.PreventThreat>(node, cast).Amount, cast) > 0,
            "reflectAttackDamage" => PlayerAttackReflection.CanInstall(cast.World, cast.Occurrence, cast.Source),
            "preventPlayerAttackDamage" => PlayerAttackPrevention.CanInstall(cast.World, cast.Occurrence,
                AbilityCardQueries.Named(AbilityCardBinding.TriggerTarget, cast.Context.Query)),
            "useAttackForThwart" => ThwartStatSubstitution.CanUseAttack(cast.World, cast.Occurrence),
            "preventAttackDamage" => cast.World.Attack is { PreventAllDamage: false },
            "requireAttackedPlayerAllyDefender" => cast.World.Attack is not null
                && cast.World.Activation is { Attacking: true, Id: >= 0 },
            "replaceThreatWithDamage" => cast.Occurrence.Threat is { Remaining: > 0 },
            "increaseNextEventCost" => NextEventCost.CanRegister(cast.World, cast.Source, cast.Context.Query.Player),
            "grantCharactersControlledBy" or "grantCharactersWithTrait" or "reduceNextCardCost"
                or "healEachTimeYouDamageAnEnemy" => true,
            "increaseExcessDamage" => AbilityExcessDamageIncrease.HasExcess(cast.World, cast.Occurrence),

            // Target availability is the only state-dependent precondition
            // these currently expressible effects carry. Their own resolver
            // performs any further rule-specific work.
            "chooseStatusRecipients" => AbilityStatusRecipients.Candidates((AbilityEffect.ChooseStatusRecipients)node, cast.Context).Count > 0,
            "chooseHealRecipients" => AbilityHealRecipients.Candidates((AbilityRecipientEffect.ChooseHealRecipients)node, cast.Context).Count > 0,
            "generate" or "soakDamage" or "preventDamage" or "cancelWhenRevealed"
                or "dealEncounterCards" or "dealEncounterCard" or "createGameArea"
                or "reveal"
                or "moveCard" or "discardUntil" or "recoverDiscardedByResource" or "recruitDiscarded"
                or "search" or "giveStatus" or "declareDefender"
                or "attach"
                or "grantUntil" or "delayUntil" or "discard" or "enemyAttacks"
                or "enemySchemes" or "enemyActivates" or "putIntoPlay" or "shuffle" =>
                    HasPartialResolutionTargets(node, cast),
            _ => throw new RulesNotImplementedException(
                $"'{cast.Source.FaceId}' uses '{node.OperationName()}' in an option whose partial "
                + "resolution is not implemented"),
        };
}

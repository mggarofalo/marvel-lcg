using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityRepeatedStatusTrace;
using static Marvel.Cards.Run.AbilityTargetAdmission;

namespace Marvel.Cards.Run;

/// <summary>Public target availability for leaf instructions before their rule-specific resolution.</summary>
internal static class AbilityLeafTargetAvailability
{
    /// <summary>Target existence for leaf options without a dedicated partial-resolution check.</summary>
    internal static bool HasTargets(AbilityEffect node, AbilityAdmissionScope cast) => node.OperationName() switch
    {
        "cancelBoostAbility" => cast.Occurrence.BoostAbility is { } boost && boost.CanCancel(cast.World),
        "cancelBoostIcons" => cast.Occurrence.BoostIcons is { Remaining: > 0 } icons && icons.IsCurrent(cast.World),
        "increaseBoostCount" or "decreaseBoostCount" or "countDiscardedInstead" =>
            AbilityBoostCountEffects.CanApply(node, cast.Occurrence, cast.World),
        "boostBasicUse" => BasicUseAllyReceipt.CanApply((AbilityEffect.BoostBasicUse)node, cast.Context),
        "grantDuring" => AbilityActivityGrants.CanApply(cast.Context, (AbilityActivityEffect.Grant)node),
        "modifyPlayedEvent" => AbilityPlayedEventModifier.CanModify(EffectOf<AbilityEffect.ModifyPlayedEvent>(node, cast), cast.Context),
        _ when AbilityTakenCards.Takes(node) => AbilityTakenCardsAdmission.HasCards(node, cast),
        "reveal" =>
            Every(EffectOf<AbilityEffect.CardAction>(node, cast).Selection, cast).Count > 0,
        "moveCard" => AbilityCardMovementAdmission.HasEffect((AbilityEffect.MoveCard)node, cast),
        "soakDamage" or "discard" =>
            Find(EffectOf<AbilityEffect.CardAction>(node, cast).Selection, cast) is not null,
        // rr:attach-to: the host is another card.
        "attachTo" => Find(EffectOf<AbilityEffect.CardAction>(node, cast).Selection, cast) is { } host
            && host.ObjectId != cast.Source.ObjectId,
        "giveStatus" => StatusTargets(node, cast).Count > 0,
        "declareDefender" => Find(EffectOf<AbilityEffect.CardAction>(node, cast).Selection, cast) is { } declared
            && Attack.CanDeclareByAbility(
                cast.World, cast.World.Facts, declared,
                ReplaceableDefenseDefender(cast)),
        "grantUntil" => Find(GrantSelectionOf(node, cast), cast) is not null,
        "dealEncounterCard" => Find(EffectOf<AbilityEffect.DealEncounterCard>(node, cast).Card, cast) is not null,
        "createGameArea" => Find(EffectOf<AbilityGameAreaEffect.CreateGameArea>(node, cast).Scheme, cast) is not null,
        "indirectDamage" => AbilityEventModifiers.DamageAmount(cast.World, cast.Source,
            Amount(EffectOf<AbilityEffect.IndirectDamage>(node, cast).Amount, cast)) <= 0
            || Assignable(DamageSelectionOf(node, cast), cast).Count > 0,
        "dealDamage" or "dealAttackDamage" => DamageTargets(DamageSelectionOf(node, cast), cast).Count > 0,
        "placeThreat" => ThreatHolders(node, cast).Count > 0,
        "placeAccelerationToken" => cast.World.TheCardIn(DeckType.MainSchemesArea) is not null,
        "enemyAttacks" or "enemySchemes" => Every(ActivationOf(node, cast).Enemies, cast).Count > 0,
        "putIntoPlay" => AbilityAllyEntry.HasTarget(EffectOf<AbilityEffect.PutIntoPlay>(node, cast), cast),
        "search" => HasSearchableArea(node, cast),
        // Admission uses only the public deck count, never the hidden matching cards.
        "discardUntil" => node is not AbilityEffect.DiscardUntil { From: AbilitySearchArea.YourDeck } discard
            || cast.World.Seats[Seat(discard.Player, cast)].Deck.Cards.Count > 0,

        // The delayed effect's game element comes from its future occurrence;
        // rr:target.5 requires no target at initiation.
        "playersWin" => !cast.World.IsOver,
        "captureKangStageOneDefeat" => true,
        "captureKangStageTwoDefeat" => true,
        "captureKangLocalCompletion" => true,
        "splitKangStageTwo" => true,
        "revealKangStageThree" or "putKangNemesesIntoPlay" => true,
        "delayUntil" => true,
        "generate" or "preventDamage" or "cancelWhenRevealed" or "cancelOccurrence" or "replaceReady"
            or "dealEncounterCards"
            or "recoverDiscardedByResource" or "recruitDiscarded" or "shuffle" => true,
        _ => throw new RulesNotImplementedException(
            $"'{cast.Source.FaceId}' uses '{node.OperationName()}' in an option whose target "
            + "legality is not implemented"),
    };

}

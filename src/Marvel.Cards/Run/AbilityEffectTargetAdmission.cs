using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityCardActionTargetAdmission;
using static Marvel.Cards.Run.AbilityChoiceAnalysis;
using static Marvel.Cards.Run.AbilityPowerProjection;
using static Marvel.Cards.Run.AbilityPowerTrace;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityProjection;
using static Marvel.Cards.Run.AbilityRepeatedEffectAnalysis;
using static Marvel.Cards.Run.AbilityResolutionAdmission;
using static Marvel.Cards.Run.AbilityInitiation;
using static Marvel.Cards.Run.AbilityEffectStructure;
using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using static Marvel.Cards.Run.AbilityAdmissionMutation;
using static Marvel.Cards.Run.AbilityBindingReachability;
using static Marvel.Cards.Run.AbilityInitiationConstraints;
using static Marvel.Cards.Run.AbilityTargetAdmission;

using static Marvel.Cards.Run.AbilityPartialResolution;
namespace Marvel.Cards.Run;

using static Marvel.Cards.Run.AbilityPowerTargetAdmission;

/// <summary>Classifies the targets affected by each compiled effect shape.</summary>
internal static class AbilityEffectTargetAdmission
{
    internal static TargetLegality DamageAndThreatTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast) =>
        node.OperationName() switch
        {
            "moveThreat" => AbilityThreatMovementAdmission.CanMove((AbilityEffect.MoveThreat)node, cast)
                ? TargetLegality.Valid : TargetLegality.Invalid,
            "moveDamage" or "moveAttackDamage" => MoveDamageTargetLegality((AbilityEffect.MoveDamage)node, cast),
            "dealEncounterCard" => Find(EffectOf<AbilityEffect.DealEncounterCard>(node, cast).Card, cast) is null
                ? TargetLegality.Invalid : TargetLegality.Valid,
            "createGameArea" => Find(EffectOf<AbilityGameAreaEffect.CreateGameArea>(node, cast).Scheme, cast) is null
                ? TargetLegality.Invalid : TargetLegality.Valid,
            "heal" => AbilityFutureResultAdmission.HealCanProduce(EffectOf<AbilityEffect.Heal>(node, cast), cast)
                    ? TargetLegality.Valid : TargetLegality.Invalid,
            "setHitPoints" => AbilityHitPointAssignment.TargetLegalityOf(node, cast),
            "dealDamage" when node is AbilityEffect.Damage { Maximum: not null } group =>
                AbilityDamageRecipients.Candidates(group, cast.Context).Count > 0
                    ? TargetLegality.Valid : TargetLegality.Invalid,
            "dealDamage" or "dealAttackDamage" =>
                AbilityFutureReceiptAdmission.MayHavePositiveAmount(DamageAmountOf(node, cast), cast)
                    ? CardsLegality(AttackReach(DamageTargets(DamageSelectionOf(node, cast), cast), cast))
                    : TargetLegality.Invalid,
            "indirectDamage" => (AbilityFutureReceiptAdmission.MayHavePositiveAmount(
                EffectOf<AbilityEffect.IndirectDamage>(node, cast).Amount, cast)
                || AbilityEventModifiers.DamageAmount(cast.World, cast.Source,
                    Amount(EffectOf<AbilityEffect.IndirectDamage>(node, cast).Amount, cast)) > 0)
                    ? CardsLegality(Assignable(DamageSelectionOf(node, cast), cast))
                    : TargetLegality.Invalid,
            // rr:threat: "Threat tokens are used to track the amount of threat on
            // scheme cards." Placement puts threat only on a scheme in play.
            "placeThreat" => Amount(EffectOf<AbilityEffect.PlaceThreat>(node, cast).Amount, cast) <= 0
                ? TargetLegality.Invalid
                : CardsLegality(ThreatHolders(node, cast)),
            "removeThreat" => RemoveThreatTargetLegality(node, cast),
            _ => throw new InvalidOperationException("Unknown damage or threat target operation"),
        };

    internal static TargetLegality InvocationDiscardTargetLegality(AbilityAdmissionScope cast) =>
        cast.Player >= 0 && cast.Player < cast.World.Seats.Count
            && cast.World.Seats[cast.Player].InvocationDeck?.CanDiscardTop(cast.Source) == true
                ? TargetLegality.Valid : TargetLegality.Invalid;

    internal static TargetLegality DiscardUntilTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast)
    {
        if (node is not AbilityEffect.DiscardUntil { From: AbilitySearchArea.YourDeck })
            return TargetLegality.None;
        return HasPartialResolutionTargets(node, cast) ? TargetLegality.Valid : TargetLegality.Invalid;
    }

    internal static TargetLegality TraitGroupTargetLegality(
        AbilityEffect.GrantTraitCharacters grant, AbilityAdmissionScope cast) =>
        AbilityTraitGroupExecution.HasRecipients(grant, cast.World)
            ? TargetLegality.Valid : TargetLegality.None;

    internal static TargetLegality DrawTargetLegality(
        AbilityEffect.Draw draw, AbilityAdmissionScope cast, bool bindingMayChange)
    {
        bool variablePlayer = BindingCanChange(draw.Players);
        if (cast.Chosen is null && bindingMayChange && variablePlayer)
            return CanInitiateDraw(draw, cast) ? TargetLegality.Valid : TargetLegality.Invalid;
        if (variablePlayer && (cast.PlayerSelection ?? cast.Chosen) is { Owner: < 0 })
            return TargetLegality.Invalid;
        return AbilityRepeatedStatusTrace.CanDraw(draw, cast) ? TargetLegality.Valid : TargetLegality.Invalid;
    }

    // Damage in an attack's effect is that attack's damage, and reaches only the enemies the
    // attack may (AbilityAttackRecipients.Reaches).
    private static IReadOnlyList<Card> AttackReach(IReadOnlyList<Card> targets, AbilityAdmissionScope cast) =>
        cast.Context.Power != BasicPowers.AttackVerb ? targets
            : [.. targets.Where(target => AbilityAttackRecipients.Reaches(
                cast.World, cast.Context.Program, cast.Context.Query, cast.Context.PowerOccurrence, target, begun: false))];

    internal static TargetLegality RemoveThreatTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast) =>
        Every(ThreatSelectionOf(node, cast), cast).Any(scheme =>
            scheme.Tokens.GetValueOrDefault("k_threat") > 0
            && AbilityEventModifiers.ThreatRemovalAmount(EffectOf<AbilityEffect.RemoveThreat>(node, cast), cast.World, cast.Source, Amount(EffectOf<AbilityEffect.RemoveThreat>(node, cast).Amount, cast)) > 0
            && CanRemoveThreatFrom(node, cast, scheme))
            ? TargetLegality.Valid : TargetLegality.Invalid;

    internal static TargetLegality MoveDamageTargetLegality(
        AbilityEffect.MoveDamage move, AbilityAdmissionScope cast)
    {
        // rr:target.3: a target is valid only if the ability can affect it.
        // rr:move.2: without a valid source or destination, no move can be made.
        var from = Find(move.From, cast);
        var to = Find(move.To, cast);
        return from is { Damage: > 0 } && to is not null && from != to
            && Amount(move.Amount, cast) > 0
            && AbilityProgramQueries.CanTakeDamage(cast.World, cast.Context.Program, to, cast.Source)
                ? TargetLegality.Valid : TargetLegality.Invalid;
    }
    internal static TargetLegality ThreatPreventionTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast) =>
        // rr:target.3: "if any part of that ability can affect that target".
        // rr:prevent.2 reduces the assignment before placement; zero remaining
        // threat cannot be affected by this prevention effect.
        CanPartiallyResolve(node, cast) ? TargetLegality.Valid : TargetLegality.Invalid;

}

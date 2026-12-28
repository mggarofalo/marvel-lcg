using static Marvel.Cards.Run.AbilityEffectTargetAdmission;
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

namespace Marvel.Cards.Run;

internal static class AbilityTargetAdmission
{
    /// <summary>Whether a tree has no current target, an invalid one, or a valid one.</summary>
    /// <remarks>
    /// <c>rr:target.2</c> asks only for “at least one valid target,” and
    /// <c>rr:target.3.4</c> says one effect on that target is enough. Keeping
    /// <see cref="TargetLegality.None"/> separate from
    /// <see cref="TargetLegality.Invalid"/> prevents an
    /// untargeted sibling from manufacturing a target while still allowing a
    /// valid sibling to make a multi-effect ability initiable.
    /// </remarks>
    internal static TargetLegality TargetLegalityOf(
        AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange = false)
    {
        var admission = AbilityEffectAdmission.For(node);
        if (cast.Chosen is null
            && cast.Reachability.PriorBindingCandidates.Count > 0
            && BindingCanChange(node)
            && !admission.OwnsCandidates)
        {
            return CandidateTargetLegality(node, cast);
        }
        return admission.Target(node, cast, bindingMayChange);
    }

    internal static TargetLegality CandidateTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast)
    {
        if (cast.Reachability.PriorBindingMayBeEmpty)
        {
            return TargetLegality.Invalid;
        }
        var prior = cast.CaptureChosen();
        var priorSelection = cast.CapturePlayerSelection();
        try
        {
            var outcomes = new List<TargetLegality>();
            foreach (var candidate in cast.Reachability.PriorBindingCandidates)
            {
                cast.ChooseSelection(candidate);
                outcomes.Add(TargetLegalityOf(node, cast));
            }
            if (outcomes.Contains(TargetLegality.Invalid))
            {
                return TargetLegality.Invalid;
            }
            if (outcomes.Count > 0 && outcomes.TrueForAll(outcome => outcome == TargetLegality.Inert))
            {
                return TargetLegality.Inert;
            }
            return outcomes.Count > 0
                ? TargetLegality.Valid
                : TargetLegality.None;
        }
        finally
        {
            cast.RestoreChosen(prior);
            cast.RestorePlayerSelection(priorSelection);
        }
    }

    internal static TargetLegality ChosenPlayerTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast)
    {
        var scope = cast.Reachability.PriorBindingCandidates.Count == 0
            ? cast.ForReachability(cast.Reachability with
            {
                PriorBindingCandidates = EachPlayerEffects.Players(cast.World, cast.Source).Select(player =>
                    cast.World.Seats[player].IdentityCard).ToImmutableList(),
            })
            : cast;
        return CandidateTargetLegality(node, scope);
    }

    internal static TargetLegality SequenceTargetLegality(
        AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        OrderedTargetLegality([.. OrderedEffects(node)], cast, bindingMayChange);

    /// <summary>The legality of steps that resolve in order, each admitted after those before it.</summary>
    internal static TargetLegality OrderedTargetLegality(
        List<AbilityEffect> children, AbilityAdmissionScope cast, bool bindingMayChange)
    {
        var found = new List<TargetLegality>();
        bool binding = bindingMayChange;
        var before = cast.Reachability;
        var priorSteps = before.PriorSteps.ToList();
        var candidates = new BindingCandidateState(
            before.PriorBindingCandidates,
            before.PriorBindingMayBeEmpty
                || before.PriorBindingCandidates.Count == 0 && cast.Chosen is null);
        for (int index = 0; index < children.Count; index++)
        {
            var child = children[index];
            var scope = cast.ForReachability(before with
            {
                PriorSteps = priorSteps.ToImmutableList(),
                PriorBindingCandidates = candidates.Cards.ToImmutableList(),
                PriorBindingMayBeEmpty = candidates.MayBeEmpty,
            });
            found.Add(TargetLegalityOf(child, scope, binding));
            binding = BindingMayChangeAfter(child, scope, binding);
            candidates = child.OperationName() == "choose" && index + 1 < children.Count
                ? ChoiceBindingCandidatesAfter(
                    child, scope, candidates,
                    children.Skip(index + 1).ToList())
                : BindingCandidatesAfter(child, scope, candidates);
            binding |= candidates.Cards.Count > 0
                || ContainsNode(child, "chooseCard", scope);
            priorSteps.Add(child);
        }
        return CombineTargetLegality(found);
    }

    internal static TargetLegality CombineTargetLegality(
        IEnumerable<TargetLegality> children)
    {
        var found = children.ToList();
        if (found.Contains(TargetLegality.Valid))
        {
            return TargetLegality.Valid;
        }
        if (found.Contains(TargetLegality.Invalid))
        {
            return TargetLegality.Invalid;
        }
        // An effect that applies without a target is enough to initiate beside inert ones;
        // only effects that are all inert leave the whole inert.
        return found.Count > 0 && found.TrueForAll(legality => legality == TargetLegality.Inert)
            ? TargetLegality.Inert
            : TargetLegality.None;
    }

    internal static IReadOnlyList<Card> StatusTargets(AbilityEffect node, AbilityAdmissionScope cast)
    {
        var instruction = EffectOf<AbilityEffect.GiveStatus>(node, cast);
        string status = instruction.Status;
        return [.. Every(instruction.Cards, cast).Where(card =>
            DeckTypes.IsInPlay(card.Area.Type)
                && CardKinds.IsCharacter(EffectiveCards.Kind(card, cast.World.Facts))
                && Statuses.Count(cast.World, card, status)
                < Statuses.Limit(cast.World, cast.World.Facts, card, status))];
    }

    internal enum TargetLegality
    {
        None,
        Invalid,
        Valid,

        /// <summary>The effect asks for no target and is known to change nothing.</summary>
        Inert,
    }

    /// <summary>Whether an ability whose effects answer this may be initiated.</summary>
    /// <remarks>
    /// <c>rr:target.2</c> refuses an ability that needs a target and has no valid one.
    /// ruling:342e7b62e13a6806 refuses one known to do nothing: "you cannot trigger an
    /// ability that has no effect (assuming you know it will have no effect)", and
    /// ruling:e015aa6cd98e8ef2 says such an ability "will have no effect, and therefore
    /// cannot be initiated". Both were asked of an ability whose cost could be paid, and
    /// <c>rr:target.3.3</c> leaves the cost out: "The cost of an ability or game function
    /// is not considered when determining if that ability or game function can affect a target."
    /// </remarks>
    internal static bool Initiates(TargetLegality legality) =>
        legality is TargetLegality.Valid or TargetLegality.None;

    internal static bool CanInitiateChoice(AbilityEffect node, AbilityAdmissionScope cast)
    {
        var options = ((AbilityEffect.Choose)node).Options.ToList();
        foreach (var option in options)
        {
            _ = CanInitiate(option, cast);
        }

        return options.Any(option => OptionIsLegal(option, cast));
    }

    internal static bool CanInitiateForEach(AbilityEffect node, AbilityAdmissionScope cast)
    {
        bool stateMayChange = cast.Reachability.PaymentMayMutate || cast.Reachability.PriorStepMayMutate;
        if (stateMayChange && AmountMayChange(ForEachOf(node, cast).Count, cast))
        {
            throw new RulesNotImplementedException(
                $"'{cast.Source.FaceId}' reaches a for-each count after state may change");
        }
        long count = ForEachCount(node, cast);
        if (count == 0)
        {
            return true;
        }

        var effect = EffectBody(node);
        if (!Choices(effect).Any())
        {
            if (effect.OperationName() == "dealDamage")
                return CanInitiateUnchosenDamage(effect, cast, stateMayChange);
            if (effect.OperationName() == "removeThreat")
                return CanInitiateUnchosenThreatRemoval(effect, cast, stateMayChange);
            if (ContainsForEachTarget(effect))
            {
                throw new RulesNotImplementedException(
                    $"'{cast.Source.FaceId}' has a targeted for-each effect without choose "
                    + "whose one target cannot be persisted");
            }
        }
        return CanInitiate(effect, cast);
    }

    private static bool CanInitiateUnchosenDamage(
        AbilityEffect effect, AbilityAdmissionScope cast, bool stateMayChange)
    {
        if (DamageTargets(DamageSelectionOf(effect, cast), cast).Count != 1) return false;
        EnsureStableForEachTarget(
            ((AbilityEffect.Damage)effect).Cards, AbilityCardQuery.Villain,
            cast, stateMayChange);
        return CanInitiate(effect, cast);
    }

    private static bool CanInitiateUnchosenThreatRemoval(
        AbilityEffect effect, AbilityAdmissionScope cast, bool stateMayChange)
    {
        var selection = ((AbilityEffect.RemoveThreat)effect).Schemes;
        if (Every(selection, cast).Count != 1) return false;
        EnsureStableForEachTarget(
            selection, AbilityCardQuery.MainScheme, cast, stateMayChange);
        return CanInitiate(effect, cast);
    }

    private static void EnsureStableForEachTarget(
        AbilityCardSelection selection, AbilityCardQuery stableQuery,
        AbilityAdmissionScope cast, bool stateMayChange)
    {
        if (!stateMayChange || StableForEachTarget(selection, stableQuery)) return;
        throw new RulesNotImplementedException(
            $"'{cast.Source.FaceId}' reaches an unbound targeted for-each effect "
            + "after state may change");
    }

    internal static bool CanInitiateEachTime(AbilityEffect node, AbilityAdmissionScope cast)
    {
        var preceding = EachTimePreceding(node, cast);
        var authoredCount = preceding.Count;
        if ((cast.Reachability.PaymentMayMutate || cast.Reachability.PriorStepMayMutate)
            && AmountMayChange(authoredCount, cast))
        {
            throw new RulesNotImplementedException(
                $"'{cast.Source.FaceId}' reaches an each-time count after state may change");
        }
        long requested = Amount(authoredCount, cast);
        if (requested < 0)
        {
            throw new AbilityException("'eachTime' needs a non-negative discard count");
        }
        return true;
    }

}

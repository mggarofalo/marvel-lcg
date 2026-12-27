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
using static Marvel.Cards.Run.AbilitySequenceAdmission;
namespace Marvel.Cards.Run;

internal static class AbilityAdmission
{
    internal enum AdmissionResolution
    {
        None,
        Partial,
        Full,
    }

    internal static bool TargetsAreValid(
        AbilityEffect effect, AbilityAdmissionContext context) =>
        TargetLegalityOf(effect, new AbilityAdmissionScope(context, []))
            != TargetLegality.Invalid;

    internal static bool IsOptionLegal(
        AbilityEffect option, AbilityAdmissionContext context)
    {
        var scope = new AbilityAdmissionScope(context, []);
        return OptionIsLegal(option, scope);
    }

    internal static List<Card> LegalCardChoices(
        AbilityEffect choice, AbilityAdmissionContext context) =>
        LegalCardChoices(choice, new AbilityAdmissionScope(context, []));

    internal static bool OptionIsLegal(
        AbilityEffect option, AbilityAdmissionScope scope)
    {
        // Ruling 5a46f4ebeb92ff9d: options chosen together are chosen before any
        // resolves, and each needs a valid target of its own on the current board.
        if (option is AbilityEffect.Sequence { EverySentenceTargeted: true } sentences)
            return sentences.Effects.All(sentence => OptionIsLegal(sentence, scope));
        bool canInitiate = CanInitiate(option, scope);
        return canInitiate
            && TargetLegalityOf(option, scope) != TargetLegality.Invalid
            && (!IsPlayerCard(scope) || CanPartiallyResolve(option, scope));
    }

    /// <summary>Whether a choice selects among this resolution's uncounted discards.</summary>
    internal static bool IsDiscardReceiptChoice(AbilityCardSelection from) =>
        from is AbilityCardSelection.Query { Kind: AbilityCardQuery.UncountedDiscarded };

    internal static List<Card> LegalCardChoices(
        AbilityEffect choice, AbilityAdmissionScope scope)
    {
        var legal = new List<Card>();
        var chooseCard = EffectOf<AbilityEffect.ChooseCard>(choice, scope);
        var from = chooseCard.From;
        // Engine choice: each card discarded this way is resolved in the order the
        // player chooses (ruling a5028ed150b39433), even when its own effect can
        // change nothing; that effect then resolves as much as it can.
        if (IsDiscardReceiptChoice(from))
            return [.. Every(from, scope)];
        // An open area is read as the ability's earlier steps leave it (rr:discard-pile.2).
        var candidates = from is AbilityCardSelection.Filtered { Filter: { OutOfPlay: true, ReadsHiddenArea: false } filter }
            ? AbilityOpenAreaProjection.AfterPriorSteps(filter, scope.Context) : Every(from, scope);
        foreach (var card in candidates)
        {
            var candidate = scope.ForReachability(scope.Reachability);
            candidate.Answer(chooseCard, card);
            if (AbilityConditionalCardChoice.HasEffect(EffectBody(choice), candidate)
                && AbilityIndependentStatusChoice.HasLegalOption(EffectBody(choice), candidate)
                && TargetLegalityOf(EffectBody(choice), candidate) != TargetLegality.Invalid)
            {
                legal.Add(card);
            }
        }
        return legal;
    }

    internal static bool IsContinuationAdmissible(
        AbilityEffect effect, AbilityAdmissionContext context) =>
        CanInitiateSequence(effect, new AbilityAdmissionScope(context, []))
        && TargetLegalityOf(effect, new AbilityAdmissionScope(context, []))
            != TargetLegality.Invalid;

    internal static BindingCandidateState BindingCandidates(
        AbilityEffect effect, AbilityAdmissionContext context,
        BindingCandidateState before) =>
        BindingCandidatesAfter(effect, new AbilityAdmissionScope(context, []), before);

    internal static long ForEachCount(AbilityEffect effect, AbilityAdmissionContext context) =>
        AbilityEffectAdmissionConstraints.ForEachCount(
            effect, new AbilityAdmissionScope(context, []));
    internal static bool CanDraw(AbilityEffect effect, AbilityAdmissionContext context) =>
        AbilityRepeatedStatusTrace.CanDraw(
            effect, new AbilityAdmissionScope(context, []));
    internal static bool LastingPeriodIsOpen(string until, AbilityAdmissionContext context) =>
        AbilityEffectAdmissionConstraints.LastingPeriodIsOpen(
            until, new AbilityAdmissionScope(context, []));
    internal static void PreflightContinuationBoundaries(
        AbilityEffect effect, AbilityAdmissionContext context) =>
        AbilityBindingReachability.PreflightContinuationBoundaries(
            effect, new AbilityAdmissionScope(context, []));
    internal static bool PriorStepCanChange(
        AbilityCondition condition, AbilityAdmissionContext context) =>
        AbilityAdmissionMutation.PriorStepCanChange(
            condition, new AbilityAdmissionScope(context, []));

    internal static IEnumerable<AbilityEffect> PowerEffects(AbilityEffect effect, string power) =>
        PowerNodes(effect, power);

    internal sealed class AbilityAdmissionScope(
        AbilityAdmissionContext context, HashSet<AbilityEffect> evidence)
    {
        internal AbilityAdmissionContext Context { get; private set; } = context;
        internal World World => Context.World;
        internal Card Source => Context.Source;
        internal Occurrence Occurrence => Context.Expressions.Occurrence;
        internal int Player => Context.Expressions.Player;
        internal Card? Chosen => Context.Query.Chosen;
        internal Card? PlayerSelection => Context.Query.PlayerSelection;
        internal AbilityReachabilityContext Reachability => Context.Reachability;
        internal bool HasContinuation => Context.HasContinuation;
        internal long PowerAmount => Context.Expressions.PowerAmount;
        internal string? Power => Context.Power;

        internal AbilityAdmissionScope AfterBoostCancellation(AbilityEffect effect) =>
            effect is AbilityEffect.Fixed { Instruction: AbilityFixedInstruction.CancelBoostIcons }
                ? new(Context with { Expressions = Context.Expressions with
                    { Results = Context.Expressions.Results.SetItem("cancelledBoostIcons", Occurrence.BoostIcons?.Remaining ?? 0) } }, evidence)
                : this;

        internal AbilityAdmissionScope ForReachability(AbilityReachabilityContext reachability) =>
            new(Context.WithReachability(reachability), evidence);

        internal void SetContinuation(bool value) =>
            Context = Context.WithContinuation(value);

        internal AbilityCardReference? CaptureChosen() => Context.Query.ChosenBinding;
        internal AbilityCardReference? CapturePlayerSelection() =>
            Context.Query.PlayerSelectionBinding;

        internal void RestoreChosen(AbilityCardReference? binding) =>
            Context = Context.WithQuery(Context.Query with { ChosenBinding = binding });

        internal void RestorePlayerSelection(AbilityCardReference? binding) =>
            Context = Context.WithQuery(Context.Query with { PlayerSelectionBinding = binding });

        internal void Choose(Card? card) => Context = Context.WithChosen(card);
        internal void ChooseSelection(Card? card) => Context = Context.WithSelection(card);

        /// <summary>Binds a candidate answer of <paramref name="choice"/>, under its name too when it has one.</summary>
        internal void Answer(AbilityEffect choice, Card? card)
        {
            Context = choice is AbilityEffect.ChooseCard named ? Context.WithAnswer(named, card) : Context.WithSelection(card);
        }

        internal AbilityNamedCards CaptureNames() => Context.Query.Names;
        internal void RestoreNames(AbilityNamedCards names) =>
            Context = Context.WithQuery(Context.Query with { Names = names });
        internal void RestorePlayer(int player) => Context = Context.WithPlayer(player);
        internal void ValidateCrisisIgnoringThwart(AbilityEffect node) => evidence.Add(node);

        internal AbilityAdmissionScope ForConstant(Card source)
        {
            var bindings = new AbilityQueryContext(
                World, source, new Occurrence(0, []),
                AbilityCardQueries.ControllerOf(World, source), source.Incarnation,
                null, null, null, []);
            var expressions = new AbilityExpressionContext(
                bindings, ImmutableDictionary<string, long>.Empty, [],
                string.Empty, -1, false, null);
            return new AbilityAdmissionScope(
                new AbilityAdmissionContext(
                    Context.Program, Context.ResourceAbilities,
                    expressions, Reachability, Power), evidence);
        }
    }

    internal static bool HasPartialResolutionTargets(AbilityEffect node, AbilityAdmissionScope cast) =>
        AbilityLeafTargetAvailability.HasTargets(node, cast);

    /// <summary>Whether every choice required to initiate this effect has an answer.</summary>
    internal static bool CanInitiate(AbilityEffect node, AbilityAdmissionScope cast)
    {
        AbilityFormDestinationResolver.RequireStandalone(node);
        // The declared target is judged before the body: a power that may not target it is not
        // initiated (rr:target.2), so nothing inside it is reached and nothing there is traced.
        if (node is AbilityEffect.Power power && AbilityPowerTargetAdmission.DeclaredTargetIsIllegal(power, cast)) return false;
        if (HasNestedEachPlayer(
            node, cast, bindingMayChange: cast.Reachability.PriorBindingMayChange))
        {
            throw new RulesNotImplementedException(
                $"'{cast.Source.FaceId}' nests one each-player frame inside another, "
                + "which is not implemented");
        }
        if (ContainsUnsupportedPower(
            node, cast, bindingMayChange: cast.Reachability.PriorBindingMayChange))
        {
            throw new RulesNotImplementedException(
                $"'{cast.Source.FaceId}' suspends inside a labelled power, "
                + "which is not implemented");
        }
        return AbilityEffectAdmission.For(node).Initiation(node, cast);
    }
}

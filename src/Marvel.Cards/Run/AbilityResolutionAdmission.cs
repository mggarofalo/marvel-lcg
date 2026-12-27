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
using static Marvel.Cards.Run.AbilityPartialResolution;
namespace Marvel.Cards.Run;

internal static class AbilityResolutionAdmission
{
    internal static AdmissionResolution ResolutionOf(
        AbilityEffect node, AbilityAdmissionContext context) =>
        ResolutionOf(node, new AbilityAdmissionScope(context, []));

    internal static void PreflightAnsweredOutcome(
        AbilityEffect node, AbilityAdmissionContext context) =>
        PreflightAnsweredOutcome(node, new AbilityAdmissionScope(context, []));

    internal static void PreflightResolutionBranches(
        AbilityEffect node, AbilityAdmissionContext context,
        bool allBranches = false) =>
        AbilityAdmissionResolutionPreflight.PreflightResolutionBranches(
            node, new AbilityAdmissionScope(context, []), allBranches);

    internal static bool ContainsNode(
        AbilityEffect node, string kind, AbilityAdmissionContext context) =>
        AbilityAdmissionResolutionPreflight.ContainsNode(
            node, kind, new AbilityAdmissionScope(context, []));

    internal static bool HasNestedEachPlayer(
        AbilityEffect node, AbilityAdmissionContext context, bool inside = false,
        bool stateMayChange = false, bool bindingMayChange = false,
        AbilityEffect? repeatedEffect = null) =>
        AbilityAdmissionResolutionPreflight.HasNestedEachPlayer(
            node, new AbilityAdmissionScope(context, []), inside,
            stateMayChange, bindingMayChange, repeatedEffect);


    /// <summary>How completely one effect can resolve on the current board.</summary>
    /// <remarks>
    /// <para>
    /// This is the distinction the printed dependency words need:
    /// <c>rr:then</c> requires <see cref="AdmissionResolution.Full"/>, while
    /// <c>rr:otherwise.1.2</c> permits its branch only for
    /// <see cref="AdmissionResolution.None"/>. A partial effect takes neither.
    /// </para>
    /// <para>
    /// It is deliberately a closed vocabulary: <see cref="AbilityEffectResolution"/>
    /// holds one arm per effect record. A record whose outcome no rule decides
    /// raises before the preceding effect mutates the board; guessing “full”
    /// would silently resolve dependent text that should not happen.
    /// </para>
    /// </remarks>
    internal static AdmissionResolution ResolutionOf(AbilityEffect node, AbilityAdmissionScope cast) =>
        AbilityEffectResolution.For(node)(node, cast);

    // Both instructions change the triggering occurrence: one cancels it, the
    // other replaces one card's imminent ready in it.
    internal static bool TriggerChangeResolves(AbilityEffect node, AbilityAdmissionScope cast) =>
        node.OperationName() == "replaceReady"
            ? AbilityReadyReplacement.CanReplace(cast.World, cast.Occurrence, cast.Source)
            : AbilityOccurrenceCancellation.CanResolve(cast.World, cast.Occurrence);

    internal static AdmissionResolution CombinedOutcomes(
        IEnumerable<AdmissionResolution> values)
    {
        var outcomes = values.ToList();
        if (outcomes.Count == 0 || outcomes.All(outcome => outcome == AdmissionResolution.None))
        {
            return AdmissionResolution.None;
        }

        return outcomes.All(outcome => outcome == AdmissionResolution.Full)
            ? AdmissionResolution.Full
            : AdmissionResolution.Partial;
    }

    internal static AdmissionResolution ResolutionOfCards(
        IReadOnlyList<Card> cards, Func<Card, bool> affected)
    {
        // `rr:target.4.1`: a multi-target effect does not resolve against
        // invalid elements. Completeness is therefore measured across the
        // targets the effect can affect, not every element named by "each".
        return cards.Any(affected)
            ? AdmissionResolution.Full
            : AdmissionResolution.None;
    }

    internal static AdmissionResolution ResolutionOfAmount(long available, long wanted)
    {
        if (available <= 0 || wanted <= 0)
        {
            return AdmissionResolution.None;
        }

        return available >= wanted
            ? AdmissionResolution.Full
            : AdmissionResolution.Partial;
    }

    internal static AdmissionResolution ResolutionOfThreat(AbilityEffect node, AbilityAdmissionScope cast)
    {
        var schemes = Every(ThreatSelectionOf(node, cast), cast);
        long wanted = AbilityEventModifiers.ThreatRemovalAmount(EffectOf<AbilityEffect.RemoveThreat>(node, cast), cast.World, cast.Source, Amount(EffectOf<AbilityEffect.RemoveThreat>(node, cast).Amount, cast));
        if (schemes.Count == 0 || wanted <= 0)
        {
            return AdmissionResolution.None;
        }

        var valid = schemes.Where(scheme =>
            scheme.Tokens.GetValueOrDefault("k_threat") > 0
            && CanRemoveThreatFrom(node, cast, scheme));
        return CombinedOutcomes(valid.Select(scheme => ResolutionOfAmount(
            scheme.Tokens.GetValueOrDefault("k_threat"), wanted)));
    }

    internal static void PreflightAnsweredOutcome(AbilityEffect node, AbilityAdmissionScope cast) =>
        AbilityCompletionSupport.Validate(node, cast.Source.FaceId);
}

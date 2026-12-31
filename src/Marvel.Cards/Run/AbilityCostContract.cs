using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityResolutionAdmission;
using static Marvel.Cards.Run.AbilityTargetAdmission;

namespace Marvel.Cards.Run;

/// <summary>Whether a part of a cost can be paid, answered from its effect record's own contract.</summary>
/// <remarks>
/// rr:cost-arrow-icon and rr:cost.10: a cost is paid in full or not at all. So a paid part can
/// be paid exactly when its effect record can be initiated and resolves in full: the record's
/// arms in <see cref="AbilityEffectAdmission"/> and <see cref="AbilityEffectResolution"/> answer.
/// A choice made while paying can be paid when enough of its candidates can each pay its
/// part (rr:cost.9: at least one). This is computed beside
/// <c>AbilityPaymentRules.Payable</c> and compared with it by
/// <see cref="AbilityCostDifferential"/>; no game path reads it.
/// </remarks>
internal static class AbilityCostContract
{
    /// <summary>Whether the part can be paid on the board as it stands.</summary>
    internal static bool Payable(AbilityEffect part, AbilityAdmissionContext context) => part switch
    {
        AbilityCostEffect.ChooseCards choice => Chosen(choice, context),
        _ => NamesOneCard(part, context) && ResolvesInFull(part, context),
    };

    // A cost that names a card by its title names one card: with two of them under the payer's
    // control the cost does not say which, and choosing is not what it asks. Ours, as the
    // payment has it.
    private static bool NamesOneCard(AbilityEffect part, AbilityAdmissionContext context) =>
        (part switch
        {
            AbilityEffect.CardAction action => action.Selection,
            AbilityEffect.MoveCard move => move.Cards,
            _ => null,
        }) is not AbilityCardSelection.Filtered { Filter.SelectsTitleYouControl: true } titled
        || Every(titled, new AbilityAdmissionScope(context)).Count == 1;

    /// <summary>Whether the part can be paid on the board a payment projects.</summary>
    internal static bool Payable(AbilityEffect part, AbilityAdmissionContext context, AbilityQueryProjection projection) =>
        Payable(part, context.WithQuery(context.Query with { Projection = projection }));

    /// <summary>The admission context of a cost asked about before the ability is initiated.</summary>
    internal static AbilityAdmissionContext Context(
        World world, Card card, int player, AbilityProgram program, IResourceCardAbilities resources)
    {
        var occurrence = new Occurrence(0, [Steps.TurnAction], Subject: card.ObjectId, Player: player);
        var query = new AbilityQueryContext(world, card, occurrence, player, card.Incarnation, null, null, null, []);
        return new AbilityAdmissionContext(program, resources,
            new AbilityExpressionContext(query, ImmutableDictionary<string, long>.Empty, [], string.Empty, -1, false, null),
            new AbilityReachabilityContext(), Power: null);
    }

    private static bool ResolvesInFull(AbilityEffect part, AbilityAdmissionContext context)
    {
        var scope = new AbilityAdmissionScope(context);
        return TargetLegalityOf(part, scope) != TargetLegality.Invalid && CanInitiate(part, scope)
            && ResolutionOf(part, scope) == AdmissionResolution.Full;
    }

    // The card being played or used is not one of the cards its own cost chooses among; the
    // engine chooses that, as the payment does.
    private static bool Chosen(AbilityCostEffect.ChooseCards choice, AbilityAdmissionContext context)
    {
        var candidates = Every(choice.From, new AbilityAdmissionScope(context))
            .Where(card => card != context.Query.Source).ToArray();
        int payable = choice.Effect is { } paid
            ? candidates.Count(card => ResolvesInFull(paid, context.WithSelection(card))) : candidates.Length;
        return payable >= AbilityCostSelection.Range(choice.Count, int.MaxValue).Min;
    }
}

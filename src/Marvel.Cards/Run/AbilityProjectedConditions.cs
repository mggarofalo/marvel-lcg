using Marvel.Cards.Dsl;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityProjectedStateQueries;

namespace Marvel.Cards.Run;

// Evaluates conditions whose inputs are represented by an area projection.
internal static class AbilityProjectedConditions
{
    /// <summary>The test's answer on the projected board, or null where the projection does not decide it.</summary>
    /// <param name="test">The test.</param>
    /// <param name="state">The projected board.</param>
    /// <param name="context">The ability being admitted.</param>
    /// <param name="arrivalsFollowed">
    /// The cards that entered an open area outside play without a name, where every other such
    /// card is recorded in the state, as it is for a traced cost; null where arrivals are not
    /// followed. A projection of effects does not follow a card drawn, searched for or taken
    /// from a deck, so it cannot say what such an area holds.
    /// </param>
    internal static bool? Test(
        AbilityCondition test, AreaProjectionState state, AbilityAdmissionContext context,
        AbilityUnnamedArrivals? arrivalsFollowed = null) => test switch
    {
        AbilityCondition.InForm form => FormTest(form, state, context),
        AbilityCondition.CardText { Property: AbilityCardTextProperty.Trait } trait =>
            ProjectedFind(trait.Card, state, context) is { } card && state.HasTrait(context, card, trait.Text),
        AbilityCondition.CardText { Property: AbilityCardTextProperty.Status } status => ProjectedStatusTest(status, state, context),
        // The general selector answers for a projected board itself. A hidden area is not one a
        // test may read (rr:search).
        AbilityCondition.Exists { Cards: AbilityCardSelection.Filtered { Filter: var filter } } when Decides(filter, arrivalsFollowed) =>
            filter.OutOfPlay ? arrivalsFollowed!.Exists(filter, state, context)
                : AbilityCardFilters.Projected(filter, state, context).Count > 0,
        AbilityCondition.IsInPlay inPlay => Tracked(inPlay.Card, context) is { } card ? InPlay(card, state) : null,
        AbilityCondition.NamedInPlay named => NamedInPlay(named.Name, state, context),
        AbilityCondition.AtLeast comparison => AtLeast(comparison, state, context, arrivalsFollowed),
        AbilityCondition.Negated negated => Test(negated.Operand, state, context, arrivalsFollowed) is { } inner ? !inner : null,
        AbilityCondition.All or AbilityCondition.Any => ProjectedCompoundTest(test, state, context, arrivalsFollowed),
        _ => null,
    };

    private static bool? FormTest(AbilityCondition.InForm form, AreaProjectionState state, AbilityAdmissionContext context)
    {
        if (form.Player is AbilityPlayer.ChosenPlayer or AbilityPlayer.FirstPlayer)
            return null;
        int player = context.Evaluator().Seat(form.Player);
        AbilityAreaFormProjection.FormsOf(state, context, player);
        return AbilityFormNames.InWithIdentityFace(context.World, player, form.Form, state.FaceOf(context.World.Seats[player].IdentityCard));
    }

    private static bool NamedInPlay(string name, AreaProjectionState state, AbilityAdmissionContext context) =>
        context.World.Cards.Any(card => InPlay(card, state)
            && (string.Equals(context.World.Facts.Title(card.FaceId), name, StringComparison.Ordinal)
                || string.Equals(context.World.Facts.Subtitle(card.FaceId), name, StringComparison.Ordinal)));

    private static bool? AtLeast(
        AbilityCondition.AtLeast comparison, AreaProjectionState state, AbilityAdmissionContext context,
        AbilityUnnamedArrivals? arrivalsFollowed) =>
        Amount(comparison.Value, state, context, arrivalsFollowed) is { } value
        && Amount(comparison.Count, state, context, arrivalsFollowed) is { } count
            ? value >= count : null;

    // A selection of cards in play is read from any projection; one of open areas outside play
    // only from a projection that records each card that arrived there.
    private static bool Decides(AbilityCardFilter filter, AbilityUnnamedArrivals? arrivalsFollowed) =>
        !filter.OutOfPlay || arrivalsFollowed is not null && !filter.ReadsHiddenArea;

    // A card the projection follows by identity: the source and the resolving identity.
    private static Card? Tracked(AbilityCardSelection selection, AbilityAdmissionContext context) =>
        selection is AbilityCardSelection.Bound { Binding: AbilityCardBinding.This or AbilityCardBinding.You }
            ? context.Selectors().Find(selection) : null;

    private static bool InPlay(Card card, AreaProjectionState state) =>
        !state.Departed.Contains(card.ObjectId)
        && (DeckTypes.IsInPlay(card.Area.Type) || state.Entered.Contains(card.ObjectId));

    /// <summary>An amount on the projected board, or null where the projection does not hold what it reads.</summary>
    /// <remarks>
    /// Every amount record has an arm. Counters are not projected: a projection records the
    /// counters a cost removes for its own use and not each card's count.
    /// </remarks>
    private static long? Amount(
        AbilityNumber number, AreaProjectionState state, AbilityAdmissionContext context,
        AbilityUnnamedArrivals? arrivalsFollowed) => number switch
    {
        AbilityNumber.Constant or AbilityNumber.PerPlayer => context.Evaluator().Amount(number),
        AbilityNumber.Sum sum => sum.Operands.Select(operand => Amount(operand, state, context, arrivalsFollowed)).ToList() is var operands
            && operands.TrueForAll(operand => operand is not null)
                ? AbilityAmounts.SaturatingTotal(operands.Select(operand => operand!.Value)) : null,
        AbilityNumber.Count { Cards: AbilityCardSelection.Filtered { Filter: var filter } } when Decides(filter, arrivalsFollowed) =>
            filter.OutOfPlay ? arrivalsFollowed!.Count(filter, state, context)
                : AbilityCardFilters.Projected(filter, state, context).Count,
        AbilityNumber.CardValue { Property: AbilityCardNumberProperty.Damage } value =>
            Tracked(value.Card, context) is { } card && InPlay(card, state) ? state.DamageOf(card) : null,
        AbilityNumber.Count or AbilityNumber.CardValue or AbilityNumber.Counters or AbilityNumber.Modified
            or AbilityNumber.SumPrintedCost or AbilityNumber.Product or AbilityNumber.Minimum or AbilityNumber.FloorDivide
            or AbilityNumber.Conditional or AbilityNumber.Result or AbilityNumber.Measure or AbilityNumber.Payment
            or AbilityNumber.ResolutionValue => null,
        _ => throw new InvalidOperationException("Unknown compiled number in a projected amount"),
    };

    private static bool? ProjectedStatusTest(
        AbilityCondition.CardText status, AreaProjectionState state,
        AbilityAdmissionContext context) =>
        ProjectedFind(status.Card, state, context) is { } target
            ? state.StatusOf(context, target, status.Text) > 0
            : null;

    private static bool? ProjectedCompoundTest(
        AbilityCondition test, AreaProjectionState state,
        AbilityAdmissionContext context, AbilityUnnamedArrivals? arrivalsFollowed)
    {
        var operands = test is AbilityCondition.All all
            ? all.Operands : ((AbilityCondition.Any)test).Operands;
        var values = operands
            .Select(child => Test(child, state, context, arrivalsFollowed)).ToList();
        if (test is AbilityCondition.All && values.Any(value => value == false))
        {
            return false;
        }
        if (test is AbilityCondition.Any && values.Any(value => value == true))
        {
            return true;
        }
        return values.Any(value => value is null)
            ? null
            : test is AbilityCondition.All;
    }

}

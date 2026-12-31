using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Reads one statistic of one card: on the live board, on a projected board and on a traced one.</summary>
/// <remarks>
/// Every amount, ranking and criterion that reads a card's value asks here, so a statistic means
/// one thing wherever it is written. A board that cannot answer a statistic raises
/// <see cref="RulesNotImplementedException"/>; it never guesses.
/// </remarks>
internal static class AbilityStatisticReading
{
    private const string Threat = "k_threat";

    /// <summary>The value while an ability resolves, which knows the icons it has counted and the power in use.</summary>
    internal static long Live(AbilityExpressionContext context, AbilityStatistic statistic, Card card) => statistic switch
    {
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.BoostIcons } =>
            AbilityBoostCounting.Counted(context.World, context.Results, card),
        AbilityStatistic.Characteristic { Field: "thwart", Base: false } when context.ThwartActorUsingAttack == card.ObjectId =>
            Current(context.Bindings, card, "attack"),
        AbilityStatistic.Characteristic { Field: "thwart", Base: false } => Current(context.Bindings, card, "thwart"),
        _ => Live(context.Bindings, statistic, card),
    };

    /// <summary>The value where cards are selected, which no resolution's counts or power reach.</summary>
    internal static long Live(AbilityQueryContext context, AbilityStatistic statistic, Card card) => statistic switch
    {
        AbilityStatistic.Quantity { Kind: AbilityCardQuantity.Threat } => context.Quantities(card).Tokens.GetValueOrDefault(Threat),
        AbilityStatistic.Quantity { Kind: AbilityCardQuantity.Damage } => context.Quantities(card).Damage,
        AbilityStatistic.Quantity { Kind: AbilityCardQuantity.RemainingHealth } => Math.Max(0,
            Current(context, card, AbilityPrintedCharacteristics.Health) - context.Quantities(card).Damage),
        AbilityStatistic.Characteristic { Base: true } printed =>
            AbilityPrintedCharacteristics.Base(context.World, card, printed.Field, card.FaceId),
        AbilityStatistic.Characteristic { Field: BasicUse.InUse } => BasicUse.Power(context.World, context.Occurrence, card),
        // Whether a thwart is made with ATK is a fact of the resolving power, which a selection does not hold.
        AbilityStatistic.Characteristic { Field: "thwart" } => throw Unread(statistic, "where cards are selected"),
        AbilityStatistic.Characteristic current => Current(context, card, current.Field),
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Cost } => Cost(context.World, card.FaceId),
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.BoostIcons } => throw Unread(statistic, "where cards are selected"),
        _ => Values(context.World, statistic, card).LongCount(),
    };

    /// <summary>The value on a board projected through earlier steps.</summary>
    internal static long Projected(
        AreaProjectionState state, AbilityAdmissionContext context, AbilityStatistic statistic, Card card) => statistic switch
        {
            AbilityStatistic.Quantity { Kind: AbilityCardQuantity.Threat } => state.ThreatOf(card),
            AbilityStatistic.Quantity { Kind: AbilityCardQuantity.Damage } => state.DamageOf(card),
            AbilityStatistic.Quantity { Kind: AbilityCardQuantity.RemainingHealth } => Math.Max(0,
                ProjectedCurrent(state, context, card, AbilityPrintedCharacteristics.Health) - state.DamageOf(card)),
            AbilityStatistic.Characteristic { Base: true } printed =>
                AbilityPrintedCharacteristics.Base(context.World, card, printed.Field, state.FaceOf(card)),
            AbilityStatistic.Characteristic { Field: BasicUse.InUse or "thwart" } => throw Unread(statistic, "on a projected board"),
            AbilityStatistic.Characteristic current => ProjectedCurrent(state, context, card, current.Field),
            AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Cost } => Cost(context.World, state.FaceOf(card)),
            _ => throw Unread(statistic, "on a projected board"),
        };

    /// <summary>The value on a board traced through a villain's next stage.</summary>
    internal static long Traced(AbilitySelectorTraceContext trace, AbilityStatistic statistic, Card card)
    {
        var world = trace.Cast.World;
        long Modified(string field) =>
            AbilityRepeatedCharacteristicTrace.TraceModified(card, field, trace.Cast, trace.Discarded, trace.Modifiers);
        long Health() => AbilityAmounts.SaturatingSum(
            AbilityPrintedCharacteristics.Base(world, card, AbilityPrintedCharacteristics.Health, card.FaceId),
            [Modified(AbilityPrintedCharacteristics.Health)]);
        switch (statistic)
        {
            case AbilityStatistic.Quantity { Kind: AbilityCardQuantity.Threat }:
                return (trace.SchemeThreat ?? throw new RulesNotImplementedException("threat ranking requires projected scheme threat"))
                    .GetValueOrDefault(card.ObjectId, card.Tokens.GetValueOrDefault(Threat));
            case AbilityStatistic.Quantity { Kind: AbilityCardQuantity.Damage }:
                return card.Damage;
            case AbilityStatistic.Quantity { Kind: AbilityCardQuantity.RemainingHealth }:
                return Math.Max(0, Health() - card.Damage);
            case AbilityStatistic.Characteristic { Base: true } printed:
                return AbilityPrintedCharacteristics.Base(world, card, printed.Field, card.FaceId);
            case AbilityStatistic.Characteristic { Field: BasicUse.InUse or "thwart" }:
                throw Unread(statistic, "on a traced board");
            case AbilityStatistic.Characteristic current:
                AbilityPrintedCharacteristics.RequireReadable(world, card, current.Field, card.FaceId);
                return current.Field == AbilityPrintedCharacteristics.Health ? Health() : Modified(current.Field);
            case AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Cost }:
                return Cost(world, card.FaceId);
            default:
                throw Unread(statistic, "on a traced board");
        }
    }

    /// <summary>The values a statistic gives one card where a count tells values apart.</summary>
    /// <remarks>A printed resource is its one-letter symbol, so wild is a value of its own.</remarks>
    internal static IEnumerable<string> Values(World world, AbilityStatistic statistic, Card card) => statistic switch
    {
        AbilityStatistic.Cards => [string.Empty],
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.PrintedResources } =>
            Resources.GeneratedBy(card.FaceId, world.Facts).Select(icon => icon.ToString()),
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.CardType } => [world.Facts.Kind(card.FaceId).ToString()],
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Traits } => world.Facts.Traits(card.FaceId),
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Star } =>
            AbilityBoostCounting.HasStarIcon(world, card) ? [string.Empty] : [],
        _ => throw new InvalidOperationException("This statistic is a number and has no values to tell apart"),
    };

    /// <summary>The printed value a filter's criterion compares, read of one face.</summary>
    /// <remarks>
    /// A wild icon is its own value and does not match another type (rr:wild-resource.3). The
    /// card, where there is one, gives a temporary profile's defined value in place of the face's.
    /// </remarks>
    internal static long PrintedOn(World world, AbilityCardValueCriterion criterion, string faceId, Card? card) => criterion.Field switch
    {
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Cost } => Cost(world, faceId),
        AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.PrintedResources } => Resources.GeneratedBy(faceId, world.Facts)
            .LongCount(icon => criterion.Matching is null || icon.ToString() == criterion.Matching),
        AbilityStatistic.Characteristic { Base: true } printed => AbilityPrintedCharacteristics.Base(world, card, printed.Field, faceId),
        _ => throw Unread(criterion.Field, "a filter"),
    };

    private static long Cost(World world, string faceId) => world.Facts.PrintedValue(faceId, "Cost", world.Players);

    private static long Current(AbilityQueryContext context, Card card, string field)
    {
        var world = context.World;
        AbilityPrintedCharacteristics.RequireReadable(world, card, field, card.FaceId);
        return field == AbilityPrintedCharacteristics.Health
            ? DamagePlacement.Health(world, world.Facts, card)
            : StateFields.Modified(world, card, field, world.Facts, world.Players);
    }

    private static long ProjectedCurrent(AreaProjectionState state, AbilityAdmissionContext context, Card card, string field)
    {
        AbilityPrintedCharacteristics.RequireReadable(context.World, card, field, state.FaceOf(card));
        return field == AbilityPrintedCharacteristics.Health ? state.HealthOf(context, card) : state.ModifiedOf(context, card, field);
    }

    private static RulesNotImplementedException Unread(AbilityStatistic statistic, string board) =>
        new($"{statistic} is not read {board}");
}

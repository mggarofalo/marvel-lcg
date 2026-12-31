using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Says, for each card a chosen cost could exhaust, what the effect would read of it.</summary>
/// <remarks>
/// An effect may read a statistic of the card its cost exhausted ("add that ally's matching
/// power"). The player choosing among several must see what each would give, so each candidate
/// is described with that statistic as it reads now, under the receipt the choice would leave.
/// Nothing is described when the effect reads no statistic of the exhausted card. The wording is ours.
/// </remarks>
internal static class AbilityReceiptDetails
{
    /// <summary>One line for each candidate, or null when the effect reads nothing of the card exhausted.</summary>
    internal static IReadOnlyDictionary<int, string>? Exhausting(
        AbilityEffect effect, AbilityAdmissionContext context, IReadOnlyList<int> candidates)
    {
        if (Statistic(effect) is not { } read) return null;
        var world = context.World;
        return candidates.ToDictionary(id => id, id =>
        {
            var card = world.Cards[id];
            var projected = context.WithQuery(context.Query with
            { Receipts = context.Query.Receipts.WithExhausted([card]) });
            string field = read.Field.Field == BasicUse.InUse
                ? BasicUse.PowerField(world, context.Query.Occurrence, card) : read.Field.Field;
            return $"Exhaust {EffectiveCards.Title(card, world.Facts)}: {projected.Evaluator().Amount(read.Amount)} {AbilityValuePhrase.Stat(field)}";
        });
    }

    // The first statistic the effect reads of the exhausted card, in the order its sentences stand.
    private static (AbilityNumber.Measure Amount, AbilityStatistic.Characteristic Field)? Statistic(AbilityEffect effect) =>
        AbilityEffectStructure.EffectNumbers(effect).Select(Statistic).FirstOrDefault(found => found is not null)
        ?? AbilityEffectStructure.AllEffectChildren(effect).Select(Statistic).FirstOrDefault(found => found is not null);

    private static (AbilityNumber.Measure Amount, AbilityStatistic.Characteristic Field)? Statistic(AbilityNumber number) => number switch
    {
        AbilityNumber.Measure { Receipt: AbilityReceipt.Exhausted, Field: AbilityStatistic.Characteristic { Base: false } field } measure => (measure, field),
        AbilityNumber.Sum sum => sum.Operands.Select(Statistic).FirstOrDefault(found => found is not null),
        AbilityNumber.Product product => product.Operands.Select(Statistic).FirstOrDefault(found => found is not null),
        AbilityNumber.Minimum minimum => minimum.Operands.Select(Statistic).FirstOrDefault(found => found is not null),
        _ => null,
    };
}

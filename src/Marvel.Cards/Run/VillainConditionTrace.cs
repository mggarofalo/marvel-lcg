using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityConditionProjection;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityPowerProjection;
using static Marvel.Cards.Run.AbilityPowerStateProjection;
using static Marvel.Cards.Run.AbilityProjection;

namespace Marvel.Cards.Run;

internal sealed class VillainConditionTrace(
    Card current, Card next, AbilityAdmissionScope cast,
    VillainTraceChanges changes, ulong formsMayChange, int traceFirstPlayer)
{
    internal bool TryTest(AbilityCondition test, out bool result)
    {
        if (LogicalTrace(test) is { } logical)
        {
            result = logical.Value;
            return logical.Known;
        }
        if (TryDirectTest(test, out result)) return true;
        if (TryTraceEnteredCardTest(
            test, cast, changes.Discarded, changes.Traits, changes.Statuses, out result)) return true;
        if (TraceTestCard(test) is { } selector
            && Find(selector, cast) is { } absent
            && changes.Discarded.Contains(absent.ObjectId))
        {
            result = false;
            return true;
        }
        if (!TestCanChange(test, 16))
        {
            result = Test(test, cast);
            return true;
        }
        result = false;
        return false;
    }

    private TestTrace? LogicalTrace(AbilityCondition test) => test switch
    {
        AbilityCondition.All all => TraceOperands(all.Operands, all: true),
        AbilityCondition.Any any => TraceOperands(any.Operands, all: false),
        AbilityCondition.Negated negated => NegatedTrace(negated.Operand),
        _ => null,
    };

    private TestTrace TraceOperands(
        IEnumerable<AbilityCondition> operands, bool all)
    {
        bool unknown = false;
        foreach (var child in operands)
        {
            if (!TryTest(child, out bool value))
            {
                unknown = true;
                continue;
            }
            if (all && !value || !all && value) return new(true, value);
        }
        return new(!unknown, all);
    }

    private TestTrace NegatedTrace(AbilityCondition operand)
    {
        bool known = TryTest(operand, out bool value);
        return new(known, !value);
    }

    private bool TryDirectTest(AbilityCondition test, out bool result)
    {
        if (test is AbilityCondition.InForm form)
        {
            result = TracedForm(form);
            return true;
        }
        if (test is AbilityCondition.Exists exists
            && TryTraceExists(exists.Cards, out result)) return true;
        if (test is AbilityCondition.AtLeast comparison
            && TryTraceComparison(comparison, out result)) return true;
        if (TryProjectedVillainTest(test, out result)) return true;
        result = false;
        return false;
    }

    private bool TracedForm(AbilityCondition.InForm form)
    {
        int seat = form.Player == AbilityPlayer.FirstPlayer
            ? traceFirstPlayer : Seat(form.Player, cast);
        return AbilityFormNames.Traced(cast.World, seat, form.Form, SeatMayChange(formsMayChange, seat));
    }

    private bool TryTraceExists(AbilityCardSelection cards, out bool result)
    {
        if (TraceVillainExists(cards, next, cast, changes.Discarded) is { } found)
        {
            result = found;
            return true;
        }
        if (TryTraceCount(
            cards, next, cast, changes, formsMayChange, out long count))
        {
            result = count > 0;
            return true;
        }
        result = false;
        return false;
    }

    private bool TryTraceComparison(
        AbilityCondition.AtLeast comparison, out bool result)
    {
        if (!TryTraceCountAmount(
                comparison.Value, next, cast, changes, formsMayChange, out long value)
            || !TryTraceCountAmount(
                comparison.Count, next, cast, changes, formsMayChange, out long count))
        {
            result = false;
            return false;
        }
        result = value >= count;
        return true;
    }

    private bool TryProjectedVillainTest(AbilityCondition test, out bool result)
    {
        if (test is AbilityCondition.CardText
            { Property: AbilityCardTextProperty.Title } text
            && IsProjectedVillainSelector(text.Card))
        {
            result = string.Equals(
                cast.World.Facts.Title(next.FaceId), text.Text, StringComparison.Ordinal);
            return true;
        }
        if (test is AbilityCondition.IsKind kind
            && IsProjectedVillainSelector(kind.Card))
        {
            result = EffectiveCards.Kind(next, cast.World.Facts) == kind.Kind;
            return true;
        }
        result = false;
        return false;
    }

    internal bool AmountCanDiffer(AbilityNumber number, int depth) => number switch
    {
        AbilityNumber.Measure { Quantity: AbilityCardQuantity.Threat } value =>
            ThreatCanDiffer(value.Of),
        AbilityNumber.Counters => throw new RulesNotImplementedException(
            $"'{cast.Source.FaceId}' reads all-purpose counters in a changing "
            + "constant modifier; projecting those counters is not implemented"),
        AbilityNumber.Measure { Quantity: AbilityCardQuantity.Damage } value =>
            DamageCanDiffer(value.Of),
        AbilityNumber.Measure { Quantity: AbilityCardQuantity.RemainingHealth } value =>
            HealthCanDiffer(value.Of, depth),
        AbilityNumber.Count count => CountCanDiffer(count.Cards),
        // A total of printed costs changes only as the cards totalled do.
        AbilityNumber.Measure { Recorded: null, Field: AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.Cost } } sum =>
            CountCanDiffer(sum.Of),
        AbilityNumber.Measure { Field: AbilityStatistic.Characteristic { Base: false } modified } value =>
            ModifiedCanDiffer(value.Of, modified.Field, depth),
        AbilityNumber.FloorDivide division => division.Operands.Any(child => AmountCanDiffer(child, depth)),
        AbilityNumber.Minimum minimum => minimum.Operands.Any(child => AmountCanDiffer(child, depth)),
        AbilityNumber.Sum sum => sum.Operands.Any(child => AmountCanDiffer(child, depth)),
        AbilityNumber.Product product => product.Operands.Any(child => AmountCanDiffer(child, depth)),
        AbilityNumber.Conditional conditional => ConditionalAmountCanDiffer(conditional, depth),
        _ => false,
    };

    private bool ThreatCanDiffer(AbilityCardSelection cards) =>
        PotentialVillainSelector(cards, cast)
        || TraceEnteredCard(cards, changes.Discarded, cast) is not null
        || Find(cards, cast) is { } card
            && changes.ThreatMayDiffer(card.ObjectId);

    private bool DamageCanDiffer(AbilityCardSelection cards) =>
        PotentialVillainSelector(cards, cast)
        || (Find(cards, cast) ?? TraceEnteredCard(cards, changes.Discarded, cast)) is { } card
            && changes.DamageMayDiffer(card.ObjectId);

    private bool HealthCanDiffer(AbilityCardSelection cards, int depth) =>
        PotentialVillainSelector(cards, cast)
        || TraceEnteredCard(cards, changes.Discarded, cast) is not null
        || Find(cards, cast) is { } card
            && (changes.HealthMayDiffer(card.ObjectId)
                || ConditionalModifierCanDiffer(card, "health", depth));

    private bool CountCanDiffer(AbilityCardSelection cards) =>
        !TryTraceCount(
            cards, next, cast, changes, formsMayChange, out long traced)
        || traced != Every(cards, cast).Count;

    private bool ModifiedCanDiffer(AbilityCardSelection cards, string field, int depth) =>
        PotentialVillainSelector(cards, cast)
        || TraceEnteredCard(cards, changes.Discarded, cast) is not null
        || Find(cards, cast) is { } card
            && ModifiedCardCanDiffer(card, field, depth);

    private bool ModifiedCardCanDiffer(Card card, string field, int depth) =>
        changes.FieldMayDiffer(card.ObjectId, field)
        || ConditionalModifierCanDiffer(card, field, depth);

    private bool ConditionalModifierCanDiffer(Card card, string field, int depth) =>
        AbilityPowerProjection.ConditionalModifierCanDiffer(
            card, field, current, next, cast, changes.Discarded, changes.Threat,
            changes.Damage, changes.Modifiers, changes.Traits, changes.Statuses,
            changes.Engagement, formsMayChange, traceFirstPlayer, depth);

    private bool ConditionalAmountCanDiffer(
        AbilityNumber.Conditional conditional, int depth) =>
        TestCanChange(conditional.Test, depth)
        || AmountCanDiffer(conditional.Then, depth)
        || AmountCanDiffer(conditional.Else, depth);

    internal bool TestCanChange(AbilityCondition test, int depth)
    {
        if (TryTraceEnteredCardTest(
            test, cast, changes.Discarded, changes.Traits, changes.Statuses, out bool traced)
            && traced != Test(test, cast)) return true;
        if (test is AbilityCondition.CardText text)
            return CardTextCanChange(text);
        return test switch
        {
            AbilityCondition.All all => all.Operands.Any(child => TestCanChange(child, depth)),
            AbilityCondition.Any any => any.Operands.Any(child => TestCanChange(child, depth)),
            AbilityCondition.Negated negated => TestCanChange(negated.Operand, depth),
            AbilityCondition.InForm form => FormCanChange(form),
            AbilityCondition.IsEnemyAttacker => true,
            AbilityCondition.Exists exists => TraceCardsInPlayMayDiffer(changes.Discarded, cast)
                || PotentialVillainSelector(exists.Cards, cast)
                || AbilitySelectorTrace.SelectorReadsStatus(exists.Cards),
            AbilityCondition.IsKind kind => PotentialVillainSelector(kind.Card, cast)
                || Find(kind.Card, cast) is { } card
                    && changes.Discarded.Contains(card.ObjectId),
            AbilityCondition.IsInPlay inPlay => PotentialVillainSelector(inPlay.Card, cast)
                || Find(inPlay.Card, cast) is { } selected
                    && changes.Discarded.Contains(selected.ObjectId),
            AbilityCondition.AtLeast comparison => ComparisonCanChange(comparison, depth),
            _ => false,
        };
    }

    private bool FormCanChange(AbilityCondition.InForm form)
    {
        if (form.Player != AbilityPlayer.FirstPlayer)
            return SeatMayChange(formsMayChange, Seat(form.Player, cast));
        return FirstPlayerMayRebind(formsMayChange)
            || traceFirstPlayer != cast.World.FirstPlayer
            || SeatMayChange(formsMayChange, traceFirstPlayer);
    }

    private bool CardTextCanChange(AbilityCondition.CardText text) =>
        text.Property switch
        {
            AbilityCardTextProperty.Status => PotentialVillainSelector(text.Card, cast)
                || Find(text.Card, cast) is { } card
                    && changes.StatusMayDiffer(card.ObjectId, text.Text),
            AbilityCardTextProperty.Trait => PotentialVillainSelector(text.Card, cast)
                || Find(text.Card, cast) is { } card
                    && changes.TraitMayDiffer(card.ObjectId, text.Text),
            AbilityCardTextProperty.Title => PotentialVillainSelector(text.Card, cast)
                || Find(text.Card, cast) is { } card
                    && changes.Discarded.Contains(card.ObjectId),
            _ => false,
        };

    private bool ComparisonCanChange(AbilityCondition.AtLeast comparison, int depth) =>
        ValueReadsVillain(comparison.Value, cast)
        || ValueReadsVillain(comparison.Count, cast)
        || AmountCanDiffer(comparison.Value, depth)
        || AmountCanDiffer(comparison.Count, depth);

    private readonly record struct TestTrace(bool Known, bool Value);
}

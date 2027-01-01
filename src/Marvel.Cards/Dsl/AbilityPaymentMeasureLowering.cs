using System.Collections.Immutable;
using Marvel.Cards.Run;
using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers a measure over a payment: <c>paid</c> and <c>overpaid</c>.</summary>
/// <remarks>
/// <para>
/// rr:cost.3.1 and rr:cost.4.1 name the two parts. A payment holds resources, so a measure over
/// one takes <c>resource</c> alone and no field.
/// </para>
/// <para>
/// What the engine keeps decides what a row may read, and each limit is ours. A type that was
/// paid is read only as <c>atLeast</c> with count 1: a wild resource the payer did not declare
/// is declared by a search that compares only whether a type was paid (rr:wild-resource.1), so a
/// count of a type would be a guess. The number paid without a type is kept only for a cost of a
/// chosen number, where it is that number. Resources generated beyond a cost are kept only for
/// a card entering play.
/// </para>
/// </remarks>
internal static class AbilityPaymentMeasureLowering
{
    /// <summary>The resolution result that holds the number a chosen-number cost was paid with.</summary>
    internal const string ChosenNumber = "energy";

    private const string PresenceOnly = "a paid resource type is read only as atLeast with count 1: "
        + "an undeclared wild is declared by a search that compares only whether a type was paid";

    /// <summary>The payment part a measure names, or null when it names a receipt of cards.</summary>
    internal static AbilityPaymentPart? Part(AbilityValue measure) =>
        measure is AbilityValue.Map map && map.Entries.TryGetValue("of", out var of) && of is AbilityValue.Word word
            ? word.Value switch
            {
                "paid" => AbilityPaymentPart.Paid,
                "overpaid" => AbilityPaymentPart.Overpaid,
                _ => null,
            }
            : null;

    /// <summary>A payment measure standing where any number stands.</summary>
    internal static AbilityNumber Lower(AbilityValue value, AbilityPaymentPart part, AbilityLocation location)
    {
        char? resource = Type(value, location);
        if (part == AbilityPaymentPart.Overpaid) return new AbilityNumber.Payment(part, resource);
        return resource is null ? new AbilityNumber.Result(ChosenNumber) : throw location.Error(PresenceOnly);
    }

    /// <summary>The comparison "a resource of this type was paid", when <paramref name="value"/> writes it.</summary>
    internal static AbilityCondition.AtLeast? PaidType(
        AbilityValue value, AbilityValue count, AbilityLocation location)
    {
        if (value is not AbilityValue.Map { Entries.Count: 1 } node || !node.Entries.TryGetValue("measure", out var measure)
            || Part(measure) != AbilityPaymentPart.Paid) return null;
        var at = location.Child("value").Child("measure");
        if (Type(measure, at) is not { } resource) return null;
        return count is AbilityValue.Number { Value: 1 }
            ? new(new AbilityNumber.Payment(AbilityPaymentPart.Paid, resource), new AbilityNumber.Constant(1))
            : throw at.Error(PresenceOnly);
    }

    /// <summary>Refuses a payment measure where the engine does not keep what it reads.</summary>
    internal static void Validate(
        CardAbility ability, ImmutableArray<AbilityEffect> cost, AbilityLocation location, IEnumerable<AbilityEffect> nodes)
    {
        var numbers = nodes.SelectMany(node => AbilityEffectStructure.EffectNumbers(node).SelectMany(Leaves)
            .Concat(AbilityEffectStructure.EffectConditions(node).SelectMany(Leaves))).ToList();
        if (numbers.Any(number => number is AbilityNumber.Result { Name: ChosenNumber }) && cost is not [AbilityCostEffect.SpendChosen])
            throw location.Error("the number paid is kept only for a cost of a chosen number");
        var overpaid = numbers.OfType<AbilityNumber.Payment>().Where(payment => payment.Part == AbilityPaymentPart.Overpaid).ToList();
        if (overpaid.Count == 0) return;
        if (ability.Trigger.Event != Rules.Play.Steps.CardEntersPlay
            || ability.Trigger.Subject != AbilityTriggerRole.Of(AbilityTriggerReference.This))
            throw location.Error("the engine keeps generated resources only for a card entering play: 'overpaid' is read when this card enters play");
        // One overpaid wild would count toward each type asked for.
        if (overpaid.Where(payment => payment.Resource is not null).Select(payment => payment.Resource).Distinct().Count() > 1)
            throw location.Error("one ability reads the overpaid resources of one type");
    }

    internal static IEnumerable<AbilityNumber> Leaves(AbilityNumber number) => number switch
    {
        AbilityNumber.Conditional conditional => Leaves(conditional.Test).Concat(Leaves(conditional.Then)).Concat(Leaves(conditional.Else)),
        AbilityNumber.Sum sum => sum.Operands.SelectMany(Leaves),
        AbilityNumber.Product product => product.Operands.SelectMany(Leaves),
        AbilityNumber.FloorDivide division => division.Operands.SelectMany(Leaves),
        AbilityNumber.Minimum minimum => minimum.Operands.SelectMany(Leaves),
        _ => [number],
    };

    internal static IEnumerable<AbilityNumber> Leaves(AbilityCondition condition) => condition switch
    {
        AbilityCondition.All all => all.Operands.SelectMany(Leaves),
        AbilityCondition.Any any => any.Operands.SelectMany(Leaves),
        AbilityCondition.Negated negated => Leaves(negated.Operand),
        AbilityCondition.AtLeast comparison => Leaves(comparison.Value).Concat(Leaves(comparison.Count)),
        _ => [],
    };

    private static char? Type(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "of", "resource");
        return fields.TryGetValue("resource", out var resource) ? Resource(resource, location.Child("resource")) : null;
    }
}

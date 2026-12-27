using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The facts a card's current traits are derived from: what the constant abilities in play read.</summary>
/// <remarks>
/// A card's traits are those printed on it (rr:traits); a continuous effect may grant or remove one. A
/// lasting effect already names its cards, so which traits apply can change only with the cards
/// in play or with what a constant ability of one of them reads: its condition, the cards it
/// selects, the test of a branch. A current trait therefore depends on a pile, a hand or a
/// counter only where a constant ability in play says so. A constant written in any other shape
/// is not narrowed. That reading is ours.
/// </remarks>
internal static class AbilityConstantReads
{
    internal static AbilityFacts Of(AbilityAdmissionContext context)
    {
        var read = context.World.Cards.Where(card => DeckTypes.IsInPlay(card.Area.Type))
            .SelectMany(card => AbilityProgramQueries.ActiveOn(context.World, context.Program, card))
            .Where(ability => ability.Trigger.Timing == AbilityType.Constant)
            .Aggregate(AbilityFacts.Play, (facts, ability) => facts
                | (ability.When is { } when ? AbilityPaymentFacts.Read(when) : AbilityFacts.None) | Of(ability.Effect));
        // A constant that reads a trait reads what traits are derived from; that is not followed further.
        return (read & AbilityFacts.Traits) == AbilityFacts.None ? read : read | AbilityPaymentFacts.Derived;
    }

    private static AbilityFacts Of(AbilityEffect? effect) => effect switch
    {
        null => AbilityFacts.None,
        AbilityEffect.Sequence sequence => sequence.Effects.Aggregate(AbilityFacts.None, (facts, step) => facts | Of(step)),
        AbilityEffect.Simultaneous simultaneous => simultaneous.Effects.Aggregate(AbilityFacts.None, (facts, step) => facts | Of(step)),
        AbilityEffect.Conditional conditional =>
            AbilityPaymentFacts.Read(conditional.Test) | Of(conditional.Then) | Of(conditional.Else),
        AbilityEffect.GrantTrait { Until: null } grant => AbilityPaymentFacts.Read(grant.Cards),
        AbilityEffect.GrantField { Until: null } grant => AbilityPaymentFacts.Read(grant.Cards) | AbilityPaymentFacts.Read(grant.Amount),
        AbilityEffect.DefineBaseValue definition => AbilityPaymentFacts.Read(definition.Value),
        _ => AbilityFacts.Everything,
    };
}

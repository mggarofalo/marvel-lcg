using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers <c>chooseCard</c> standing before the arrow: a choice made while paying.</summary>
/// <remarks>
/// <para>
/// rr:cost.7.1 tells a card a cost only chooses from one it pays with, and rr:cost.9 has a cost of
/// "any number" or "up to" a number require "a minimum of one such game element". So before the
/// arrow the word takes a <c>count</c>: a positive integer (one when absent),
/// <c>{"upTo": N}</c> (rr:choose-game-element.3) or <c>"anyNumber"</c>
/// (rr:choose-game-element.4). Its <c>effect</c> is one paid part on <c>chosen</c>, paid once
/// with each chosen card, and may be absent: the cost then only chooses.
/// </para>
/// <para>
/// A cost choice takes no <c>as</c> and no <c>chooser</c>: the payer chooses, and what the
/// effect reads afterwards is the one card as <c>chosen</c> or the receipt the paid part wrote.
/// That is ours.
/// </para>
/// </remarks>
internal static class AbilityCostChoiceLowering
{
    /// <summary>The word for a count with a ceiling.</summary>
    internal const string UpTo = "upTo";

    internal static AbilityCostEffect.ChooseCards Lower(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "from", "count", "effect");
        var from = SelectCards(Required(fields, "from", location), location.Child("from"));
        var count = fields.TryGetValue("count", out var number) ? Count(number, location.Child("count")) : new AbilityCostRange.Exact(1);
        if (!fields.TryGetValue("effect", out var body)) return new(from, count, null);
        var effect = AbilityEffectLowering.LowerEffect(body, location.Child("effect"));
        return effect is AbilityEffect.CardAction
            {
                Instruction: AbilityCardInstruction.Exhaust or AbilityCardInstruction.Discard,
                Selection: AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen },
            }
            ? new(from, count, effect)
            : throw location.Child("effect").Error("a cost choice pays one part with 'chosen': an exhaust or a discard of it");
    }

    internal static AbilityCostRange Count(AbilityValue value, AbilityLocation location)
    {
        if (value is AbilityValue.Word { Value: AbilitySpendLowering.AnyNumber }) return new AbilityCostRange.Any();
        if (value is not AbilityValue.Map) return new AbilityCostRange.Exact(AbilityCostLowering.PositiveCount(value, location));
        var fields = Fields(value, location, UpTo);
        return new AbilityCostRange.UpTo(AbilityCostLowering.PositiveCount(Required(fields, UpTo, location), location.Child(UpTo)));
    }
}

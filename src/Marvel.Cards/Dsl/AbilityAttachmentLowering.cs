using static Marvel.Cards.Dsl.AbilitySelectorLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers <c>attach</c>: cards are attached to a card the ability names, or each where its own row says.</summary>
internal static class AbilityAttachmentLowering
{
    internal static AbilityEffect.Attach Attach(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "cards", "to");
        if (!fields.ContainsKey("cards")) throw location.Error("'attach' names the cards attached in 'cards'");
        return new(Selected(fields, "cards", location), fields.ContainsKey("to") ? Host(fields, location) : null);
    }

    // rr:attach-to.1: a card stays attached while "the element it is attached to" is in play, so
    // the host is one card in play. A selection of an area outside play names none.
    private static AbilityCardSelection Host(IReadOnlyDictionary<string, AbilityValue> fields, AbilityLocation location)
    {
        var host = Selected(fields, "to", location);
        if (host is AbilityCardSelection.Filtered { Filter.OutOfPlay: true } or AbilityCardSelection.Receipt
            or AbilityCardSelection.TopOf or AbilityCardSelection.AtRandom)
            throw location.Child("to").Error("a card is attached to a card in play (rr:attach-to.1)");
        return host;
    }

    /// <summary>Refuses an <c>attach</c> of this card with no host named on a row that prints no phrase to resolve.</summary>
    internal static void RequirePhrase(IEnumerable<AbilityEffect> nodes, bool hasPhrase, AbilityLocation location)
    {
        if (!hasPhrase && nodes.Any(node => node is AbilityEffect.Attach
            { To: null, Cards: AbilityCardSelection.Bound { Binding: AbilityCardBinding.This } }))
            throw location.Error("'attach' of this card names no 'to', and its row has no 'attachTo' to resolve");
    }
}

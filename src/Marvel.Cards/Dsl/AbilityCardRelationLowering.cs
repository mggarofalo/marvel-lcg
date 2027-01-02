using System.Collections.Immutable;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers the relations of the general card selector, and refuses a reference that is not evaluated before the candidate.</summary>
/// <remarks>
/// <c>hosts</c> and <c>notHosts</c> each name a reference directly. <c>same</c> and <c>notSame</c> each hold one or both of the keys <c>set</c> and <c>copy</c>, and
/// each key names a reference: a card binding, a bound name, a receipt, <c>theVillain</c>,
/// <c>theMainScheme</c>, or one <c>select</c>. A <c>select</c> used as a reference states no
/// relation with a <c>select</c> of its own, so no relation is evaluated inside a relation, and
/// reads play, the cards beneath a card or a discard pile. The grammar and both limits are ours.
/// </remarks>
internal static class AbilityCardRelationLowering
{
    /// <summary>The relations <paramref name="fields"/> state, in the order the kinds are declared.</summary>
    /// <param name="fields">The filter's fields.</param>
    /// <param name="location">Where the filter is written.</param>
    /// <param name="reference">Whether the filter is itself the reference of a relation.</param>
    internal static ImmutableArray<AbilityCardRelation> Lower(
        IReadOnlyDictionary<string, AbilityValue> fields, AbilityLocation location, bool reference)
    {
        AbilityCardRelation[] relations =
        [
            .. Compared(fields, "same", AbilityCardRelationKind.SameSet, AbilityCardRelationKind.SameCopy, location, reference),
            .. Compared(fields, "notSame", AbilityCardRelationKind.NotSameSet, AbilityCardRelationKind.NotSameCopy, location, reference),
            .. Hosting(fields, "notHosts", AbilityCardRelationKind.NotHosts, location, reference),
            .. Hosting(fields, "hosts", AbilityCardRelationKind.Hosts, location, reference),
        ];
        // A filter that states no relation holds the one empty list, as its other empty criteria
        // do, so two lowerings of one row without relations compare equal as records.
        return relations.Length == 0 ? [] : [.. relations];
    }

    // rr:encounter-set and rr:identity-specific-card.2 name a card's set, and rr:copy what a copy
    // is; no other characteristic is compared, and each is one more key when a printed card needs it.
    private static IEnumerable<AbilityCardRelation> Compared(
        IReadOnlyDictionary<string, AbilityValue> fields, string word, AbilityCardRelationKind set, AbilityCardRelationKind copy,
        AbilityLocation location, bool reference)
    {
        if (!fields.TryGetValue(word, out var value)) yield break;
        var at = location.Child(word);
        var keys = Fields(value, at, "set", "copy");
        if (keys.Count == 0) throw at.Error("expected 'set' or 'copy', naming the card compared with");
        if (keys.TryGetValue("set", out var ofSet)) yield return new(set, Reference(ofSet, at.Child("set"), reference));
        if (keys.TryGetValue("copy", out var ofCopy)) yield return new(copy, Reference(ofCopy, at.Child("copy"), reference));
    }

    /// <summary>Refuses a hosting relation in a filter that reads outside play.</summary>
    /// <remarks>rr:attach-to.1: an attached card is in play, and so is what it is attached to.</remarks>
    internal static void RefuseHostingOutOfPlay(IReadOnlyDictionary<string, AbilityValue> fields, AbilityLocation location)
    {
        foreach (string word in (string[])["notHosts", "hosts"])
            if (fields.ContainsKey(word))
                throw location.Child(word).Error($"{word} keeps cards in play; no card is attached to a card outside play");
    }

    // rr:attach-to.1: only a card in play is attached to another, so the reference reads play.
    private static IEnumerable<AbilityCardRelation> Hosting(
        IReadOnlyDictionary<string, AbilityValue> fields, string word, AbilityCardRelationKind kind, AbilityLocation location, bool reference)
    {
        if (!fields.TryGetValue(word, out var value)) yield break;
        var at = location.Child(word);
        var attached = Reference(value, at, reference);
        if (attached is AbilityCardSelection.Filtered { Filter.OutOfPlay: true })
            throw at.Child("select").Child("in").Error("only a card in play is attached to another");
        yield return new(kind, attached);
    }

    private static AbilityCardSelection Reference(AbilityValue value, AbilityLocation location, bool nested)
    {
        if (value is AbilityValue.Map { Entries.Count: 1 } map && map.Entry("select") is { } select)
            return nested
                ? throw location.Error("a selection that is a reference names its own references by binding; no relation is read inside a relation")
                : new AbilityCardSelection.Filtered(Selected(select, location.Child("select")));
        return (value is AbilityValue.Word || value is AbilityValue.Map named && (named.Entry("bound") ?? named.Entry("inForm")) is not null)
            && SelectCards(value, location) is var reference
            and (AbilityCardSelection.Bound or AbilityCardSelection.Named or AbilityCardSelection.Receipt
                or AbilityCardSelection.Query { Kind: AbilityCardQuery.Villain or AbilityCardQuery.MainScheme })
            ? reference
            : throw location.Error("expected a card binding, a bound name, a receipt, 'theVillain', 'theMainScheme' or a select");
    }

    // A reference is read by every analysis, so it reads only what every player may see of the
    // board: play, the cards beneath a card and the discard piles (rr:discard-pile.2). A deck is
    // refused for any selection that is not taken; a hand, the status cards and the set-aside
    // cards are refused here, which is ours: no printed card compares with one.
    private static AbilityCardFilter Selected(AbilityValue value, AbilityLocation location)
    {
        var filter = AbilityCardFilterLowering.Lower(value, location, reference: true);
        return filter.Areas.All(area => area is AbilitySearchArea.Beneath or AbilitySearchArea.YourDiscardPile or AbilitySearchArea.EncounterDiscardPile)
            ? filter
            : throw location.Child("in").Error("a reference reads the cards in play, beneath a card or in a discard pile");
    }
}

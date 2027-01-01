using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers the value of a row's <c>attachTo</c>: the card's printed "attach to" phrase.</summary>
/// <remarks>
/// <para>
/// rr:attach-to: "If a card uses the phrase 'attach to', it must be attached to … the specified
/// game element as it enters play." The value says which cards in play those are. Its grammar is
/// ours: one placement, or an ordered list of two to eight for "Otherwise, attach to"
/// (rr:otherwise.1.2), where the first placement that selects a card is the placement and every
/// card it selects stays a candidate. Reading "If you cannot, attach to" as the same thing is ours.
/// </para>
/// <para>
/// A placement is <c>you</c> (the identity of the player the card enters play for),
/// <c>theVillain</c>, <c>theMainScheme</c>, an identity <c>inForm</c>, a <c>select</c> over play,
/// or <c>maxBy</c>/<c>minBy</c> over one. rr:attach-to.1 keeps a host in play, so a placement
/// reads no area outside it; and the phrase is read with no ability resolving, so it names no
/// chosen card, no receipt and no trigger role.
/// </para>
/// </remarks>
internal static class AbilityPlacementLowering
{
    internal static AbilityCardSelection Lower(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.List list) return Placement(value, location);
        if (list.Values.Count is < 2 or > 8)
            throw location.Error("an ordered 'attachTo' list holds two to eight placements");
        return new AbilityCardSelection.FirstAvailable(
            [.. list.Values.Select((item, index) => item is AbilityValue.List
                ? throw location.Item(index).Error("a placement in an 'attachTo' list is not itself a list")
                : Placement(item, location.Item(index)))]);
    }

    private static AbilityCardSelection Placement(AbilityValue value, AbilityLocation location)
    {
        if (value is AbilityValue.Map { Entries.Count: 1 } map && Retired(map.Entries.First().Key) is { } spelling)
            throw location.Error($"'{map.Entries.First().Key}' does not stand under 'attachTo'; write {spelling}");
        var selection = AbilitySelectorLowering.SelectCards(value, location);
        return selection switch
        {
            AbilityCardSelection.Ranked { Cards: AbilityCardSelection.Filtered ranked } => InPlay(ranked.Filter, selection, location),
            AbilityCardSelection.Filtered select => InPlay(select.Filter, selection, location),
            _ when Names(selection) => selection,
            _ => throw location.Error(
                "'attachTo' takes 'you', 'theVillain', 'theMainScheme', an identity 'inForm', a 'select' of cards in play, "
                + "or 'maxBy' or 'minBy' over one"),
        };
    }

    // The spelling that replaces a word 'attachTo' once took.
    private static string? Retired(string word) => word switch
    {
        "firstAvailable" => "the placements as an ordered list: \"attachTo\": [first, otherwise]",
        "titled" => "{\"select\": {\"title\": …}}",
        _ => null,
    };

    // A reference to one card that is known with no ability resolving. The per-player-limit query
    // is the legacy spelling of "Play under any player's control".
    private static bool Names(AbilityCardSelection selection) => selection
        is AbilityCardSelection.Bound { Binding: AbilityCardBinding.You or AbilityCardBinding.IdentityInForm }
        or AbilityCardSelection.Query { Kind: AbilityCardQuery.Villain or AbilityCardQuery.MainScheme or AbilityCardQuery.IdentitiesWithinPerPlayerLimit };

    private static AbilityCardSelection InPlay(AbilityCardFilter filter, AbilityCardSelection selection, AbilityLocation location)
    {
        if (filter.OutOfPlay)
            throw location.Error("a card is attached to a card in play (rr:attach-to.1); 'in' reads an area outside play");
        if (filter.EngagedWith is AbilityPlayer.ChosenPlayer)
            throw location.Error("'attachTo' is read with no ability resolving, so it names no chosen player");
        foreach (var reference in References(filter)) Known(reference, location);
        return selection;
    }

    // Each card a criterion of the filter refers to must be known as the placement is: the card
    // itself, a placement's own reference, or a selection over play.
    private static void Known(AbilityCardSelection reference, AbilityLocation location)
    {
        if (reference is AbilityCardSelection.Bound { Binding: AbilityCardBinding.This } || Names(reference)) return;
        if (reference is AbilityCardSelection.Filtered { Filter: { OutOfPlay: false } filter })
        {
            InPlay(filter, reference, location);
            return;
        }
        throw location.Error(
            "'attachTo' is read with no ability resolving, so a criterion refers only to 'this', 'you', 'theVillain', "
            + "'theMainScheme', an identity 'inForm' or a 'select' of cards in play");
    }

    private static IEnumerable<AbilityCardSelection> References(AbilityCardFilter filter) =>
        new[] { filter.AttachedTo, filter.CorrespondingTo, filter.Except }.OfType<AbilityCardSelection>()
            .Concat(filter.Relations.Select(relation => relation.Reference));
}

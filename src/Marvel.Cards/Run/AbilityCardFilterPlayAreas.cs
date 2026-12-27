using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Which play area a card is in, for the general card selector, live, projected and traced.</summary>
/// <remarks>
/// rr:play-area.3: "A card cannot be in more than one play area at a time."
/// rr:villain-s-play-area.2: "Attachment cards attached to cards in the villain's play area are
/// in the villain's play area. Attachment cards attached to cards in a player's play area are not
/// in the villain's play area." rr:player-s-play-area.3: "Minion cards engaged with a player are
/// in that player's play area". <see cref="AbilityCardFilters"/> asks here and nowhere else.
/// </remarks>
internal static class AbilityCardFilterPlayAreas
{
    /// <summary>Whether a card in <paramref name="area"/> meets the filter's play-area criterion.</summary>
    internal static bool Keeps(AbilityCardFilter filter, PlayArea area, AbilityQueryContext context) => filter.PlayArea switch
    {
        null => true,
        AbilityCardPlayArea.You => area == PlayArea.Of(AbilityCardQueries.Resolver(context)),
        AbilityCardPlayArea.APlayer => area.IsPlayers,
        AbilityCardPlayArea.Villain => area.IsVillains,
        _ => throw new InvalidOperationException("Unknown compiled play area"),
    };

    /// <summary>The play area a projected board has a card in.</summary>
    /// <remarks>
    /// A projection records the card an attachment moved onto and the player a minion engaged;
    /// an attachment is in its host's play area and an engaged minion in that player's.
    /// </remarks>
    internal static PlayArea Projected(Card card, AreaProjectionState state, World world) =>
        state.Hosts.TryGetValue(card.ObjectId, out int host) && host >= 0 ? world.Cards[host].Area.PlayArea
        : state.EngagedWith.TryGetValue(card.ObjectId, out int player) ? PlayArea.Of(player)
        : card.Area.PlayArea;

    /// <summary>The play area a trace has a card in: the one a traced engagement put it in, or where it lies.</summary>
    internal static PlayArea Traced(Card card, AbilitySelectorTraceContext trace) =>
        trace.Engagement.TryGetValue(card.ObjectId, out int player) && player >= 0 ? PlayArea.Of(player) : card.Area.PlayArea;
}

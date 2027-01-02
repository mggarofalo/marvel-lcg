using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>What the general card selector selects in the areas outside play a filter names.</summary>
/// <remarks>
/// An open area is read by any analysis (<see cref="Open"/>). A hidden one is read only for the
/// action that takes its cards (<see cref="Searched"/>); admission sees how many cards it holds and
/// nothing more (<see cref="MayTake"/>). The criteria are <see cref="AbilityCardFilters"/>'s.
/// </remarks>
internal static class AbilityCardFilterAreas
{
    /// <summary>The cards the filter selects in open areas outside play, which any analysis may read.</summary>
    /// <remarks>
    /// rr:choose-game-element.2: a card chosen there is a target, so admission counts the valid ones.
    /// Every card read is open information: rr:discard-pile.2 for a discard pile; the resolving
    /// player's own hand and the set-aside cards a scenario names are ours
    /// (<see cref="AbilityCardFilter.IsHidden"/>). A filter that names a hidden area is refused: no
    /// analysis may read a deck (rr:search). Area by area in the order the filter names them, each
    /// from its first card to its last; the order is ours.
    /// </remarks>
    internal static IReadOnlyList<Card> Open(AbilityCardFilter filter, AbilityQueryContext context)
    {
        if (!filter.OutOfPlay) throw new InvalidOperationException("Not a selection outside play");
        if (filter.ReadsHiddenArea)
            throw new InvalidOperationException("A hidden area is read only by the action that takes its cards");
        return [.. OutOfPlayCandidates(filter, context, filter.Areas).Where(card => AbilityCardFilters.HasTraits(filter, card, context.World))];
    }

    /// <summary>The area types an open selection outside play reads; a selection in play follows projected membership instead.</summary>
    internal static IEnumerable<DeckType> OpenAreasRead(AbilityCardFilter filter) =>
        filter.ReadsHiddenArea ? [] : filter.Areas.Select(area => AreaType(filter, area));

    /// <summary>The type of one area the filter names; a declared area's is its declaration's to say.</summary>
    internal static DeckType AreaType(AbilityCardFilter filter, AbilitySearchArea area) =>
        area == AbilitySearchArea.Declared ? filter.DeclaredArea!.Type : AbilitySelectorEvaluation.AreaType(area);

    /// <summary>The cards outside play the filter selects, which only the action that takes them reads.</summary>
    /// <remarks>
    /// Area by area in the order the filter names them, each from its first card to its last;
    /// the order is ours. Reading a deck is a search (rr:search), which
    /// shows the resolving player its cards, so it is published; rr:search.2: the cards searched do
    /// not leave the area. With <paramref name="top"/>, only that many of a deck's top cards are
    /// read; a deck's last card is its top. Called only from <see cref="AbilityTakenCardsExecution"/>.
    /// </remarks>
    internal static AbilityQueryResult<IReadOnlyList<Card>> Searched(AbilityCardFilter filter, AbilityQueryContext context, int? top = null)
    {
        if (!filter.OutOfPlay) throw new InvalidOperationException("Not a selection outside play");
        IReadOnlyList<Card> found = [.. OutOfPlayCandidates(filter, context, filter.Areas, top).Where(card => AbilityCardFilters.HasTraits(filter, card, context.World))];
        return new(found, filter.ReadsHiddenArea ? [InformationKind.Search] : []);
    }

    /// <summary>The decks among the areas a filter searches, which rr:search.3 shuffles once its ability completes.</summary>
    /// <remarks>A discard pile, a hand and the set-aside cards are not decks, and are not shuffled.</remarks>
    internal static IEnumerable<Area> SearchedDecks(AbilityCardFilter filter, AbilityQueryContext context) =>
        filter.Areas.Where(AbilityCardFilter.IsHidden).Select(area => area == AbilitySearchArea.YourDeck
            ? context.World.Seats[AbilityCardQueries.Resolver(context)].Deck
            : context.World.AreaOf(DeckType.EncounterDeck));

    /// <summary>Whether an area a search names holds a card, which is all admission may know of it.</summary>
    /// <remarks>
    /// ruling:3bdad6b3608ce352: a player needs only "1 or more cards in their deck to search", and
    /// knowing where the card is "does not prevent the search", so a search is never judged by what
    /// an area holds, hidden or open.
    /// </remarks>
    internal static bool HoldsACard(AbilityCardFilter filter, AbilityQueryContext context) =>
        filter.Areas.Any(area => AreaCards(filter, area, context).Count > 0);

    /// <summary>How many cards the take of an out-of-play filter may yield, from public facts only.</summary>
    /// <remarks>
    /// An open area is read as it is: its matching cards. A hidden one is known only by how many
    /// cards it holds, any of which may match, so an ability that searches it may find nothing.
    /// A take of one card reads only open areas, which the loader ensures; when several of their
    /// cards match, rr:search.1 gives the player the choice, and asking is not implemented.
    /// </remarks>
    internal static long MayTake(AbilityCardFilter filter, AbilityQueryContext context, bool each)
    {
        var open = filter.Areas.Where(area => !AbilityCardFilter.IsHidden(area)).ToImmutableArray();
        long matching = OutOfPlayCandidates(filter, context, open).Count(card => AbilityCardFilters.HasTraits(filter, card, context.World));
        if (!each && matching > 1)
            throw new RulesNotImplementedException(
                $"'{context.Source.FaceId}' would take one of {matching} matching cards; rr:search.1 gives the player that choice and asking is not implemented");
        return matching + filter.Areas.Where(AbilityCardFilter.IsHidden)
            .Sum(area => (long)AreaCards(filter, area, context).Count);
    }

    /// <summary>The areas a take of an out-of-play filter reads, or its deck's empty-deck rule changes.</summary>
    /// <remarks>
    /// rr:player-deck.1: an emptied player deck is rebuilt from its discard pile, and its player is
    /// dealt an encounter card; rr:encounter-deck.1: an emptied encounter deck is rebuilt from its
    /// discard pile.
    /// </remarks>
    internal static DeckType[] TakenAreas(AbilityCardFilter filter) =>
    [
        .. filter.Areas.Select(area => AreaType(filter, area)),
        .. filter.Areas.Contains(AbilitySearchArea.YourDeck)
            ? new[] { DeckType.DiscardPile, DeckType.EncounterDeck, DeckType.EncounterDiscardPile, DeckType.DealtEncounterCardsDeck } : [],
        .. filter.Areas.Contains(AbilitySearchArea.EncounterDeck) ? new[] { DeckType.EncounterDiscardPile } : [],
    ];

    private static IEnumerable<Card> OutOfPlayCandidates(
        AbilityCardFilter filter, AbilityQueryContext context, IEnumerable<AbilitySearchArea> areas, int? top = null)
    {
        var except = AbilityCardFilters.Excluded(filter, context);
        int you = filter.OwnedByYou ? AbilityCardQueries.Resolver(context) : -1;
        var related = AbilityCardRelations.Live(filter, context);
        return areas.SelectMany(area => AreaCards(filter, area, context).TakeLast(top ?? int.MaxValue))
            .Where(card => Places.CanAffect(context.World, context.Source, card))
            .Where(card => !except.Contains(card.ObjectId) && AbilityCardFilters.Printed(filter, card, context.World)
                && (!filter.OwnedByYou || card.Owner == you))
            .Where(related);
    }

    // The cards beneath a card are those of the host the filter names, in stored order
    // (rr:in-play-and-out-of-play.10); a host out of play has none. Every other area is its player's.
    private static IReadOnlyList<Card> AreaCards(AbilityCardFilter filter, AbilitySearchArea area, AbilityQueryContext context) =>
        area == AbilitySearchArea.Declared ? AbilityDeclaredAreas.Cards(context.World, filter.DeclaredArea!)
            : area != AbilitySearchArea.Beneath ? AbilitySelectorEvaluation.AreaCards(context.World, Player(filter, area, context), area)
            : AbilityCardFilters.HostOf(filter, context) is { } host ? BeneathCards.Of(context.World, context.World.Cards[host]) : [];

    /// <summary>Refuses to say what is beneath a card once an earlier step of the ability may have changed it.</summary>
    /// <remarks>
    /// No projection or trace follows a card stored beneath another or released from there, so the
    /// board no longer says what is beneath, and the engine raises rather than guess.
    /// </remarks>
    internal static void RequireBeneathUnchanged(AbilityCardFilter filter, AbilityAdmissionContext context)
    {
        if (filter.Areas.Contains(AbilitySearchArea.Beneath) && context.Reachability.PriorSteps.Any(ChangesBeneath))
            throw new RulesNotImplementedException(
                $"'{context.Source.FaceId}' selects the cards beneath a card after a step that may store or release one");
    }

    private static bool ChangesBeneath(AbilityEffect effect) =>
        effect is AbilityEffect.StoreBeneath or AbilityEffect.ReleaseBeneath or AbilityEffect.ChooseCardsToHand
            or AbilityEffect.MoveCard { To: AbilityMoveDestination.Beneath }
            or AbilityEffect.MoveCard { Cards: AbilityCardSelection.Filtered { Filter.Areas: [AbilitySearchArea.Beneath] } }
        || AbilityEffectStructure.AllEffectChildren(effect).Any(ChangesBeneath);

    /// <summary>Whether a card that a projected step puts into one of the filter's open areas meets the filter there.</summary>
    internal static bool KeepsOutsidePlay(AbilityCardFilter filter, Card card, AbilityQueryContext context) =>
        Places.CanAffect(context.World, context.Source, card)
        && !AbilityCardFilters.Excluded(filter, context).Contains(card.ObjectId) && AbilityCardFilters.Printed(filter, card, context.World)
        && (!filter.OwnedByYou || card.Owner == AbilityCardQueries.Resolver(context))
        && AbilityCardFilters.HasTraits(filter, card, context.World)
        && AbilityCardRelations.Live(filter, context)(card);

    /// <summary>The test a <c>discardUntil</c> makes of each card it has just discarded: whether it ends the discard.</summary>
    /// <remarks>
    /// rr:discard-pile.2: a discard pile is open information, so the card is read where it now
    /// lies. Every reference is read once, here, before the first discard; a discard moves no
    /// card in play or beneath one, so reading again for each card would answer the same. An
    /// empty reference keeps nothing under <c>same</c> and every card under <c>notSame</c>, as
    /// in any selection; that reading and "once" are ours. The procedure names the deck, so the
    /// card is the one discarded wherever the source is.
    /// </remarks>
    internal static Predicate<Card> EndsDiscard(AbilityCardFilter filter, AbilityQueryContext context)
    {
        var related = AbilityCardRelations.Live(filter, context);
        return card => AbilityCardFilters.Printed(filter, card, context.World)
            && AbilityCardFilters.HasTraits(filter, card, context.World) && related(card);
    }

    // A player's own area is the resolving player's; an encounter area names no player.
    internal static int Player(AbilityCardFilter filter, AbilitySearchArea area, AbilityQueryContext context) =>
        area is AbilitySearchArea.YourHand or AbilitySearchArea.YourDeck or AbilitySearchArea.YourDiscardPile
            or AbilitySearchArea.YourNemesisSetAside
            ? AbilityCardQueries.Resolver(context) : context.Player;
}

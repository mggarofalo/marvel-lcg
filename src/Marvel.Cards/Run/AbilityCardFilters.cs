using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;

namespace Marvel.Cards.Run;

/// <summary>What the general card selector selects, live, projected and traced.</summary>
/// <remarks>
/// <para>
/// This is the one owner of <see cref="AbilityCardFilter"/> semantics; every analysis asks it rather
/// than reading the filter's fields. It reads only cards in play (rr:in-play-and-out-of-play.4) and
/// only their public characteristics: effective kind, current traits, current title, controller,
/// owner and the player a minion is engaged with. Outside play it reads only the areas a filter names.
/// An open area is read by any analysis (<see cref="Open"/>). A hidden one is read only for the
/// action that takes its cards (<see cref="Searched"/>); admission sees how many cards it holds and
/// nothing more (<see cref="MayTake"/>). It draws nothing.
/// </para>
/// <para>
/// The order is ours: the board's physical order, area by area as the world holds them and each
/// area from its first card to its last. It is a function of the board alone.
/// </para>
/// </remarks>
internal static class AbilityCardFilters
{
    /// <summary>Every minion in play; rr:minion.3 engages each with a player.</summary>
    internal static AbilityCardSelection.Filtered Minions { get; } = new AbilityCardSelection.Filtered(new([CardKind.Minion]));

    /// <summary>Every villain in play, leaders included (pack:mc56:leaders).</summary>
    internal static AbilityCardSelection.Filtered Villains { get; } = new AbilityCardSelection.Filtered(new([CardKind.EncounterVillain]));

    /// <summary>Every enemy in play: rr:enemy, "An enemy is a minion or villain."</summary>
    internal static AbilityCardSelection.Filtered Enemies { get; } =
        new AbilityCardSelection.Filtered(new([CardKind.EncounterVillain, CardKind.Minion]));

    /// <summary>Every scheme in play: rr:scheme-card-type names main schemes, player side schemes and side schemes.</summary>
    internal static AbilityCardSelection.Filtered Schemes { get; } =
        new AbilityCardSelection.Filtered(new([CardKind.MainScheme, CardKind.EncounterSideScheme]));

    // pack:mc11:game-areas: a card the source cannot affect is never selected.
    internal static IReadOnlyList<Card> Live(AbilityCardFilter filter, AbilityQueryContext context) =>
        filter.OutOfPlay ? Open(filter, context) : [.. Board(filter, context).Where(card => HasTraits(filter, card, context.World))];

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
        return [.. OutOfPlayCandidates(filter, context, filter.Areas).Where(card => HasTraits(filter, card, context.World))];
    }

    /// <summary>The area types an open selection outside play reads; a selection in play follows projected membership instead.</summary>
    internal static IEnumerable<DeckType> OpenAreasRead(AbilityCardFilter filter) =>
        filter.ReadsHiddenArea ? [] : filter.Areas.Select(AbilitySelectorEvaluation.AreaType);

    /// <summary>The live cards meeting every criterion but the traits, which a projection decides itself.</summary>
    internal static IEnumerable<Card> Board(AbilityCardFilter filter, AbilityQueryContext context)
    {
        if (filter.OutOfPlay) throw new InvalidOperationException("A selection outside play has no cards in play");
        // An encounter card's ability has no resolving player; only a filter on one asks for it.
        int you = filter.ReadsResolver ? AbilityCardQueries.Resolver(context) : -1;
        int engaged = EngagedPlayer(filter, context);
        int except = Excluded(filter, context);
        return context.World.Areas.Where(area => DeckTypes.IsInPlay(area.Type))
            .SelectMany(area => area.Cards)
            .Where(card => Places.CanAffect(context.World, context.Source, card))
            .Where(card => card.ObjectId != except
                && Printed(filter, card, context.World)
                && (!filter.ControlledByYou || CardControl.ControllerOf(context.World, card) == you)
                && (!filter.OwnedByYou || card.Owner == you)
                && (!filter.ReadsEngagement || EngagedWith(card) == engaged));
    }

    /// <summary>The cards outside play the filter selects, which only the action that takes them reads.</summary>
    /// <remarks>
    /// Area by area in the order the filter names them, each from its first card to its last, as
    /// <c>cardsIn</c> reads them; the order is ours. Reading a deck is a search (rr:search), which
    /// shows the resolving player its cards, so it is published; rr:search.2: the cards searched do
    /// not leave the area. With <paramref name="top"/>, only that many of a deck's top cards are
    /// read; a deck's last card is its top. Called only from <see cref="AbilityTakenCardsExecution"/>.
    /// </remarks>
    internal static AbilityQueryResult<IReadOnlyList<Card>> Searched(AbilityCardFilter filter, AbilityQueryContext context, int? top = null)
    {
        if (!filter.OutOfPlay) throw new InvalidOperationException("Not a selection outside play");
        IReadOnlyList<Card> found = [.. OutOfPlayCandidates(filter, context, filter.Areas, top).Where(card => HasTraits(filter, card, context.World))];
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
        filter.Areas.Any(area => AbilitySelectorEvaluation.AreaCards(context.World, Player(filter, area, context), area).Count > 0);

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
        long matching = OutOfPlayCandidates(filter, context, open).Count(card => HasTraits(filter, card, context.World));
        if (!each && matching > 1)
            throw new RulesNotImplementedException(
                $"'{context.Source.FaceId}' would take one of {matching} matching cards; rr:search.1 gives the player that choice and asking is not implemented");
        return matching + filter.Areas.Where(AbilityCardFilter.IsHidden)
            .Sum(area => (long)AbilitySelectorEvaluation.AreaCards(context.World, Player(filter, area, context), area).Count);
    }

    /// <summary>The areas a take of an out-of-play filter reads, or its deck's empty-deck rule changes.</summary>
    /// <remarks>
    /// rr:player-deck.1: an emptied player deck is rebuilt from its discard pile, and its player is
    /// dealt an encounter card; rr:encounter-deck.1: an emptied encounter deck is rebuilt from its
    /// discard pile.
    /// </remarks>
    internal static DeckType[] TakenAreas(AbilityCardFilter filter) =>
    [
        .. filter.Areas.Select(AbilitySelectorEvaluation.AreaType),
        .. filter.Areas.Contains(AbilitySearchArea.YourDeck)
            ? new[] { DeckType.DiscardPile, DeckType.EncounterDeck, DeckType.EncounterDiscardPile, DeckType.DealtEncounterCardsDeck } : [],
        .. filter.Areas.Contains(AbilitySearchArea.EncounterDeck) ? new[] { DeckType.EncounterDiscardPile } : [],
    ];

    private static IEnumerable<Card> OutOfPlayCandidates(
        AbilityCardFilter filter, AbilityQueryContext context, IEnumerable<AbilitySearchArea> areas, int? top = null)
    {
        int except = Excluded(filter, context);
        int you = filter.OwnedByYou ? AbilityCardQueries.Resolver(context) : -1;
        return areas.SelectMany(area => AbilitySelectorEvaluation.AreaCards(context.World, Player(filter, area, context), area)
                .TakeLast(top ?? int.MaxValue))
            .Where(card => Places.CanAffect(context.World, context.Source, card))
            .Where(card => card.ObjectId != except && Printed(filter, card, context.World)
                && (!filter.OwnedByYou || card.Owner == you));
    }

    /// <summary>Whether a card that a projected step puts into one of the filter's open areas meets the filter there.</summary>
    internal static bool KeepsOutsidePlay(AbilityCardFilter filter, Card card, AbilityQueryContext context) =>
        Places.CanAffect(context.World, context.Source, card)
        && card.ObjectId != Excluded(filter, context) && Printed(filter, card, context.World)
        && (!filter.OwnedByYou || card.Owner == AbilityCardQueries.Resolver(context))
        && HasTraits(filter, card, context.World);

    // A player's own area is the resolving player's; an encounter area names no player.
    internal static int Player(AbilityCardFilter filter, AbilitySearchArea area, AbilityQueryContext context) =>
        area is AbilitySearchArea.YourHand or AbilitySearchArea.YourDeck or AbilitySearchArea.YourDiscardPile
            ? AbilityCardQueries.Resolver(context) : context.Player;

    /// <summary>The cards a projected board selects: the live board less what left, with what entered.</summary>
    /// <remarks>
    /// A projection records that a card entered play but not where, so it cannot say who controls it.
    /// A filter on control that an entering card would otherwise meet refuses rather than guess. It
    /// does record whom a minion engages, so engagement is read from it where it says.
    /// </remarks>
    internal static List<Card> Projected(
        AbilityCardFilter filter, AreaProjectionState state, AbilityAdmissionContext context)
    {
        if (filter.OutOfPlay) return AbilityOpenAreaProjection.Cards(filter, state, context.Query);
        int except = Excluded(filter, context.Query);
        var entered = state.Entered.Select(id => context.World.Cards[id])
            .Where(card => !state.Departed.Contains(card.ObjectId) && card.ObjectId != except
                && Printed(filter, card, context.World)
                && (!filter.OwnedByYou || card.Owner == AbilityCardQueries.Resolver(context.Query)))
            .ToList();
        if (filter.ReadsControl && entered.Count > 0)
            throw new RulesNotImplementedException(
                $"'{context.Source.FaceId}' selects by control a card a projected step puts into play");
        var unengaged = filter with { EngagedWith = null };
        int engaged = EngagedPlayer(filter, context.Query);
        return [.. AbilityProjectedFaces.Turned(filter, state, context,
                Board(unengaged, context.Query).Where(card => !state.Departed.Contains(card.ObjectId)))
            .Concat(entered).DistinctBy(card => card.ObjectId)
            .Where(card => !filter.ReadsEngagement
                || state.EngagedWith.GetValueOrDefault(card.ObjectId, EngagedWith(card)) == engaged)
            .Where(card => ProjectedTraits(filter, card, state, context))];
    }

    /// <summary>Whether a traced candidate meets the filter on the traced board.</summary>
    /// <remarks>
    /// A villain is in play in the trace when it is the stage the trace has in play, which may be one a
    /// projected defeat revealed from the villain deck. A minion the trace engages with a player is in
    /// play (rr:engage.2), wherever the live board still holds it.
    /// </remarks>
    internal static bool TraceMatches(AbilityCardFilter filter, Card candidate, AbilitySelectorTraceContext trace) =>
        filter.OutOfPlay ? Open(filter, trace.Cast.Context.Query).Contains(candidate) : TraceInPlay(candidate, trace)
        && candidate.ObjectId != Excluded(filter, trace.Cast.Context.Query)
        && Printed(filter, candidate, trace.Cast.World)
        && TracePlayers(filter, candidate, trace)
        && TraceTraits(filter, candidate, trace);

    private static bool TraceInPlay(Card candidate, AbilitySelectorTraceContext trace) =>
        CardKinds.IsVillain(EffectiveCards.Kind(candidate, trace.Cast.World.Facts))
            ? trace.EncounterStages is { } stages
                ? stages.Values.Contains(candidate.ObjectId)
                : candidate.ObjectId == trace.CurrentVillain
            : DeckTypes.IsInPlay(candidate.Area.Type) || trace.Engagement.ContainsKey(candidate.ObjectId);

    private static bool TracePlayers(AbilityCardFilter filter, Card candidate, AbilitySelectorTraceContext trace)
    {
        if (filter.ReadsEngagement && !TraceEngaged(filter, candidate, trace)) return false;
        if (!filter.ControlledByYou && !filter.OwnedByYou) return true;
        int you = AbilityInitiationPrimitives.Resolver(trace.Cast);
        return (!filter.ControlledByYou || TraceController(candidate, trace) == you)
            && (!filter.OwnedByYou || candidate.Owner == you);
    }

    // The trace names the engaged player as the live board does: the resolver, or the chosen player.
    private static bool TraceEngaged(AbilityCardFilter filter, Card candidate, AbilitySelectorTraceContext trace) =>
        AbilityRepeatedSelectorTrace.TraceEngagedWith(candidate,
            AbilityInitiationPrimitives.Seat(filter.EngagedWith!.Value, trace.Cast), trace.Engagement);

    private static bool TraceTraits(AbilityCardFilter filter, Card candidate, AbilitySelectorTraceContext trace) =>
        (filter.Trait is null || TraceHasTrait(candidate, filter.Trait, trace))
        && (filter.NotTrait is null || !TraceHasTrait(candidate, filter.NotTrait, trace));

    /// <summary>Every card a trace could find meeting the filter's printed criteria.</summary>
    /// <remarks>
    /// The board in play, and a minion out of play, which a traced step can put into play engaged
    /// with a player (rr:engage.2); <see cref="TraceMatches"/> keeps it only once the trace says so.
    /// </remarks>
    internal static IEnumerable<Card> TraceCandidates(AbilityCardFilter filter, AbilityAdmissionScope cast) =>
        filter.OutOfPlay ? Open(filter, cast.Context.Query) : cast.World.Areas.SelectMany(area => area.Cards)
            .Where(card => (DeckTypes.IsInPlay(card.Area.Type) || EffectiveCards.Kind(card, cast.World.Facts) == CardKind.Minion)
                && Printed(filter, card, cast.World));

    /// <summary>Whether membership can change while an ability resolves, so a trace must follow it.</summary>
    /// <remarks>
    /// Control moves with a card's placement, a minion can engage another player, traits can be gained,
    /// and a villain's stage can be replaced by the next; a kind or title does not otherwise change.
    /// A trace follows none of these outside play: it reads an open area as the board holds it.
    /// </remarks>
    internal static bool MembershipCanChange(AbilityCardFilter filter) =>
        !filter.OutOfPlay && (filter.ReadsControl || filter.ReadsEngagement || filter.ReadsTraits || MaySelectVillain(filter));

    /// <summary>Whether the filter can keep a villain, whose stages a projected defeat can replace.</summary>
    internal static bool MaySelectVillain(AbilityCardFilter filter) =>
        !filter.OutOfPlay && (filter.Kinds.IsEmpty || filter.Kinds.Contains(CardKind.EncounterVillain));

    /// <summary>Whether the filter keeps the current villain now, so a trace may follow it to its next stage.</summary>
    internal static bool CanTrackVillain(AbilityCardFilter filter, Card current, AbilityAdmissionScope cast) =>
        MaySelectVillain(filter) && Live(filter, cast.Context.Query).Contains(current);

    /// <summary>True when the villain stage a projected defeat reveals meets the filter on its printed criteria alone.</summary>
    /// <returns>Null otherwise, and the trace counts what it selects instead.</returns>
    internal static bool? KeepsNextVillain(AbilityCardFilter filter, Card next, World world) =>
        MaySelectVillain(filter) && !filter.ReadsResolver && !filter.ReadsChosenPlayer && !filter.ReadsTraits
            && filter.Except is null && Printed(filter, next, world)
            ? true : null;

    /// <summary>Whether a player's change of form can change membership (rr:form-change-form).</summary>
    internal static bool ReadsForm(AbilityCardFilter filter) =>
        filter.Kinds.Contains(CardKind.Hero) || filter.Kinds.Contains(CardKind.AlterEgo);

    private static bool Printed(AbilityCardFilter filter, Card card, World world) =>
        Printed(filter, EffectiveCards.Kind(card, world.Facts), EffectiveCards.Title(card, world.Facts));

    /// <summary>Whether a card of this kind and title meets the filter's kind and title criteria.</summary>
    internal static bool Printed(AbilityCardFilter filter, CardKind kind, string title) =>
        (filter.Kinds.IsEmpty || filter.Kinds.Any(kept => Keeps(kept, kind)))
        && (filter.Title is null || string.Equals(title, filter.Title, StringComparison.Ordinal));

    // pack:mc56:leaders: a leader functions as a villain. rr:player-side-scheme.5: "side schemes"
    // include player side schemes.
    private static bool Keeps(CardKind kept, CardKind kind) => kept switch
    {
        CardKind.EncounterVillain => CardKinds.IsVillain(kind),
        CardKind.EncounterSideScheme => kind is CardKind.EncounterSideScheme or CardKind.PlayerSideScheme,
        _ => kind == kept,
    };

    // rr:player-s-play-area.3: a minion engaged with a player is in that player's play area.
    private static int EngagedWith(Card card) =>
        card.Area.Type == DeckType.EngagedEnemiesArea && card.Area.PlayArea.IsPlayers ? card.Area.PlayArea.Player : -1;

    private static int EngagedPlayer(AbilityCardFilter filter, AbilityQueryContext context) => filter.EngagedWith switch
    {
        null => -1,
        AbilityPlayer.You => AbilityCardQueries.Resolver(context),
        _ => AbilityCardQueries.ChosenPlayer(context).Owner,
    };

    private static bool HasTraits(AbilityCardFilter filter, Card card, World world) =>
        (filter.Trait is null || Traits.Has(world, card, filter.Trait, world.Facts))
        && (filter.NotTrait is null || !Traits.Has(world, card, filter.NotTrait, world.Facts));

    private static bool ProjectedTraits(
        AbilityCardFilter filter, Card card, AreaProjectionState state, AbilityAdmissionContext context) =>
        (filter.Trait is null || state.HasTrait(context, card, filter.Trait))
        && (filter.NotTrait is null || !state.HasTrait(context, card, filter.NotTrait));

    private static bool TraceHasTrait(Card candidate, string trait, AbilitySelectorTraceContext trace) =>
        AbilityRepeatedCharacteristicTrace.TraceHasTrait(candidate, trait, trace.Cast, trace.Discarded, trace.Traits);

    // A player card is controlled by the player whose play area holds it, which a trace may have moved.
    private static int TraceController(Card candidate, AbilitySelectorTraceContext trace) =>
        CardControl.IsPlayerCard(trace.Cast.World.Facts, candidate)
            ? AbilityRepeatedSelectorTrace.TracePlayAreaPlayer(candidate, trace.Engagement)
            : CardControl.ControllerOf(trace.Cast.World, candidate);

    private static int Excluded(AbilityCardFilter filter, AbilityQueryContext context) =>
        filter.Except is { } binding && AbilityCardQueries.Named(binding, context) is { } card ? card.ObjectId : -1;
}

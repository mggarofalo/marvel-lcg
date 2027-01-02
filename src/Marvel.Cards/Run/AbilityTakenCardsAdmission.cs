using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;

namespace Marvel.Cards.Run;

/// <summary>How many cards a deck top, a random selection or a selection outside play can yield, from public facts only.</summary>
/// <remarks>
/// The check reads only public facts: how many cards a hand or a deck holds, which
/// villain a selection names, and the cards of an open area. It never reads a hidden
/// card and never draws.
/// </remarks>
internal static class AbilityTakenCardsAdmission
{
    /// <summary>Whether an action that takes the selection's cards reads them itself, when it takes them.</summary>
    /// <remarks>
    /// A deck top and a random hand card are unknown until taken; a taken selection outside play may
    /// read a deck, and the take reads it once, whichever areas it names (rr:search).
    /// </remarks>
    internal static bool ReadOnTake(AbilityCardSelection cards) =>
        cards is AbilityCardSelection.TopOf or AbilityCardSelection.AtRandom
            or AbilityCardSelection.Filtered { Filter.OutOfPlay: true };

    /// <summary>Whether no analysis but the take may read the selection's cards.</summary>
    /// <remarks>
    /// A deck top, a random hand card and the cards of a hidden area (rr:search). A selection that
    /// names only open areas outside play is public, and a choice among its cards reads it as a
    /// choice of target does (rr:choose-game-element.2).
    /// </remarks>
    internal static bool Hidden(AbilityCardSelection cards) =>
        cards is AbilityCardSelection.TopOf or AbilityCardSelection.AtRandom
            or AbilityCardSelection.Filtered { Filter.ReadsHiddenArea: true };

    /// <summary>Whether the take's source is a deck that a card selection names: a villain's own deck.</summary>
    internal static bool NamesCard(AbilityCardSelection cards) =>
        cards is AbilityCardSelection.TopOf { Deck: AbilityDeck.VillainDeckOf };

    /// <summary>Whether the reveal or discard <paramref name="effect"/> would take a card on the current board.</summary>
    internal static bool HasCards(AbilityEffect effect, AbilityAdmissionScope cast) =>
        Available(AbilityTakenCards.Taken(effect) ?? throw new InvalidOperationException("Not a take"), cast) > 0;

    /// <summary>How many cards a hidden selection asks for: a deck top is one card, and so is the card a reveal finds.</summary>
    internal static AbilityNumber Count(AbilityCardSelection cards) => cards switch
    {
        AbilityCardSelection.AtRandom random => random.Count,
        AbilityCardSelection.TopOf or AbilityCardSelection.Filtered => new AbilityNumber.Constant(1),
        _ => throw new InvalidOperationException("Not a deck top or random cards"),
    };

    /// <summary>How many cards a hidden selection can yield now.</summary>
    /// <param name="cards">The selection taken.</param>
    /// <param name="cast">The board the check reads.</param>
    /// <param name="each">Whether the action takes every card selected, rather than one.</param>
    internal static long Available(AbilityCardSelection cards, AbilityAdmissionScope cast, bool each = false) => cards switch
    {
        AbilityCardSelection.TopOf { Deck: AbilityDeck.Yours } =>
            Math.Min(1, cast.World.Seats[Seat(AbilityPlayer.You, cast)].Deck.Cards.Count),
        // rr:encounter-deck.1: an empty encounter deck is reset before its top card is taken.
        AbilityCardSelection.TopOf { Deck: AbilityDeck.Encounter } => 1,
        AbilityCardSelection.TopOf { Deck: AbilityDeck.VillainDeckOf villain } =>
            AbilitySelectedDeckReveal.HasTarget(villain, cast) ? 1 : 0,
        // pack:mc10:side-scheme-deck: an empty side-scheme deck is reset from its discard pile.
        AbilityCardSelection.TopOf { Deck: AbilityDeck.Auxiliary } auxiliary =>
            Math.Min(1, Areas(auxiliary).Sum(type =>
                cast.World.Areas.Where(area => area.Type == type).Sum(area => area.Cards.Count))),
        // The declared deck's insert refills it from its discard pile, with no penalty.
        AbilityCardSelection.TopOf { Deck: AbilityDeck.Declared declared } =>
            Math.Min(1, AbilityDeclaredAreas.Reachable(cast.World, declared.Area)),
        AbilityCardSelection.AtRandom random => Amount(random.Count, cast) is var count and > 0
            ? Seats(random.Players, cast).Sum(seat => Math.Min(count, cast.World.Seats[seat].Hand.Cards.Count)) : 0,
        AbilityCardSelection.Filtered selected => OneStays(selected.Filter, cast, each)
            ? AbilityCardFilterAreas.MayTake(selected.Filter, cast.Context.Query, each) : 0,
        _ => throw new InvalidOperationException("Not a deck top or random cards"),
    };

    // A take of one card names the only match in its open areas. When an earlier step or the
    // payment may change what those areas hold, the board cannot say which card that will be,
    // and the check raises rather than guess; a take of each card takes whatever is there.
    private static bool OneStays(AbilityCardFilter filter, AbilityAdmissionScope cast, bool each) =>
        each || AbilityCardFilterAreas.OpenAreasRead(filter).ToHashSet() is not { Count: > 0 } areas
        || AbilityRuntimeQueries.SingularAreaQueryIsStable(areas, cast.Context);

    /// <summary>The areas a hidden take reads, or its deck's empty-deck rule changes.</summary>
    /// <remarks>
    /// <c>rr:player-deck.1</c>: an emptied player deck is rebuilt from its discard pile
    /// and its player deals themself an encounter card.
    /// </remarks>
    internal static DeckType[] Areas(AbilityCardSelection cards) => cards switch
    {
        AbilityCardSelection.TopOf { Deck: AbilityDeck.Yours } => [DeckType.PlayerDeck, DeckType.DiscardPile,
            DeckType.EncounterDeck, DeckType.EncounterDiscardPile, DeckType.DealtEncounterCardsDeck],
        AbilityCardSelection.TopOf { Deck: AbilityDeck.Auxiliary { Kind: AuxiliaryDeckKind.ExperimentalWeapons } } =>
            [DeckType.ExperimentalWeaponsDeck],
        AbilityCardSelection.TopOf { Deck: AbilityDeck.Auxiliary } => [DeckType.SideSchemeDeck, DeckType.SideSchemeDiscardPile],
        AbilityCardSelection.TopOf { Deck: AbilityDeck.Declared declared } => AbilityDeclaredAreas.TakenTypes(declared.Area),
        AbilityCardSelection.TopOf => [DeckType.EncounterDeck, DeckType.EncounterDiscardPile],
        AbilityCardSelection.Filtered selected => AbilityCardFilterAreas.TakenAreas(selected.Filter),
        _ => [DeckType.HandsArea],
    };

    /// <summary>The targets of a reveal or discard that takes a deck top or random cards.</summary>
    /// <remarks>
    /// A discard and a reveal from a villain's deck affect a card only while there is
    /// one to take. Ruling 304a4798e0b453b4: an encounter choice must be an option the
    /// player can fully resolve (<c>rr:choose-option.1</c>). A reveal from a deck no card
    /// names, the encounter deck or an auxiliary deck, has no target, which is our choice.
    /// A reveal of a card outside play has none either, and resolves only while an open area holds
    /// it: the loader lets it read no deck.
    /// </remarks>
    internal static TargetLegality Legality(AbilityEffect effect, AbilityAdmissionScope cast) => effect switch
    {
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Reveal, Selection: AbilityCardSelection.Filtered } =>
            HasCards(effect, cast) ? TargetLegality.None : TargetLegality.Invalid,
        // A declared deck with no card, and none in a discard pile to refill it, gives nothing to
        // reveal (rr:move.2), so the reveal resolves only while one holds a card.
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Reveal, Selection: AbilityCardSelection.TopOf { Deck: AbilityDeck.Declared } } =>
            HasCards(effect, cast) ? TargetLegality.None : TargetLegality.Invalid,
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Reveal } when !AbilityTakenCards.RevealsNamedDeck(effect) =>
            TargetLegality.None,
        _ => HasCards(effect, cast) ? TargetLegality.Valid : TargetLegality.Invalid,
    };
}

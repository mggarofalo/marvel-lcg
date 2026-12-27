using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityEffectStructure;

namespace Marvel.Cards.Run;

/// <summary>The areas an effect record may write, as its admission row states them.</summary>
/// <remarks>
/// Each rule answers whether the effect may change any area the query names, read from the
/// board before the effect resolves. A rule may answer more than the effect then changes;
/// it may never answer less, and the soundness harness holds every generated program to
/// that.
/// </remarks>
internal static class AbilityAreaWrites
{
    /// <summary>The effect moves no card between areas.</summary>
    internal static bool Nothing(AbilityEffect node, AbilityAreaMutationQuery query) => false;

    /// <summary>The effect may change any area.</summary>
    /// <remarks>
    /// The sound answer when what moves depends on card text or an outcome that is only known
    /// once the effect resolves: a played card, an attack, a surge, a released or set-up deck.
    /// </remarks>
    internal static bool Anything(AbilityEffect node, AbilityAreaMutationQuery query) => query.Queried.Count > 0;

    /// <summary>A sequence or simultaneous group, traced step by step.</summary>
    internal static bool Ordered(AbilityEffect node, AbilityAreaMutationQuery query) => query.OrderedChange(node);

    /// <summary>The effect writes what any of its resolution children writes.</summary>
    internal static bool Children(AbilityEffect node, AbilityAreaMutationQuery query) =>
        ResolutionChildren(node).Any(query.MayChange);

    /// <summary>The effect writes what it writes first, or what follows it writes on the board that leaves.</summary>
    internal static bool Dependent(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.DependentChange((AbilityEffect.Dependent)node);

    /// <summary>The effect writes what its body writes.</summary>
    internal static bool Body(AbilityEffect node, AbilityAreaMutationQuery query) => query.MayChange(EffectBody(node));

    /// <summary>A choice of options writes what any option writes.</summary>
    internal static bool Options(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.OptionChange((AbilityEffect.Choose)node);

    /// <summary>A card choice writes what its body writes, for each card it may choose.</summary>
    internal static bool ChosenBody(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.ChosenBodyChange((AbilityEffect.ChooseCard)node);

    /// <summary>The effect writes what a branch it can reach writes.</summary>
    internal static bool Branches(AbilityEffect node, AbilityAreaMutationQuery query) => query.BranchChange(node);

    /// <summary>The effect writes what its body writes, once per repetition.</summary>
    internal static bool Repeated(AbilityEffect node, AbilityAreaMutationQuery query) => query.RepeatedChange(node);

    /// <summary>The effect writes what its body writes for any player it names.</summary>
    internal static bool PerPlayer(AbilityEffect node, AbilityAreaMutationQuery query) => query.EachPlayerChange(node);

    /// <summary>A draw takes from a player deck into a hand, and can empty and reset it.</summary>
    internal static bool Drawn(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.DrawChange(query.Repeated(((AbilityEffect.Draw)node).Count));

    /// <summary>A draw up to hand size takes at most a hand size from a player deck.</summary>
    internal static bool DrawnToHandSize(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.DrawChange(query.Repeated(query.Context.World.Seats.Max(seat =>
            PhaseEnd.HandSize(query.Context.World, seat, query.Context.World.Facts))));

    /// <summary>The effect takes from the encounter deck, which can reset and deal.</summary>
    internal static bool EncounterDeck(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.Includes(
            DeckType.EncounterDeck, DeckType.EncounterDiscardPile,
            DeckType.RevealingArea, DeckType.DealtEncounterCardsDeck);

    /// <summary>A bounded discard from a deck.</summary>
    /// <remarks>
    /// One from a player's deck can recover a card to hand or empty and reset that deck,
    /// moving the discard pile and dealing an encounter card.
    /// </remarks>
    internal static bool DiscardedUntil(AbilityEffect node, AbilityAreaMutationQuery query) =>
        node is AbilityEffect.DiscardUntil { From: AbilitySearchArea.YourDeck }
            ? query.Includes(
                DeckType.PlayerDeck, DeckType.DiscardPile, DeckType.HandsArea,
                DeckType.EncounterDeck, DeckType.EncounterDiscardPile,
                DeckType.RevealingArea, DeckType.DealtEncounterCardsDeck)
            : EncounterDeck(node, query);

    /// <summary>Engaging a player card can empty its deck and reset its discard pile.</summary>
    /// <remarks>That reset can also deal a card from the encounter deck.</remarks>
    internal static bool EngagedTop(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.Includes(
            DeckType.PlayerDeck, DeckType.DiscardPile, DeckType.EngagedEnemiesArea,
            DeckType.EncounterDeck, DeckType.EncounterDiscardPile,
            DeckType.RevealingArea, DeckType.DealtEncounterCardsDeck);

    /// <summary>A status card is made in the status area or leaves it.</summary>
    /// <remarks>
    /// rr:status-cards: "When a character is given a status card, take a status card of the
    /// specified type from the pool and place it on that character." The engine makes that card
    /// in the status area and puts a discarded one in the removed-from-game area; both are ours.
    /// </remarks>
    internal static bool StatusCards(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.Includes(DeckType.StatusArea, DeckType.RemovedArea);

    /// <summary>A card leaves a hand for a discard pile.</summary>
    internal static bool HandDiscard(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.Includes(DeckType.HandsArea, DeckType.DiscardPile);

    /// <summary>A player's matching hand cards go to their discard pile.</summary>
    internal static bool HandMatchesDiscarded(AbilityEffect node, AbilityAreaMutationQuery query) => HandDiscard(node, query);

    /// <summary>Cards discarded this way return from the discard pile to hand.</summary>
    internal static bool DiscardRecovered(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.Includes(DeckType.DiscardPile, DeckType.HandsArea);

    /// <summary>A discarded minion enters play engaged with the resolver.</summary>
    internal static bool Recruited(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.Includes(DeckType.EncounterDiscardPile, DeckType.EngagedEnemiesArea);

    /// <summary>One of the deck's top cards goes to hand and the rest to the discard pile or the deck bottom.</summary>
    /// <remarks>Taking them can empty the deck, as a draw can.</remarks>
    internal static bool TopChosenForHand(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.Includes(DeckType.DiscardPile)
        || query.DrawChange(query.Repeated(((AbilityEffect.ChooseTopForHand)node).Count));

    /// <summary>Discarded cards are shuffled into the deck.</summary>
    internal static bool DiscardShuffled(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.Includes(DeckType.DiscardPile, DeckType.PlayerDeck);

    /// <summary>The selected cards leave their areas for beneath a host.</summary>
    internal static bool StoredBeneath(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.CardsMove(((AbilityEffect.StoreBeneath)node).Cards, DeckType.BeneathCardsPile);

    /// <summary>The selected attachments leave their areas to attach to a host.</summary>
    internal static bool Attached(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.CardsMove(((AbilityEffect.AttachCards)node).Cards, DeckType.UpgradesArea);

    /// <summary>Paying discards resources from hand; not paying resolves the alternative.</summary>
    internal static bool PaidOrResolved(AbilityEffect node, AbilityAreaMutationQuery query) =>
        HandDiscard(node, query) || query.MayChange(((AbilityEffect.PayOrEffect)node).Otherwise);

    /// <summary>The source leaves its area to attach to a host.</summary>
    internal static bool AttachedSource(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.Includes(query.Context.Source.Area.Type, DeckType.UpgradesArea);

    /// <summary>Every other environment in play goes to the encounter discard pile.</summary>
    internal static bool EnvironmentsDiscarded(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.Includes(DeckType.EnvironmentArea, DeckType.EncounterDiscardPile);

    /// <summary>The searched areas, and what the search's then writes.</summary>
    internal static bool Searched(AbilityEffect node, AbilityAreaMutationQuery query) => query.SearchChange((AbilityEffect.Search)node);

    internal static bool Moved(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.MoveCardChange((AbilityEffect.MoveCard)node);

    /// <summary>The card leaves its area for play, where its own interrupt or response may answer its entry.</summary>
    internal static bool EnteredPlay(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.EntryMayBeAnswered(((AbilityEffect.PutIntoPlay)node).Card)
        || query.SelectedCardMoves(((AbilityEffect.PutIntoPlay)node).Card,
            DeckType.AlliesArea, DeckType.SupportsArea, DeckType.UpgradesArea,
            DeckType.EngagedEnemiesArea, DeckType.SideSchemesArea,
            DeckType.EnvironmentArea, DeckType.ObligationsArea, DeckType.VillainArea);

    /// <summary>Damage may defeat a character into a discard pile.</summary>
    internal static bool Damaged(AbilityEffect node, AbilityAreaMutationQuery query) => query.DamageCouldDiscard(node);

    internal static bool DamageMoved(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.MovedDamageCouldDiscard((AbilityEffect.MoveDamage)node);

    internal static bool IndirectlyDamaged(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.Includes(DeckType.DiscardPile);

    internal static bool ThreatRemoved(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.ThreatRemovalCouldDiscard((AbilityEffect.RemoveThreat)node);

    /// <summary>pack:mc11:game-areas: a card cannot affect another game area.</summary>
    /// <remarks>Moving a play area into a new one may change what any query reaches.</remarks>
    internal static bool GameAreaCreated(AbilityEffect node, AbilityAreaMutationQuery query) => Anything(node, query);

    internal static bool Discarded(AbilityEffect node, AbilityAreaMutationQuery query) =>
        AbilityTakenCards.Taken(node) is { } taken
            ? query.TakenCardsChange(node, taken)
            : query.SelectedCardMovesToDiscard(((AbilityEffect.CardAction)node).Selection);

    internal static bool EachDiscarded(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.SelectedCardMovesToDiscard(((AbilityEffect.CardAction)node).Selection);

    internal static bool Revealed(AbilityEffect node, AbilityAreaMutationQuery query) =>
        AbilityTakenCards.Taken(node) is { } taken
            ? query.TakenCardsChange(node, taken)
            : query.SelectedCardMoves(((AbilityEffect.CardAction)node).Selection, DeckType.RevealingArea);

    internal static bool ActiveCounterMoved(AbilityEffect node, AbilityAreaMutationQuery query) =>
        query.Queried.Contains(DeckType.VillainArea);
}

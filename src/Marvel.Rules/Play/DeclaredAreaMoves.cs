using Marvel.Rules.Events;
using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>What happens to a card at a place setup data declares.</summary>
/// <remarks>
/// Every procedure here is decided by the declaration's facts and never by its
/// id. The event verbs are the engine's choice.
/// </remarks>
public static class DeclaredAreaMoves
{
    /// <summary>Puts a card on top of a declared area.</summary>
    /// <remarks>
    /// <para>
    /// A declared area is out of play, so a card entering one from play leaves
    /// play. <c>rr:leaves-play.1</c>: "there is no memory of its previous
    /// state"; <c>rr:leaves-play.2</c> discards its attachments and boost cards
    /// and returns its tokens and status cards. A card entering from another
    /// out-of-play area changes only its face, which the kind of place decides;
    /// that is the engine's choice, since no rule covers the move. Its owner
    /// never changes (<c>rr:ownership-and-control</c>).
    /// </para>
    /// <para>
    /// A card entering a deck is not shuffled in here; the caller shuffles once
    /// after every card of one instruction has entered.
    /// </para>
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="card">The card entering.</param>
    /// <param name="id">The declared area's id.</param>
    /// <param name="trigger">What caused it, for the event stream.</param>
    /// <param name="verb">The semantic reason the card moved.</param>
    /// <param name="events">Where to record what moved.</param>
    /// <returns>Whether the card moved; a side scheme that cannot leave play stays where it is.</returns>
    public static bool Enter(
        World world, Card card, string id, string trigger, string verb, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(events);
        RefuseEntry(world, card, id);
        var from = card.Area;
        bool leavesPlay = DeckTypes.IsInPlay(from.Type);
        if (leavesPlay && !SideSchemeDeparture.Allowed(world, card))
        {
            return false;
        }

        var to = world.DeclaredArea(id);
        bool wasConcealed = DeckTypes.IsConcealedPile(from.Type) || !card.FaceUp;
        var ending = world.Effects.PreflightConstantsEnding(card);
        using var departure = ending.Begin();
        if (leavesPlay)
        {
            Discard.Attachments(world, card, trigger, events);
            Discard.ResetLeavingState(world, card, trigger, events);
        }

        World.MoveToTop(card, to);
        if (wasConcealed && card.FaceUp)
        {
            world.RecordInformation(InformationKind.Reveal);
        }

        events.Add(new CardsMoved(Places.Reference(from), Places.Reference(to),
            [new Landing(card.ObjectId, to.Cards.Count - 1)])
        {
            Trigger = trigger,
            Verb = verb,
        });
        ending.Complete(trigger, events);
        if (from.Host >= 0)
        {
            events.Add(new CardDetached(card.ObjectId, from.Host) { Trigger = trigger, Verb = verb });
        }

        // A deck is refilled whenever it is empty beside a pile that is not:
        // the move may have emptied the deck it took from or filled a pile.
        Refill(world, from, trigger, events);
        Refill(world, to, trigger, events);

        if (leavesPlay)
        {
            // `rr:ally-limit` applies whenever the count is over the live
            // limit, and a card that leaves play can lower a player's limit.
            foreach (int player in world.PlayerOrder)
            {
                CardEntry.CheckAllyLimit(world, world.Facts, player);
            }
        }

        return true;
    }

    /// <summary>Shuffles a declared deck on the game's one random stream.</summary>
    /// <param name="world">The board.</param>
    /// <param name="id">The declared deck's id.</param>
    /// <param name="trigger">What caused it, for the event stream.</param>
    /// <param name="events">Where to record the new order.</param>
    public static void Shuffle(World world, string id, string trigger, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(events);
        Shuffle(world, Deck(world, id), trigger, events);
    }

    /// <summary>Takes the top card of a declared deck, refilling the deck from its discard pile around the take.</summary>
    /// <remarks>
    /// The taken card is off the deck's list and the caller places it. A deck
    /// with no card to give, after refilling, answers null; there is no penalty.
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="id">The declared deck's id.</param>
    /// <param name="trigger">What caused it, for the event stream.</param>
    /// <param name="events">Where to record a refill.</param>
    public static Card? TakeTop(World world, string id, string trigger, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(events);
        var deck = Deck(world, id);
        Refill(world, deck, trigger, events);
        var card = deck.TakeTop();
        Refill(world, deck, trigger, events);
        return card;
    }

    /// <summary>Shuffles a declared discard pile into its empty deck.</summary>
    /// <remarks>
    /// <c>pack:mc10:side-scheme-deck</c>: "If the side-scheme deck is ever
    /// empty, shuffle the side-scheme discard pile into the side-scheme deck.
    /// There is no penalty for doing this." <c>pack:mc08:the-invocation-deck</c>
    /// says the same of its deck ("shuffle the Invocation discard pile back
    /// into the Invocation deck. There is no penalty for doing this."), so
    /// every declared deck that has a discard pile refills this way. A deck
    /// whose insert states a penalty is not one this declaration can describe.
    /// The pile's cards enter bottom first and the deck is shuffled once.
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="area">The declared deck or its discard pile.</param>
    /// <param name="trigger">What caused it, for the event stream.</param>
    /// <param name="events">Where to record what moved.</param>
    /// <returns>Whether the pile was shuffled into the deck.</returns>
    public static bool Refill(World world, Area area, string trigger, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(area);
        ArgumentNullException.ThrowIfNull(events);
        if (area.DeclaredId is not { } id || world.AreaDeclarations().Find(id) is not { } brought
            || brought.Declaration.DiscardPile is not { } paired)
        {
            return false;
        }

        var deck = world.DeclaredArea(brought.Declaration.Id);
        var pile = world.DeclaredArea(paired.Id);
        if (deck.Cards.Count > 0 || pile.Cards.Count == 0)
        {
            return false;
        }

        foreach (var card in pile.Cards.ToArray())
        {
            World.MoveToTop(card, deck);
            events.Add(new CardsMoved(Places.Reference(pile), Places.Reference(deck),
                [new Landing(card.ObjectId, deck.Cards.Count - 1)])
            {
                Trigger = trigger,
                Verb = "Reset",
            });
        }

        Shuffle(world, deck, trigger, events);
        return true;
    }

    /// <summary>The declared discard pile that takes a discarded card, or null when none does.</summary>
    /// <remarks>
    /// Read from the declarations, so a pile takes its cards whether or not its
    /// deck has been reached yet. An identity's pile takes only cards that
    /// identity's player owns; that is the engine's choice.
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="card">The card being discarded.</param>
    internal static Area? DiscardPileFor(World world, Card card)
    {
        string? found = null;
        foreach (var brought in world.AreaDeclarations().All)
        {
            if (brought.Declaration.DiscardPile is not { } pile || !pile.Receives.Matches(world.Facts, card)
                || (brought.Seat >= 0 && brought.Seat != card.Owner))
            {
                continue;
            }

            found = found is null
                ? pile.Id
                : throw new RulesNotImplementedException(
                    $"discarded card '{card.FaceId}' is taken by two declared discard piles, '{found}' and '{pile.Id}'");
        }

        return found is null ? null : world.DeclaredArea(found);
    }

    private static Area Deck(World world, string id)
    {
        var area = world.DeclaredArea(id);
        return area.Type == DeckType.DeclaredDeck
            ? area
            : throw new ArgumentException($"declared area '{id}' is not a deck", nameof(id));
    }

    private static void Shuffle(World world, Area deck, string trigger, List<GameEvent> events)
    {
        world.Shuffle(deck);
        events.Add(new AreaReordered(Places.Reference(deck), [.. deck.Cards.Select(card => card.ObjectId)])
        {
            Trigger = trigger,
            Verb = "Shuffle",
        });
    }

    private static void RefuseEntry(World world, Card card, string id)
    {
        // `rr:double-sided-card.1`: "When a double-sided card would enter an
        // out-of-play area other than the victory display or set-aside area, it
        // is removed from the game." Ruling 132025e1a22ea4f0 lets card text that
        // names the place take precedence ("a case of the Golden Rule"). The two
        // give different boards and neither names a declared area.
        if (card.Faces.Count > 1)
        {
            throw new RulesNotImplementedException(
                $"double-sided card '{card.FaceId}' would enter the declared area '{id}' (rr:double-sided-card.1)");
        }

        // The engine's choice: no insert puts one of these in a declared area.
        if (world.Facts.Kind(card.FaceId) is CardKind.Hero or CardKind.AlterEgo
            or CardKind.EncounterVillain or CardKind.MainScheme)
        {
            throw new RulesNotImplementedException(
                $"'{card.FaceId}' is an identity, villain or main scheme and would enter the declared area '{id}'");
        }
    }
}

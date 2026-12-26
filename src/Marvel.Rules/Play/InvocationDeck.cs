using System.Collections.Immutable;
using Marvel.Rules.Events;
using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>Doctor Strange's five physical Invocations and their separate lifecycle.</summary>
public sealed class InvocationDeck
{
    private static readonly ImmutableArray<string> Faces = ["09032", "09033", "09034", "09035", "09036"];
    private readonly World world;
    private readonly Card[] cards;
    private bool duringGame;

    private InvocationDeck(World world, int player, IReadOnlyList<Card> cards)
    {
        this.world = world;
        this.cards = [.. cards];
        Player = player;
        // Engine choice: reuse the existing digest zone names, with player ownership.
        Deck = world.AreaOf(DeckType.AdditionalDeck, PlayArea.Of(player), cardOwner: player);
        Discard = world.AreaOf(DeckType.AdditionalDiscardPile, PlayArea.Of(player), cardOwner: player);
    }

    /// <summary>The player whose identity owns this deck.</summary>
    public int Player { get; }

    /// <summary>The bottom-first Invocation draw pile; only its top is public during play.</summary>
    public Area Deck { get; }

    /// <summary>The separate, faceup Invocation discard pile.</summary>
    public Area Discard { get; }

    /// <summary>The public top, or null until every player's mulligan has finished.</summary>
    public Card? PublicTop => duringGame && Deck.Cards.Count > 0 ? Deck.Cards[^1] : null;

    /// <summary>Validates, binds and separately shuffles the five set-aside physical cards.</summary>
    public static InvocationDeck Initialize(
        World world, int player, IReadOnlyList<Card> cards, string trigger, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentNullException.ThrowIfNull(events);
        ArgumentOutOfRangeException.ThrowIfNegative(player);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(player, world.Seats.Count);
        var seat = world.Seats[player];
        if (seat.InvocationDeck is not null || world.Areas.Any(area =>
                area.PlayArea == PlayArea.Of(player)
                && area.Type is DeckType.AdditionalDeck or DeckType.AdditionalDiscardPile))
            throw new InvalidOperationException("the player's additional deck areas are already initialized");
        ValidateIdentity(world, seat);
        ValidateCards(world, player, cards);
        var invocation = new InvocationDeck(world, player, cards);
        seat.InvocationDeck = invocation;
        // pack:mc08:the-invocation-deck: "shuffle all five ... Invocation cards together".
        foreach (var card in cards) Move(card, invocation.Deck, trigger, "Setup", events);
        invocation.Shuffle(trigger, events);
        return invocation;
    }

    /// <summary>Whether this bound physical card is the owned public top in its draw pile.</summary>
    public bool CanDiscardTop(Card card) => duringGame && cards.Contains(card)
        && card.Owner == Player && ReferenceEquals(card, PublicTop)
        && card.Area == Deck && Deck.Cards.Contains(card);

    /// <summary>Discards the exact current public top without touching the player deck.</summary>
    public void DiscardTop(Card card, string trigger, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(events);
        if (!CanDiscardTop(card))
            throw new ArgumentException("only this player's current public Invocation can be discarded", nameof(card));
        global::Marvel.Rules.Play.Discard.Card(world, card, trigger, events);
    }

    /// <summary>Places a resolving Invocation in the separate discard from wherever it is in its draw pile.</summary>
    public void DiscardResolved(Card card, string trigger, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(events);
        if (!duringGame || !cards.Contains(card))
            throw new ArgumentException("only this player's resolving Invocation can be discarded", nameof(card));
        // pack:mc08:the-invocation-deck: "After that card is resolved, it is placed in
        // a special discard pile". An interrupt inside the Special can shuffle the draw
        // pile it tops (09029 "Shuffle the Invocation card under here into the Invocation
        // deck" via rr:when-defeated-abilities.1 and rr:interrupt.3), and "this card"
        // still names the same physical card (rr:referential-ability.step.1).
        // Eliminating Doctor Strange mid-Special removes this card, with the Invocation
        // deck and its discard pile, from the game (rr:player-elimination.step.5), and
        // the rest of the Special still resolves (rr:player-elimination.5). "A card that
        // has been removed from the game cannot reenter the game through any means"
        // (rr:removed-from-the-game.2), so the placement moves nothing.
        if (card.Area.Type == DeckType.RemovedArea) return;
        if (card.Area != Deck)
            throw new RulesNotImplementedException(
                $"resolving Invocation '{card.FaceId}' left its draw pile for {card.Area.Type} before placing itself");
        global::Marvel.Rules.Play.Discard.Card(world, card, trigger, events);
    }

    internal static InvocationDeck? ForCard(World world, Card card)
    {
        var invocation = world.Seats.Select(seat => seat.InvocationDeck)
            .FirstOrDefault(deck => deck is not null && deck.cards.Contains(card));
        if (invocation is not null && card.Owner != invocation.Player)
            throw new InvalidOperationException("an Invocation must retain its player's ownership");
        return invocation;
    }

    /// <summary>Return the resolved physical card from its discard or recycled deck.</summary>
    public void ReturnToTop(Card card, string trigger, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(events);
        if (!duringGame || !cards.Contains(card) || card.Owner != Player
            || card.Area != Discard && card.Area != Deck && card.Area.Type != DeckType.RemovedArea)
            throw new ArgumentException("only this player's resolved Invocation can return", nameof(card));
        // 09005's "Then, place it back on top of the Invocation deck" still resolves
        // after Doctor Strange is eliminated mid-Special (rr:player-elimination.5), but
        // elimination removed this card and its deck from the game
        // (rr:player-elimination.step.5), and a removed card "cannot reenter the game
        // through any means" (rr:removed-from-the-game.2), so nothing moves.
        if (card.Area.Type == DeckType.RemovedArea) return;
        // ruling:b07d53e12625ab23: expose/recycle before returning this same copy.
        // A recycled copy can occupy any position, so move it within its deck too.
        if (PublicTop is { } previous)
        {
            previous.TurnFaceDown();
            events.Add(new CardsFlipped([previous.ObjectId], false) { Trigger = trigger, Verb = "Conceal" });
        }
        Move(card, Deck, trigger, "Return", events);
        RefreshTop(trigger, events);
    }

    internal void BeginGame(string trigger, List<GameEvent> events)
    {
        duringGame = true;
        RefreshTop(trigger, events);
    }

    internal static void RefreshAfterMovement(World world, Card card, string trigger, List<GameEvent> events)
    {
        // pack:mc08:the-invocation-deck: "If the Invocation deck is ever empty,
        // shuffle the Invocation discard pile back into the Invocation deck."
        if (ForCard(world, card) is { } deck) deck.RefreshTop(trigger, events);
    }

    /// <summary>Shuffle a host's bound physical Invocations into their own deck.</summary>
    public static void ShuffleFromBeneath(World world, Card host, string trigger, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(events);
        if (!world.Cards.Contains(host) || !DeckTypes.IsInPlay(host.Area.Type))
            throw new ArgumentException("return requires this world's in-play host", nameof(host));
        var stored = BeneathCards.Of(world, host);
        if (stored.Count == 0) return;
        var deck = ForCard(world, stored[0]);
        if (deck is null || !deck.duringGame
            || stored.Any(card => !ReferenceEquals(ForCard(world, card), deck)))
            throw new ArgumentException("stored cards must belong to one bound Invocation deck", nameof(host));
        // Printed return instructions run before the host's departure. Validation
        // precedes all movement, concealment and random consumption.
        if (deck.PublicTop is { } top)
        {
            top.TurnFaceDown();
            events.Add(new CardsFlipped([top.ObjectId], false) { Trigger = trigger, Verb = "Conceal" });
        }
        foreach (var card in stored)
        {
            Move(card, deck.Deck, trigger, "Shuffle_Into", events);
            events.Add(new CardDetached(card.ObjectId, host.ObjectId) { Trigger = trigger, Verb = "Return" });
        }
        // 09029: "Shuffle the Invocation card under here into the Invocation deck."
        deck.Shuffle(trigger, events);
        deck.RefreshTop(trigger, events);
    }

    internal void RefreshTop(string trigger, List<GameEvent> events)
    {
        // pack:mc08:the-invocation-deck: "If the Invocation deck is ever empty,
        // shuffle the Invocation discard pile back ... There is no penalty".
        if (Deck.Cards.Count == 0 && Discard.Cards.Count > 0)
        {
            foreach (var card in Discard.Cards.ToArray()) Move(card, Deck, trigger, "Reset", events);
            Shuffle(trigger, events);
        }
        if (!duringGame || Deck.Cards.Count == 0 || Deck.Cards[^1].FaceUp) return;
        var top = Deck.Cards[^1];
        top.TurnFaceUp();
        world.RecordInformation(InformationKind.Reveal);
        events.Add(new CardsFlipped([top.ObjectId], true)
        {
            Trigger = trigger,
            Verb = "Reveal",
            SubjectFaces = OccurrenceFaces.For(top),
            PublicFaces = OccurrenceFaces.For(top),
        });
    }

    private static void ValidateIdentity(World world, Seat seat)
    {
        var identity = seat.IdentityCard;
        if (identity is null || !world.Cards.Contains(identity) || identity.Owner != seat.Index
            || identity.Area != seat.Hero || identity.Faces.Count != 2
            || !identity.Faces.Contains("09001a") || !identity.Faces.Contains("09001b"))
            throw new ArgumentException("an Invocation deck requires this player's Doctor Strange identity");
    }

    private static void ValidateCards(World world, int player, IReadOnlyList<Card> cards)
    {
        if (cards.Count != Faces.Length || cards.Distinct().Count() != Faces.Length)
            throw new ArgumentException("an Invocation deck requires five distinct physical cards", nameof(cards));
        foreach (var face in Faces)
        {
            if (cards.Count(card => card is not null && card.Faces.Count == 1 && card.FaceId == face) != 1)
                throw new ArgumentException("an Invocation deck requires exactly one of each printed Invocation", nameof(cards));
        }
        ValidateSources(world, player, cards);
    }

    private static void ValidateSources(World world, int player, IReadOnlyList<Card> cards)
    {
        foreach (var card in cards)
        {
            if (!world.Cards.Contains(card) || card.Owner != player || card.Area.Type != DeckType.AsideDeck
                || card.Area.PlayArea != PlayArea.Of(player) || !card.Area.Cards.Contains(card))
                throw new ArgumentException("Invocations must be this world's player-owned set-aside cards", nameof(cards));
        }
    }

    private static void Move(Card card, Area destination, string trigger, string verb, List<GameEvent> events)
    {
        var from = card.Area;
        World.MoveToTop(card, destination);
        events.Add(new CardsMoved(Places.Reference(from), Places.Reference(destination),
            [new Landing(card.ObjectId, destination.Cards.Count - 1)]) { Trigger = trigger, Verb = verb });
    }

    private void Shuffle(string trigger, List<GameEvent> events)
    {
        world.Shuffle(Deck);
        events.Add(new AreaReordered(Places.Reference(Deck), [.. Deck.Cards.Select(card => card.ObjectId)])
        { Trigger = trigger, Verb = "Shuffle" });
    }
}

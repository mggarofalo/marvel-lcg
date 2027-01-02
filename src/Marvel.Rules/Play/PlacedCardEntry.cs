using Marvel.Rules.Events;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>Owns the entry of a support or an upgrade that an effect puts into play.</summary>
/// <remarks>
/// <para>
/// rr:play-put-into-play: "Some abilities cause cards to be put into play. This bypasses the
/// need to pay the card's cost as well as any restrictions or prohibitions regarding playing
/// that card." So nothing here asks whether the card could be played. Where it enters, and
/// under whose control, is <see cref="PlayerCardPlacement.Candidates"/>.
/// </para>
/// <para>
/// rr:play-put-into-play.3: "A card that is put into play is not considered to have been
/// played", so the entry opens the enters-play window (rr:enters-play) and never the played one.
/// </para>
/// </remarks>
public static class PlacedCardEntry
{
    /// <summary>Whether the card is of a type this entry places.</summary>
    public static bool IsPlaced(World world, Card card) =>
        EffectiveCards.Kind(card, world.Facts) is CardKind.Support or CardKind.Upgrade;

    /// <summary>Whether the named player can put the card into play somewhere.</summary>
    /// <remarks>
    /// rr:play-put-into-play.1: a "[type] form only" card "can only be played or put into play by
    /// a player whose identity is in the specified form". That is the player putting it into
    /// play, also when another player will control it.
    /// </remarks>
    public static bool CanPut(World world, Card card, int entrySeat, int? stated)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(card);
        return Seated(world, entrySeat) && Seated(world, stated ?? entrySeat)
            && IsPlaced(world, card)
            && !DeckTypes.IsInPlay(card.Area.Type)
            && card.Area.Type != DeckType.RemovedArea
            && InForm(world, card, entrySeat)
            && PlayerCardPlacement.Candidates(world, card, entrySeat, stated).Count > 0;
    }

    private static bool Seated(World world, int player) => player >= 0 && player < world.Players;

    private static bool InForm(World world, Card card, int entrySeat) =>
        world.Facts.RequiredForm(card.FaceId) is not { } form
        || Forms.In(world, world.Seats[entrySeat], world.Facts, form);

    /// <summary>Put the card into play; false when it cannot enter and so stays where it is.</summary>
    /// <remarks>
    /// rr:unique-icon.4.1: "Any effect that attempts to do so has no effect", and rr:attach-to.3:
    /// a card that cannot be attached "remains in its prior state or game area". That a support
    /// with no player able to control it stays put likewise is ours. With one place the card
    /// enters there. With several the player putting it into play chooses, which is ours: the
    /// ruling says "you'd put the card ... into play", and that player is the one doing so.
    /// </remarks>
    public static bool Put(World world, Card card, int entrySeat, int? stated, string trigger,
        List<GameEvent> events, AllyEntryBinding? binding = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(events);
        if (!CanPut(world, card, entrySeat, stated)) return false;
        var request = new PlacedEntryRequest(card, entrySeat, stated, trigger, binding);
        var places = PlayerCardPlacement.Candidates(world, card, entrySeat, stated);
        if (places.Count == 1)
        {
            Enter(world, request, places[0], events);
            return true;
        }
        var choice = new PhaseStep(new PlacedEntryOperation(request), world.Agenda.Current?.Round ?? 0, 0,
            Subject: card.ObjectId, Seat: entrySeat, Plan: true);
        if (world.Agenda.Occurrence is { } occurrence) world.Agenda.ThenContinuation(choice, occurrence);
        else world.Agenda.Add(choice);
        return true;
    }

    internal static Prompt? Ask(World world, PhaseStep step, List<GameEvent> events)
    {
        var operation = step.Require<PlacedEntryOperation>();
        var request = operation.Request;
        if (!operation.MatchesPending)
            throw new RulesNotImplementedException("the card waiting to be put into play moved before its place was chosen");
        // The board may have changed while the question waited. What is left decides: nothing
        // enters with no place, and one place needs no answer.
        var places = CanPut(world, request.Card, request.EntrySeat, request.Stated)
            ? PlayerCardPlacement.Candidates(world, request.Card, request.EntrySeat, request.Stated) : [];
        if (places.Count == 0)
        {
            // An ability that goes on to refer to the card refers to it where it stayed.
            request.Binding?.Capture(request.Card);
            return null;
        }
        if (places.Count == 1)
        {
            Enter(world, request, places[0], events);
            return null;
        }
        var facts = world.Facts;
        string title = facts.Title(request.Card.FaceId);
        return new Prompt(request.EntrySeat, Question.Element, TimingPriority.Untimed, PlacedEntryOperation.Step,
            $"{world.Seats[request.EntrySeat].Name} chooses where {request.Card.FaceId} enters play", false,
            [.. places.Select(place => new Affordance(place.Names, "Put_Into_Play", place.Names, place.Controller,
                facts.Title(world.Cards[place.Names].FaceId))
            {
                Description = place.Host is null
                    ? $"Put {title} into play under {world.Seats[place.Controller].Name}'s control."
                    : $"Put {title} into play attached to {facts.Title(world.Cards[place.Names].FaceId)}, "
                        + $"under {world.Seats[place.Controller].Name}'s control.",
            })])
        {
            DisplayQuestion = $"Choose where {title} enters play",
            Description = $"{title} is put into play. Choose the place it enters; its cost is not paid.",
            ContextCardIds = [request.Card.ObjectId],
        };
    }

    internal static void Answer(World world, PhaseStep step, Decision input, List<GameEvent> events)
    {
        var request = step.Require<PlacedEntryOperation>().Request;
        var place = input.IsDecline ? null
            : PlayerCardPlacement.Candidates(world, request.Card, request.EntrySeat, request.Stated)
                .FirstOrDefault(candidate => candidate.Names == input.Affordance);
        if (place is null)
            throw new ArgumentException($"card {input.Affordance} was not offered as a place to enter play", nameof(input));
        Enter(world, request, place, events);
    }

    private static void Enter(World world, PlacedEntryRequest request, PlayerCardPlacement place, List<GameEvent> events)
    {
        var (card, _, _, trigger, binding) = request;
        var facts = world.Facts;
        var from = card.Area;
        int previous = from.PlayArea.IsPlayers ? from.PlayArea.Player : card.Owner;
        var into = place.Into(world, card);
        var (blankTransition, blankDeparture) = ContinuousBlankingEntry.Preflight(world.Effects, card, into);
        World.MoveToTop(card, into);
        using var blanking = ContinuousBlankingEntry.Begin(blankDeparture);
        events.Add(new CardsMoved(Places.Reference(from), Places.Reference(into),
            [new Landing(card.ObjectId, into.Cards.Count - 1)])
        { Trigger = trigger, Verb = "Put_Into_Play" });
        if (previous != place.Controller)
            events.Add(new ControlChanged(card.ObjectId, previous, place.Controller) { Trigger = trigger, Verb = "Put_Into_Play" });
        if (place.Host is { } host)
            events.Add(new CardAttached(card.ObjectId, host) { Trigger = trigger, Verb = "Put_Into_Play" });
        binding?.Capture(card);
        Reveal.EnterPlay(world, facts, card, events, abilities: world.CardPlayAbilities);
        ContinuousBlankingEntry.Complete(blankTransition, blankDeparture, trigger, events);
        CardEntry.Entered(world, card, place.Controller);
        CardEntry.Restricted(world, facts, world.Seats[place.Controller], card, events);
    }
}

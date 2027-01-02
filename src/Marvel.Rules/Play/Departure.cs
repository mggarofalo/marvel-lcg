using Marvel.Rules.Events;
using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>A card leaving the area it is in, with what leaving play brings — <c>rr:leaves-play</c>.</summary>
/// <remarks>
/// <para>
/// <c>rr:leaves-play.2</c>: "When a non-villain card leaves play: Discard each
/// card attached to or tucked under that card." A card that is not in play has
/// nothing of this to do, and only its move happens.
/// </para>
/// <para>
/// Engine choice: the order. The card's constants begin to end, its attachments
/// are discarded, its own leaving state is reset, it is placed, and then what its
/// constants held in force is settled. The Rules Reference makes these
/// simultaneous (<c>ruling:695437af4f9d0092</c>).
/// </para>
/// </remarks>
public static class Departure
{
    /// <summary>Moves a card out of its area, carrying out the named parts of leaving play if it is in play.</summary>
    /// <param name="world">The board.</param>
    /// <param name="card">The card that moves.</param>
    /// <param name="trigger">What caused it, for the event stream.</param>
    /// <param name="events">Where to record what happened.</param>
    /// <param name="place">Puts the card where it goes and records that move.</param>
    /// <param name="parts">Which parts of leaving play this move carries out.</param>
    public static void Leave(
        World world, Card card, string trigger, List<GameEvent> events, Action place,
        DepartureParts parts = DepartureParts.All)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(place);
        var ending = parts.HasFlag(DepartureParts.Constants) ? world.Effects.PreflightConstantsEnding(card) : null;
        using var departure = ending?.Begin();
        if (DeckTypes.IsInPlay(card.Area.Type))
        {
            if (parts.HasFlag(DepartureParts.Attachments)) Discard.Attachments(world, card, trigger, events);
            if (parts.HasFlag(DepartureParts.LeavingState)) Discard.ResetLeavingState(world, card, trigger, events);
        }

        place();
        ending?.Complete(trigger, events);
    }
}

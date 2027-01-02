using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>One card about to be placed into a discard pile from play.</summary>
/// <param name="Card">The card.</param>
/// <param name="Incarnation">The copy of it that was in play when the discard became imminent.</param>
/// <param name="Trigger">What caused the discard, for the event stream.</param>
/// <param name="Verb">The semantic reason the card moves.</param>
/// <param name="Subject">Its effective public name before movement, when required.</param>
public sealed record PendingDiscard(int Card, int Incarnation, string Trigger, string Verb, string? Subject)
{
    /// <summary>Whether a replacement may keep the card in play in place of this discard.</summary>
    /// <remarks>
    /// Engine choice: it is said by the caller that schedules the discard, and only
    /// by one that is complete when the card stays where it was. No rule or ruling
    /// says what a cost, a defeat, a limit or a leaving host leaves behind when its
    /// discard is replaced in place, so those discards do not say it.
    /// </remarks>
    public bool MayStay { get; init; }

    /// <summary>Whether this discard is still about to happen.</summary>
    /// <remarks>
    /// <c>rr:leaves-play.1</c>: a card that leaves play "becomes a new copy of that
    /// card". <c>rr:replacement-effect.1</c>: "the original effect is treated as if
    /// it did not occur". So a copy an interrupt moved out of play is not about to
    /// be discarded any more.
    /// </remarks>
    public bool Imminent(World world)
    {
        ArgumentNullException.ThrowIfNull(world);
        var card = world.Cards[Card];
        return card.Incarnation == Incarnation && DeckTypes.IsInPlay(card.Area.Type);
    }
}

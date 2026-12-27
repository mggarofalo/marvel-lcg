using Marvel.Rules.State;

namespace Marvel.Rules.Timing;

/// <summary>Captures what the participants of an occurrence look like as each of its windows opens.</summary>
/// <remarks>
/// <para>
/// rr:interrupt.3 resolves an interrupt "before that triggering condition resolves", and
/// rr:after makes a response answer "a game occurrence that just concluded", so a card that
/// enters play, or gains a trait a constant ability grants
/// only in play, is read by each window as it then stands. A participant that has left play
/// keeps its last capture (rr:leaves-play.1: it is "a new copy of the card", and the copy is
/// not the participant). Facts do not change while a window is open.
/// </para>
/// <para>
/// The capture points are the engine's choice. So is what stays frozen from the moment an
/// attack, thwart or threat occurrence is made: the kind, owner and controller of its actor
/// and target, which a change of control or form in the middle of the occurrence does not rewrite.
/// The subject carries no such earlier capture, so all of its facts are read here.
/// </para>
/// </remarks>
public static class OccurrenceRoleCapture
{
    /// <summary>Capture or refresh the subject, actor and target of an occurrence whose window is opening.</summary>
    public static void Refresh(World world, Occurrence occurrence)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(occurrence);
        if (Card(world, occurrence.Subject) is { } subject
            && (occurrence.SubjectFacts is not { Characteristics: { } known } || StillThatCopy(known, subject)))
            occurrence.SubjectFacts = Capture(world, subject);
        occurrence.ActorFacts = Refreshed(world, occurrence.ActorFacts);
        occurrence.TargetFacts = Refreshed(world, occurrence.TargetFacts);
    }

    /// <summary>One card's facts and characteristics as the board now has it.</summary>
    public static OccurrenceCard Capture(World world, Card card)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(card);
        return OccurrenceCard.Capture(card, world.Facts) with { Characteristics = Characteristics(world, card) };
    }

    /// <summary>The characteristics of a participant: those captured, else the board's while it is still that copy, else null.</summary>
    /// <remarks>A participant captured in play is that copy only while it stays in play as the same incarnation.</remarks>
    public static OccurrenceCharacteristics? Of(World world, OccurrenceCard participant)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(participant);
        if (participant.Characteristics is { } captured) return captured;
        return Card(world, participant.Card) is { } card && StillThatCopy(participant, card)
            ? Characteristics(world, card) : null;
    }

    private static OccurrenceCard? Refreshed(World world, OccurrenceCard? facts)
    {
        if (facts is null || Card(world, facts.Card) is not { } card) return facts;
        if (facts.Characteristics is { } known)
            return StillThatCopy(known, card) ? facts with { Characteristics = Characteristics(world, card) } : facts;
        return StillThatCopy(facts, card) ? facts with { Characteristics = Characteristics(world, card) } : facts;
    }

    private static bool StillThatCopy(OccurrenceCard facts, Card card) =>
        (facts.Incarnation is not { } incarnation || card.Incarnation == incarnation)
        && (!facts.InPlay || DeckTypes.IsInPlay(card.Area.Type));

    // A card captured in play is that copy while it stays in play as the same incarnation. One
    // captured outside play (an event, a treachery, a card about to enter) has no state to lose.
    private static bool StillThatCopy(OccurrenceCharacteristics known, Card card) =>
        !known.InPlay || DeckTypes.IsInPlay(card.Area.Type) && card.Incarnation == known.Incarnation;

    private static OccurrenceCharacteristics Characteristics(World world, Card card) => new(
        card.FaceId, EffectiveCards.Title(card, world.Facts), [.. Traits.Of(world, card, world.Facts)],
        DeckTypes.IsInPlay(card.Area.Type), card.Incarnation);

    private static Card? Card(World world, int id) => id >= 0 && id < world.Cards.Count ? world.Cards[id] : null;
}

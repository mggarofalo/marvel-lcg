using Marvel.Rules.Events;
using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>The discards of defeated cards that wait for a would-be-discarded window.</summary>
/// <remarks>
/// <c>rr:defeat.1</c>: a defeated card "is discarded". <c>rr:discard</c> makes
/// that discard from play the condition a "would be discarded" interrupt answers
/// (<c>rr:interrupt.3.1</c>).
/// </remarks>
internal static class DefeatedDiscards
{
    /// <summary>Moves cards defeated together, behind one ordering of their discards when an interrupt waits for any.</summary>
    /// <remarks>
    /// <para>
    /// <c>rr:discard.3</c>: "If multiple cards are discarded ... from play by a
    /// singular effect, place those cards in the appropriate discard pile in any
    /// order." Cards one removal defeats together are such cards.
    /// </para>
    /// <para>
    /// Engine choices: once an interrupt waits for one of them, every one that is
    /// a discard from play has a step, so they stay together and
    /// <see cref="CardDiscardOrder"/> settles their order; a card that goes to the
    /// Victory display or may not leave is moved at once, as it is unobserved.
    /// </para>
    /// </remarks>
    /// <returns>Whether any discard was scheduled behind its would-be-discarded window.</returns>
    internal static bool Move(
        World world, ICardFacts facts, IReadOnlyList<(Card Card, string Trigger)> defeated, List<GameEvent> events)
    {
        if (!defeated.Any(one => Watched(world, facts, one.Card, one.Trigger)))
        {
            foreach (var (card, trigger) in defeated) VictoryDisplay.MoveDefeatedCard(world, facts, card, trigger, events);
            return false;
        }
        List<PendingDiscard> pendings = [];
        foreach (var (card, trigger) in defeated)
        {
            if (Waiting(world, facts, card, trigger, events, together: true) is { } pending) pendings.Add(pending);
            else VictoryDisplay.MoveDefeatedCard(world, facts, card, trigger, events);
        }
        CardDiscarding.Schedule(world, pendings, completion: null, continuation: null);
        return pendings.Count > 0;
    }

    private static bool Watched(World world, ICardFacts facts, Card host, string trigger) =>
        SideSchemeDeparture.Allowed(world, host) && !Timing.Keywords.Has(world, host, "victory", facts)
        && CardDiscarding.Watched(world, host, trigger, "Defeat", Subject(host, facts)) is not null;

    private static string? Subject(Card host, ICardFacts facts) =>
        EffectiveCards.HasProfile(host) ? EffectiveCards.Title(host, facts) : null;

    // The defeated card's discard when it must wait: its Victory attachments have
    // then left, and nothing else has moved. Together: it waits because a card
    // defeated with it is watched.
    internal static PendingDiscard? Waiting(
        World world, ICardFacts facts, Card host, string trigger, List<GameEvent> events, bool together)
    {
        string? subject = Subject(host, facts);
        PendingDiscard? Discard() => together
            ? CardDiscarding.Candidate(world, host, trigger, "Defeat", subject)
            : CardDiscarding.Watched(world, host, trigger, "Defeat", subject);
        if (!SideSchemeDeparture.Allowed(world, host) || Timing.Keywords.Has(world, host, "victory", facts)
            || Discard() is null) return null;
        // rr:victory-x: a Victory card is placed "in the victory display instead
        // of its owner's discard pile", so no discard of it is attempted and it
        // leaves ahead of its host as it does unobserved. Each ends its own
        // constants as it goes; the scheduled discard ends the host's.
        VictoryDisplay.VictoryAttachments(world, VictoryDisplay.PreflightDefeatAttachments(world, facts, host), trigger, events);
        return Discard();
    }
}

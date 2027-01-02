using System.Collections.Immutable;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The attachment discards a card effect's move out of play must wait for.</summary>
/// <remarks>
/// <para>
/// <c>rr:leaves-play.2</c>: "When a non-villain card leaves play: Discard each
/// card attached to or tucked under that card." <c>rr:interrupt.3.1</c> puts an
/// observed "would" interrupt before each of those discards.
/// </para>
/// <para>
/// Engine choice: a move that finds such a discard moves nothing. The resolver
/// schedules the attachments' discards, each behind its own window, and then runs
/// the same instruction again, which finds the card without them.
/// </para>
/// </remarks>
internal static class AbilityHostedDiscards
{
    /// <summary>The watched attachment discards of the cards a move is about to take out of play, or null.</summary>
    /// <param name="leaving">The cards the instruction would move, in its order.</param>
    /// <param name="world">The board.</param>
    /// <param name="trigger">What caused the move, for the event stream.</param>
    internal static ImmutableArray<PendingDiscard>? Of(IEnumerable<Card> leaving, World world, string trigger)
    {
        var hosted = leaving
            .Where(card => DeckTypes.IsInPlay(card.Area.Type) && SideSchemeDeparture.Allowed(world, card))
            .SelectMany(card => CardDiscarding.Hosted(world, card, trigger) ?? [])
            .ToImmutableArray();
        return hosted.IsEmpty ? null : hosted;
    }

    /// <summary>The result of an instruction that moved nothing and runs again once these discards have resolved.</summary>
    internal static AbilityDeckAndRevealResult Waits(ImmutableArray<PendingDiscard> hosted) =>
        new(true, false, null, ImmutableDictionary<string, long>.Empty) { Discards = hosted, Repeats = true };
}

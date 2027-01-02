using Marvel.Rules.Events;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>Opens the would-be-discarded window in front of a discard from play that an ability observes.</summary>
/// <remarks>
/// <para>
/// <c>rr:discard</c>: "Discarding is the act of attempting to move a card from a
/// non-discard-pile play area to a discard pile." <c>rr:interrupt.3.1</c>:
/// "Interrupts that use the word 'would' resolve before its triggering condition
/// initiates, when that condition becomes imminent." <c>rr:replacement-effect</c>:
/// "when [triggering condition] would happen, do [replacement effect] instead."
/// </para>
/// <para>
/// Only a move from play into a discard pile is this condition
/// (<c>ruling:6c77632d95782198</c>): a discard from a hand or a deck, and a move
/// from play to anywhere else, open nothing.
/// </para>
/// <para>
/// Engine choice: each card has its own step and occurrence, and the step exists
/// only when an interrupt waits for it. An unobserved discard commits inline, so
/// content without such an ability keeps its events, agenda and decisions.
/// </para>
/// </remarks>
public static class CardDiscarding
{
    /// <summary>Engine spelling of the "when [a card] would be placed into a discard pile from play" triggering condition.</summary>
    public const string WouldDiscard = "WhenCardWouldBeDiscardedFromPlay";

    /// <summary>Engine name of the step that places a card whose window closed before its attachments were discarded.</summary>
    internal const string Placement = "PlaceDiscardedCard";

    /// <summary>The discard of this card that an interrupt waits for, or null when nothing waits or it is no such discard.</summary>
    /// <remarks>
    /// Null for a card that is not in play, that cannot be discarded from play, whose
    /// destination is not a discard pile, or whose copy's discard is already under
    /// way. The last is the engine's choice, resting on
    /// <c>rr:triggering-condition.1</c>: one copy's discard is one condition, so an
    /// interrupt that discards the copy again discards it there and then.
    /// <c>rr:leaves-play.2</c>: "Discard each card attached to or tucked under that
    /// card." A discard therefore also waits when an interrupt waits for the discard
    /// of a card attached to this one, whatever watches this card itself.
    /// </remarks>
    public static PendingDiscard? Watched(
        World world, Card card, string trigger, string verb = "Discard", string? subject = null) =>
        Candidate(world, card, trigger, verb, subject) is { } pending && Awaited(world, pending) ? pending : null;

    /// <summary>The discards from play among one instruction's cards when an interrupt waits for any of them, or null.</summary>
    /// <remarks>
    /// <c>rr:discard.3</c>: cards discarded "by a singular effect" go to their piles
    /// "in any order". Engine choice: once one card of the instruction is watched,
    /// every card of it that is such a discard has a step, so the instruction's
    /// discards stay together and in one order. A card the instruction names that
    /// is no discard from play is not in the list.
    /// </remarks>
    public static IReadOnlyList<PendingDiscard>? WatchedAmong(
        World world, IEnumerable<Card> cards, string trigger, string verb = "Discard")
    {
        ArgumentNullException.ThrowIfNull(cards);
        List<PendingDiscard> pendings = [];
        foreach (var card in cards)
            if (Candidate(world, card, trigger, verb, null) is { } pending) pendings.Add(pending);
        return pendings.Any(pending => Awaited(world, pending)) ? pendings : null;
    }

    /// <summary>The discards of the cards attached to a card in play, when an interrupt waits for any of them, or null.</summary>
    /// <remarks>
    /// <para>
    /// <c>rr:leaves-play.2</c>: "When a non-villain card leaves play: Discard each
    /// card attached to or tucked under that card." <c>ruling:695437af4f9d0092</c>:
    /// that is "carried out simultaneously with the card leaving play", so an
    /// attachment's discard is imminent only once its host is certain to leave.
    /// </para>
    /// <para>
    /// Engine choices: the attachments are discarded, each behind its own window,
    /// before the host is placed, which is the order an unobserved leaving uses; and
    /// once one attachment is watched every attachment that is such a discard has a
    /// step, as the cards of one instruction do. A Permanent attachment that is
    /// attached again, a status card and a card beneath the host are no discard
    /// into a discard pile and stay with the host's own leaving.
    /// </para>
    /// </remarks>
    public static IReadOnlyList<PendingDiscard>? Hosted(World world, Card host, string trigger)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(host);
        return Hosted(world, host, trigger, [host.ObjectId]);
    }

    private static List<PendingDiscard>? Hosted(World world, Card host, string trigger, HashSet<int> above)
    {
        if (!DeckTypes.IsInPlay(host.Area.Type)) return null;
        List<PendingDiscard> pendings = [];
        bool awaited = false;
        foreach (var attached in Discard.AttachedTo(world, host.ObjectId))
        {
            if (PermanentAttachments.Modelled(world, host, attached)
                || Candidate(world, attached, trigger, "Discard", null) is not { } pending) continue;
            pendings.Add(pending);
            // A hosting cycle is refused when the attachments are preflighted.
            awaited = awaited || Observed(world, pending)
                || above.Add(attached.ObjectId) && Hosted(world, attached, trigger, above) is not null;
        }
        return awaited ? pendings : null;
    }

    // Whether an interrupt waits for this discard or for one it brings with it.
    internal static bool Awaited(World world, PendingDiscard pending) =>
        Observed(world, pending) || Hosted(world, world.Cards[pending.Card], pending.Trigger) is not null;

    // The discard from play this would be, whether or not an interrupt waits for it.
    internal static PendingDiscard? Candidate(World world, Card card, string trigger, string verb, string? subject)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(card);
        if (!DeckTypes.IsInPlay(card.Area.Type) || !Discard.CanDiscardFromPlay(world, card)) return null;
        if (!DeckTypes.IsDiscardPile(DiscardRouting.PileFor(world, card).Type)) return null;
        var pending = new PendingDiscard(card.ObjectId, card.Incarnation, trigger, verb, subject);
        return Outstanding(world, pending) ? null : pending;
    }

    /// <summary>Raises for a discard that cannot wait while an interrupt waits for it.</summary>
    /// <remarks>
    /// <c>rr:interrupt.3.1</c>: a "would" interrupt resolves before the discard it
    /// answers. A caller that reaches the synchronous entry with one waiting has
    /// no implementation of that wait.
    /// </remarks>
    internal static void RequireUnwatched(World world, Card card, string trigger, string verb, string? subject)
    {
        if (Watched(world, card, trigger, verb, subject) is null) return;
        throw new RulesNotImplementedException(
            $"card {card.ObjectId} would be discarded from play by '{trigger}' while an ability waits for "
            + "that discard or for the discard of a card attached to it, and this discard cannot wait for "
            + "its would-be-discarded window");
    }

    /// <summary>Raises for a card leaving play that cannot wait while an interrupt waits for an attachment's discard.</summary>
    internal static void RequireUnwatchedAttachments(World world, Card host, string trigger)
    {
        if (Hosted(world, host, trigger) is null) return;
        throw new RulesNotImplementedException(
            $"card {host.ObjectId} would leave play by '{trigger}' while an ability waits for the discard of a "
            + "card attached to it, and this leaving cannot wait for that would-be-discarded window");
    }

    /// <summary>Whether an interrupt waits for this discard's would-be-discarded window.</summary>
    /// <remarks>A read-only query: the candidate occurrence is never put on the agenda.</remarks>
    public static bool Observed(World world, PendingDiscard pending)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(pending);
        return world.WindowAbilities.Waiting(world, Occurrence(0, world, pending), WindowKind.Interrupt).Count > 0;
    }

    /// <summary>Schedule each discard's window and discard in the order given, then the continuation.</summary>
    /// <param name="world">The board.</param>
    /// <param name="pendings">The discards, in the instruction's order.</param>
    /// <param name="completion">The containing ability's receipt, one part per card, or null.</param>
    /// <param name="continuation">What resumes once every discard has resolved, or null.</param>
    public static void Schedule(
        World world, IReadOnlyList<PendingDiscard> pendings, EffectCompletion? completion, PhaseStep? continuation)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(pendings);
        var current = world.Agenda.Current;
        var steps = Steps(world, pendings, completion);
        if (continuation is { } resume) steps.Add(resume);
        if (current is not null) world.Agenda.Now([.. steps]);
        else foreach (var step in steps) world.Agenda.Add(step);
    }

    /// <summary>Discards a card from play for a game rule: at once when nothing waits, otherwise behind its window.</summary>
    /// <remarks>
    /// <c>rr:discard</c> makes a rule's discard from play the same condition as an
    /// effect's. Engine choice: a waiting discard is scheduled where the agenda
    /// stands, ahead of the response window of the step that asked for it, and
    /// <paramref name="then"/> follows it. The caller must need nothing of the
    /// board after the discard except through that step.
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="card">The card the rule discards.</param>
    /// <param name="trigger">What caused it, for the event stream.</param>
    /// <param name="events">Where to record what moved, when it moves at once.</param>
    /// <param name="then">What the rule does next when the discard waits, or null.</param>
    /// <returns>Whether the discard waits for its window.</returns>
    public static bool DiscardOrWait(
        World world, Card card, string trigger, List<GameEvent> events, PhaseStep? then = null)
    {
        if (Watched(world, card, trigger) is not { } pending)
        {
            Discard.Card(world, card, trigger, events);
            return false;
        }
        Schedule(world, [pending], completion: null, then);
        return true;
    }

    private static List<PhaseStep> Steps(World world, IReadOnlyList<PendingDiscard> pendings, EffectCompletion? completion) =>
        CardDiscardOrder.Needed(world, pendings)
            ? [CardDiscardOrder.Step(world, new(pendings, completion, []))]
            : [.. pendings.Select((pending, part) => Step(world, pending, completion, part))];

    // Engine choice: a fresh dynamic id per card, as a would-ready step uses,
    // keeps each discard an occurrence of its own (rr:triggering-condition.1).
    internal static PhaseStep Step(
        World world, PendingDiscard pending, EffectCompletion? completion, int part, bool placing = false) =>
        new(new CardDiscardOperation(pending, completion, part) { Placing = placing },
            world.Agenda.Current?.Round ?? 0, world.Agenda.Current?.Number ?? 0, Subject: pending.Card)
        { OccurrenceId = world.Agenda.nextPlayerActionOccurrence-- };

    /// <summary>The would-be-discarded occurrence of one discard.</summary>
    /// <remarks>Its subject is captured as the copy in play whose discard this is.</remarks>
    internal static Occurrence Occurrence(int id, World world, PendingDiscard pending) =>
        new(id, [WouldDiscard], Subject: pending.Card)
        {
            SubjectFacts = OccurrenceRoleCapture.Capture(world, world.Cards[pending.Card])
                with { Incarnation = pending.Incarnation, InPlay = true },
        };

    /// <summary>Whether the discard an occurrence precedes is still about to happen; true of any other occurrence.</summary>
    /// <remarks>
    /// <c>rr:leaves-play.1</c>: a card that leaves play "becomes a new copy of that
    /// card". <c>rr:replacement-effect.1</c>: a replaced effect "is no longer
    /// considered imminent and no further interrupts or responses to that effect can
    /// be triggered".
    /// </remarks>
    public static bool Imminent(World world, Occurrence occurrence)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(occurrence);
        return !occurrence.Is(WouldDiscard) || !DiscardReplacement.Kept(world, occurrence)
            && occurrence.SubjectFacts is { Incarnation: { } incarnation }
            && new PendingDiscard(occurrence.Subject, incarnation, string.Empty, string.Empty, null).Imminent(world);
    }

    // The copy's window is open, or has closed and the copy waits for its attachments.
    private static bool Outstanding(World world, PendingDiscard pending) =>
        world.Windows.Occurrences.Any(open => open.Is(WouldDiscard)
            && open.Subject == pending.Card && open.SubjectFacts?.Incarnation == pending.Incarnation)
        || world.Agenda.Outstanding.Any(step => step.Operation is CardDiscardOperation { Placing: true } placing
            && placing.Pending.Card == pending.Card && placing.Pending.Incarnation == pending.Incarnation);

    internal static Prompt? Apply(World world, PhaseStep step, List<GameEvent> events)
    {
        if (step.Operation is CardDiscardOrderOperation) return CardDiscardOrder.Apply(world, step);
        var operation = step.Require<CardDiscardOperation>();
        // rr:replacement-effect.1: a discard an interrupt replaced "is treated as
        // if it did not occur", so nothing is moved and nothing is emitted for it.
        var pending = operation.Pending;
        if (operation.Standing.Kept)
        {
            // The card was not discarded and did not leave play: the receipt has
            // nothing for it, as a replaced ready's has (rr:replacement-effect.1).
            operation.Completion?.Complete(operation.Part, 0);
            return null;
        }
        if (pending.Imminent(world))
        {
            var card = world.Cards[pending.Card];
            if (Hosted(world, card, pending.Trigger) is { } hosted)
            {
                // The host is now certain to leave. Then keeps its attachments'
                // discards, and its own placement after them, ahead of whatever
                // resumes after the instruction.
                Discard.PreflightAttachments(world, card);
                foreach (var discard in Steps(world, hosted, completion: null)) world.Agenda.Then(discard);
                world.Agenda.Then(Step(world, pending, operation.Completion, operation.Part, placing: true));
                return null;
            }
            Discard.Commit(world, card, DiscardRouting.PileFor(world, card),
                new(pending.Trigger, pending.Verb, pending.Subject), events);
        }
        // ruling:9abcb89111e37613: "Discarding is the act of attempting to place a
        // card into a discard pile. Even if the [card] ends up in a different game
        // area, the cost ... was still paid". The card has left play either way.
        operation.Completion?.Complete(operation.Part, 1);
        return null;
    }
}

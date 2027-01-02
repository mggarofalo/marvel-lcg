using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>The replacement that keeps a card in play in place of its discard.</summary>
/// <remarks>
/// <c>rr:replacement-effect</c>: "when [triggering condition] would happen, do
/// [replacement effect] instead." A replacement that moves the card is an
/// ordinary move; this is the one that moves nothing.
/// </remarks>
public static class DiscardReplacement
{
    /// <summary>The same discards, each one that a replacement may answer by keeping its card in play.</summary>
    /// <remarks>See <see cref="PendingDiscard.MayStay"/> for which callers may say so.</remarks>
    public static IReadOnlyList<PendingDiscard>? MayStay(IReadOnlyList<PendingDiscard>? pendings) =>
        pendings is null ? null : [.. pendings.Select(pending => pending with { MayStay = true })];

    /// <summary>Replaces the discard a would-be-discarded occurrence precedes with nothing: its card stays in play.</summary>
    /// <remarks>
    /// <para>
    /// <c>rr:replacement-effect</c>: "when [triggering condition] would happen, do
    /// [replacement effect] instead." A replacement that moves the card says where;
    /// one that does not move it leaves it in play, and the discard "is treated as
    /// if it did not occur" (<c>rr:replacement-effect.1</c>).
    /// </para>
    /// <para>
    /// Engine choice: the step stays on the agenda and later applies as a discard
    /// of nothing, which completes its part of an effect's receipt with zero.
    /// </para>
    /// </remarks>
    /// <returns>Whether the discard was imminent and is now replaced.</returns>
    /// <exception cref="RulesNotImplementedException">
    /// The discard is one whose replacement in place no rule or ruling describes:
    /// a cost (<c>ruling:9abcb89111e37613</c> rules only on a card that left play),
    /// a defeat, a limit, or an attachment whose host is leaving
    /// (<c>rr:leaves-play.2</c> does not say where that attachment then is).
    /// </exception>
    public static bool Keep(World world, Occurrence occurrence)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(occurrence);
        if (Standing(world, occurrence) is not { } standing || !standing.Imminent(world)) return false;
        if (!standing.Pending.MayStay)
            throw new RulesNotImplementedException(
                $"card {standing.Pending.Card} would be kept in play in place of its discard by "
                + $"'{standing.Pending.Trigger}', and no rule says what that discard leaves behind when it is "
                + "replaced in place: a cost, a defeat, a limit or a rule's own discard, or an attachment whose "
                + "host is leaving play");
        standing.Keep();
        return true;
    }

    /// <summary>Whether the discard an occurrence precedes was replaced in place.</summary>
    public static bool Kept(World world, Occurrence occurrence)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(occurrence);
        return Standing(world, occurrence)?.Kept == true;
    }

    // The standing of the scheduled discard an occurrence precedes. The candidate
    // occurrence a discard is first asked about has id zero and no step.
    private static DiscardStanding? Standing(World world, Occurrence occurrence) =>
        world.Agenda.Outstanding.Where(step => step.OccurrenceId == occurrence.Id)
            .Select(step => step.Operation).OfType<CardDiscardOperation>()
            .FirstOrDefault(operation => !operation.Placing)?.Standing;
}

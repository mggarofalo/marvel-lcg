using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>The Temporary cards the round's ending discards, and the wait when an interrupt answers one.</summary>
/// <remarks>
/// <para>
/// <c>rr:temporary.1</c>: the keyword "is equivalent to the following triggered
/// ability: <i>Forced Interrupt: When the round ends, discard this card from
/// play</i>". <c>rr:interrupt.3</c> resolves it before the round ends, and
/// <c>rr:discard</c> makes its discard from play the condition a "would be
/// discarded" interrupt answers (<c>rr:interrupt.3.1</c>).
/// </para>
/// <para>
/// Engine choices: the Temporary cards in play are one instruction's cards, so
/// once an interrupt waits for one of them each has its own step and window and
/// <see cref="CardDiscardOrder"/> settles their order; the rest of the round's
/// ending is a frame of the phase-ending occurrence placed behind those steps;
/// and that frame looks again, so a Temporary card that entered play while the
/// others were answered is discarded too, while one whose discard was answered
/// is not discarded a second time. A replacement may keep a Temporary card in
/// play (<c>rr:replacement-effect.1</c>): that copy is answered, stays through
/// this ending, and is due again when the next round ends.
/// </para>
/// </remarks>
internal static class TemporaryDiscards
{
    /// <summary>What the event stream names as the cause of these discards.</summary>
    internal const string Trigger = "end of round";

    /// <summary>The Temporary cards in play whose discard has not been answered, read as the caller walks them.</summary>
    internal static IEnumerable<Card> Due(World world, ICardFacts facts, IReadOnlyList<PendingDiscard> answered)
    {
        foreach (var area in world.Areas.ToList())
        {
            if (!DeckTypes.IsInPlay(area.Type)) continue;
            foreach (var card in area.Cards.ToList())
            {
                if (StateFields.Modified(world, card, "temporary", facts, world.Players) > 0
                    && !answered.Any(discard => discard.Card == card.ObjectId && discard.Incarnation == card.Incarnation))
                    yield return card;
            }
        }
    }

    /// <summary>Schedules the Temporary cards' discards and the rest of the ending behind them when an interrupt waits.</summary>
    /// <returns>Whether the round's ending waits.</returns>
    /// <exception cref="RulesNotImplementedException">Kang's delayed effect is due at the same ending.</exception>
    internal static bool Wait(World world, ICardFacts facts, PhaseStep owner, IReadOnlyList<PendingDiscard> answered)
    {
        if (DiscardReplacement.MayStay(CardDiscarding.WatchedAmong(world, Due(world, facts, answered), Trigger)) is not { } pendings)
            return false;
        if (world.Agenda.KangSplit.IsBoundary(owner) || world.Agenda.KangTransitions.IsBoundary(owner))
            throw new RulesNotImplementedException(
                "a Temporary card would be discarded at the end of the round while an ability waits for that discard "
                + "and Kang's delayed effect is due at the same ending");
        var origin = world.Agenda.Occurrence
            ?? throw new InvalidOperationException("the round's ending has no occurrence");
        CardDiscarding.Schedule(world, pendings, completion: null, continuation: null);
        world.Agenda.ContinueBeforeOwner(origin, owner,
            owner with { Operation = new PhaseEndResumeOperation(owner, [.. answered, .. pendings]) });
        return true;
    }
}

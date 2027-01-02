using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>The wait of a rules procedure whose card leaves play while an interrupt waits for an attachment's discard.</summary>
/// <remarks>
/// <para>
/// <c>rr:leaves-play.2</c>: "Discard each card attached to or tucked under that
/// card." <c>ruling:695437af4f9d0092</c>: that is "carried out simultaneously
/// with the card leaving play". <c>rr:discard</c> makes each such discard the
/// condition a "would be discarded" interrupt answers (<c>rr:interrupt.3.1</c>).
/// </para>
/// <para>
/// Engine choices: the attachments are discarded, each behind its own window,
/// before the host leaves, which is the order an unobserved leaving uses; the
/// procedure moves nothing and is applied again behind those steps, inside the
/// occurrence it was applying in, where it finds the host without them; and
/// <see cref="CardDiscardOrder"/> settles the attachments' order as for the
/// cards of one instruction.
/// </para>
/// </remarks>
internal static class LeavingAttachments
{
    /// <summary>Schedules the attachments' discards and the procedure again behind them when an interrupt waits for one.</summary>
    /// <param name="world">The board.</param>
    /// <param name="host">The card about to leave play.</param>
    /// <param name="trigger">What caused the leaving, for the event stream.</param>
    /// <param name="again">Makes the step that applies the procedure again; called only when the leaving waits.</param>
    /// <returns>Whether the leaving waits; nothing has moved when it does.</returns>
    internal static bool Wait(World world, Card host, string trigger, Func<PhaseStep> again)
    {
        if (CardDiscarding.Hosted(world, host, trigger) is not { } hosted) return false;
        Discard.PreflightAttachments(world, host);
        var owner = world.Agenda.Current;
        var containing = world.Agenda.Occurrence;
        CardDiscarding.Schedule(world, hosted, completion: null, continuation: null);
        if (owner is { } frame && containing is not null) world.Agenda.ContinueBeforeOwner(containing, frame, again());
        else world.Agenda.Add(again());
        return true;
    }

    /// <summary>The step that finalizes a defeated character again once its attachments have been discarded.</summary>
    internal static Func<PhaseStep> DefeatAgain(World world, Card character, string trigger) =>
        () => new(new DefeatCompletionOperation(DefeatCompletionKind.FinalizeCharacterDefeat, trigger, character.Incarnation),
            world.Agenda.Current?.Round ?? 0, 8, Subject: character.ObjectId, Seat: character.Owner, Plan: true);
}

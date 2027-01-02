using Marvel.Rules.Events;
using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>Settles scheme completion after all completion interrupts finish.</summary>
internal static class MainSchemeCompletion
{
    /// <summary>The marker a completed main scheme stage carries.</summary>
    /// <remarks>
    /// Engine choice: the spelling is a recorded state digest field. The digest
    /// (<see cref="StateFields"/>, <c>StateFieldCatalog</c>) and the view's event
    /// wording spell it independently, as wire formats. Within the rules, this
    /// constant is the one spelling: the marker is placed once, with value 1,
    /// when a stage completes, and any nonzero value reads as completed.
    /// </remarks>
    internal const string Marker = "is_completed";

    // The event stream's name for what a completed stage's advance causes.
    private const string Advanced = "main scheme completed";

    /// <summary>Whether this main scheme stage has completed.</summary>
    internal static bool IsCompleted(Card scheme) => scheme.Tokens.GetValueOrDefault(Marker) != 0;

    internal static void Check(World world, ICardFacts facts,
        IThreatCardAbilities abilities, Card scheme, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(scheme);
        ArgumentNullException.ThrowIfNull(events);

        long held = scheme.Tokens.GetValueOrDefault("k_threat");
        long target = StateFields.Modified(
            world, scheme, "target_threat", facts, world.Players);
        if (target <= 0 || held < target || scheme.Area.Type != DeckType.MainSchemesArea)
        {
            // A side scheme has a target threat value too, and reaching it does
            // nothing: `rr:side-scheme.2` keeps a side scheme in play "until there is no
            // threat on it", which is the opposite direction.
            return;
        }

        if (AlreadyCompleting(world, scheme)) return;

        // rr:when-completed-abilities.1: "Forced Interrupt: When this scheme
        // is completed...". Its effects finish before committing completion.
        if (abilities.ObservesMainSchemeCompletion(world, scheme))
        {
            Schedule(world, scheme);
            return;
        }

        Commit(world, facts, abilities, scheme, events);
    }

    internal static void Schedule(World world, Card scheme)
    {
        if (AlreadyCompleting(world, scheme)) return;
        if (world.Agenda.Current is null) world.Agenda.Add(Completion(world, scheme));
        else world.Agenda.Now(Completion(world, scheme));
    }

    /// <summary>Complete a Kang stage whose last player was eliminated.</summary>
    /// <remarks>
    /// 11009b: "If all the players at this stage are defeated, this stage is complete."
    /// rr:player-elimination.5: "If a player is eliminated partway through the resolution
    /// of an ability, resolve the entire ability", so the completion waits for an
    /// eliminating ability to finish.
    /// </remarks>
    internal static void ScheduleAfterElimination(World world, Card scheme)
    {
        if (AlreadyCompleting(world, scheme)) return;
        if (world.Agenda.Current is null) world.Agenda.Add(Completion(world, scheme));
        else world.Agenda.AfterRunningAbility(Completion(world, scheme));
    }

    private static PhaseStep Completion(World world, Card scheme)
    {
        var current = world.Agenda.Current;
        return new PhaseStep(new MainSchemeCompletionOperation(scheme.Incarnation),
            current?.Round ?? 0, current?.Number ?? 0, Subject: scheme.ObjectId,
            Seat: world.FirstPlayer) { OccurrenceId = world.Agenda.nextPlayerActionOccurrence-- };
    }

    private static bool AlreadyCompleting(World world, Card scheme) =>
        IsCompleted(scheme)
        || world.Agenda.Outstanding.Any(step => step.Subject == scheme.ObjectId
            && step.Operation is MainSchemeCompletionOperation);

    internal static void Commit(World world, ICardFacts facts,
        IThreatCardAbilities abilities, Card scheme, List<GameEvent> events)
    {
        if (IsCompleted(scheme))
            throw new InvalidOperationException(
                $"main scheme {scheme.ObjectId} has already completed and cannot complete again");
        bool local = KangLocalCompletion.IsLocal(scheme);
        if (local) KangLocalCompletion.Preflight(world, scheme);
        bool advances = !KangFirstSplit.LosesWhenCompleted(scheme)
            && world.AreaOf(DeckType.MainSchemesDeck).Cards.Count > 0;
        // rr:leaves-play.2 discards the stage's attachments as it advances. An
        // interrupt to one of those discards resolves first, and a plan step
        // with no window of its own then commits the completion.
        if (!local && advances
            && LeavingAttachments.Wait(world, scheme, Advanced, () => Completion(world, scheme) with { Plan = true }))
            return;

        scheme.PlaceTokens(Marker, 1);
        events.Add(new FieldSet(scheme.ObjectId, Marker, 0, 1)
        {
            Trigger = "main scheme completed",
            Verb = "Complete",
        });

        // Printed 11009b-11012b continue in their Forced Response window.
        if (local) return;

        if (advances)
        {
            MainScheme.Advance(world, facts, abilities, scheme, Advanced, events);
            return;
        }

        world.Finish(Outcome.VillainWins);
    }
}

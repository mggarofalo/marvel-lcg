using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;

namespace Marvel.Cards.Run;

/// <summary>What the general card selector selects on the board a trace over repeated or ordered steps holds.</summary>
/// <remarks>
/// A trace follows control, engagement, traits and the villain's stage, which can change while an
/// ability resolves. The criteria are <see cref="AbilityCardFilters"/>'s.
/// </remarks>
internal static class AbilityCardFilterTraces
{
    /// <summary>Whether a traced candidate meets the filter on the traced board.</summary>
    /// <remarks>
    /// A villain is in play in the trace when it is the stage the trace has in play, which may be one a
    /// projected defeat revealed from the villain deck. A minion the trace engages with a player is in
    /// play (rr:engage.2), wherever the live board still holds it.
    /// </remarks>
    internal static bool TraceMatches(AbilityCardFilter filter, Card candidate, AbilitySelectorTraceContext trace) =>
        filter.OutOfPlay ? TraceOpen(filter, trace.Cast).Contains(candidate) : TraceInPlay(candidate, trace)
        && !AbilityCardFilters.Excluded(filter, trace.Cast.Context.Query).Contains(candidate.ObjectId)
        && AbilityCardFilters.Printed(filter, candidate, trace.Cast.World)
        && TracePlayers(filter, candidate, trace)
        && AbilityCardFilterPlayAreas.Keeps(filter, AbilityCardFilterPlayAreas.Traced(candidate, trace), trace.Cast.Context.Query)
        && TraceAttached(filter, candidate, trace) && TraceCorresponds(filter, candidate, trace)
        && TraceTraits(filter, candidate, trace)
        && TraceAmongOthers(filter, candidate, trace);

    // The criteria that compare the candidate with other cards: its relations, and its title.
    private static bool TraceAmongOthers(AbilityCardFilter filter, Card candidate, AbilitySelectorTraceContext trace) =>
        AbilityCardRelations.Traced(filter, trace)(candidate) && TraceReferred(filter, trace)(candidate);

    // rr:referential-ability, over the cards the trace has in play.
    private static Func<Card, bool> TraceReferred(AbilityCardFilter filter, AbilitySelectorTraceContext trace) =>
        filter.Title is null ? static _ => true : AbilityTitleReferences.Among(filter, trace.Cast.Source, trace.Cast.World,
            trace.Cast.World.Areas.SelectMany(area => area.Cards)
                .Where(card => TraceInPlay(card, trace) && !trace.Discarded.Contains(card.ObjectId)));

    // A trace reads an open area outside play as the board holds it; what is beneath a card it
    // reads only while no earlier step can have changed that.
    private static IReadOnlyList<Card> TraceOpen(AbilityCardFilter filter, AbilityAdmissionScope cast)
    {
        AbilityCardFilterAreas.RequireBeneathUnchanged(filter, cast.Context);
        return AbilityCardFilterAreas.Open(filter, cast.Context.Query);
    }

    // The trace carries no hosts, so it reads the board's. A host the trace has discarded takes
    // what is attached to it out of play (rr:attach-to.1), unless it is a villain stage the next replaced; once an earlier step may have attached
    // a card, the board no longer says what is attached, and the trace refuses rather than guess.
    private static bool TraceAttached(AbilityCardFilter filter, Card candidate, AbilitySelectorTraceContext trace)
    {
        if (!filter.ReadsAttachment) return true;
        RequireHostsKnown(trace);
        return AbilityCardFilterReferences.Traced(filter.AttachedTo!, trace) is { } host && TraceAttachedTo(candidate, host, trace);
    }

    /// <summary>Raises once an earlier step may have attached a card: the board then no longer says what is attached.</summary>
    internal static void RequireHostsKnown(AbilitySelectorTraceContext trace)
    {
        if (trace.Cast.Reachability.PriorSteps.Any(MayAttach))
            throw new RulesNotImplementedException(
                $"'{trace.Cast.Source.FaceId}' selects attached cards in a trace after a step that may attach one");
    }

    /// <summary>Whether the trace holds one card attached to another, read from the board's hosts.</summary>
    internal static bool TraceAttachedTo(Card attached, Card host, AbilitySelectorTraceContext trace)
    {
        return TraceInPlay(host, trace) && DeckTypes.IsInPlay(attached.Area.Type) && !trace.Discarded.Contains(attached.ObjectId)
            && (attached.Area.Host == host.ObjectId || attached.Area.Host == CarriedFrom(host, trace.Cast));
    }

    // rr:villain-defeat.3.2: attachments "carry over to the new stage", which rr:villain-defeat.3.1
    // holds to be "the same character". The board still holds them on the stage the trace defeated.
    private static int CarriedFrom(Card host, AbilityAdmissionScope cast)
    {
        if (!CardKinds.IsVillain(EffectiveCards.Kind(host, cast.World.Facts))) return -1;
        int board = AbilityProjectedAttachmentHosts.BoardVillain(host, cast);
        return board >= 0 && string.Equals(cast.World.Facts.Title(cast.World.Cards[board].FaceId),
            cast.World.Facts.Title(host.FaceId), StringComparison.Ordinal) ? board : -1;
    }


    private static bool TraceCorresponds(AbilityCardFilter filter, Card candidate, AbilitySelectorTraceContext trace) =>
        !filter.ReadsCorrespondence || AbilityCardFilterCorrespondence.Traced(filter, trace)?.ObjectId == candidate.ObjectId;

    // A card put into play or revealed attaches where its own row says (attachTo), so either may attach one.
    private static bool MayAttach(AbilityEffect effect) =>
        effect is AbilityEffect.AttachCards or AbilityEffect.MoveCard { To: AbilityMoveDestination.AttachedTo }
            or AbilityEffect.PutIntoPlay
            or AbilityEffect.CardAction { Instruction: AbilityCardInstruction.AttachTo or AbilityCardInstruction.Reveal }
        || AbilityEffectStructure.AllEffectChildren(effect).Any(MayAttach);

    private static bool TraceInPlay(Card candidate, AbilitySelectorTraceContext trace) =>
        CardKinds.IsVillain(EffectiveCards.Kind(candidate, trace.Cast.World.Facts))
            ? trace.EncounterStages is { } stages
                ? stages.Values.Contains(candidate.ObjectId)
                : candidate.ObjectId == trace.CurrentVillain
            : DeckTypes.IsInPlay(candidate.Area.Type) || trace.Engagement.ContainsKey(candidate.ObjectId);

    private static bool TracePlayers(AbilityCardFilter filter, Card candidate, AbilitySelectorTraceContext trace)
    {
        if (filter.ReadsEngagement && !TraceEngaged(filter, candidate, trace)) return false;
        if (!filter.ControlledByYou && !filter.OwnedByYou) return true;
        int you = AbilityInitiationPrimitives.Resolver(trace.Cast);
        return (!filter.ControlledByYou || TraceController(candidate, trace) == you)
            && (!filter.OwnedByYou || candidate.Owner == you);
    }

    // The trace names the engaged player as the live board does: the resolver, or the chosen player.
    private static bool TraceEngaged(AbilityCardFilter filter, Card candidate, AbilitySelectorTraceContext trace) =>
        AbilityRepeatedSelectorTrace.TraceEngagedWith(candidate,
            AbilityInitiationPrimitives.Seat(filter.EngagedWith!.Value, trace.Cast), trace.Engagement);

    private static bool TraceTraits(AbilityCardFilter filter, Card candidate, AbilitySelectorTraceContext trace) =>
        (filter.Trait is null || TraceHasTrait(candidate, filter.Trait, trace))
        && (filter.NotTrait is null || !TraceHasTrait(candidate, filter.NotTrait, trace));

    /// <summary>Every card a trace could find meeting the filter's printed criteria.</summary>
    /// <remarks>
    /// The board in play, and a minion out of play, which a traced step can put into play engaged
    /// with a player (rr:engage.2); <see cref="TraceMatches"/> keeps it only once the trace says so.
    /// </remarks>
    internal static IEnumerable<Card> TraceCandidates(AbilityCardFilter filter, AbilityAdmissionScope cast) =>
        filter.OutOfPlay ? TraceOpen(filter, cast) : cast.World.Areas.SelectMany(area => area.Cards)
            .Where(card => (DeckTypes.IsInPlay(card.Area.Type) || EffectiveCards.Kind(card, cast.World.Facts) == CardKind.Minion)
                && AbilityCardFilters.Printed(filter, card, cast.World));

    private static bool TraceHasTrait(Card candidate, string trait, AbilitySelectorTraceContext trace) =>
        AbilityRepeatedCharacteristicTrace.TraceHasTrait(candidate, trait, trace.Cast, trace.Discarded, trace.Traits);

    // A player card is controlled by the player whose play area holds it, which a trace may have moved.
    private static int TraceController(Card candidate, AbilitySelectorTraceContext trace) =>
        CardControl.IsPlayerCard(trace.Cast.World.Facts, candidate)
            ? AbilityRepeatedSelectorTrace.TracePlayAreaPlayer(candidate, trace.Engagement)
            : CardControl.ControllerOf(trace.Cast.World, candidate);
}

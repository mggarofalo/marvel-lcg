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
        filter.OutOfPlay ? AbilityCardFilterAreas.Open(filter, trace.Cast.Context.Query).Contains(candidate) : TraceInPlay(candidate, trace)
        && candidate.ObjectId != AbilityCardFilters.Excluded(filter, trace.Cast.Context.Query)
        && AbilityCardFilters.Printed(filter, candidate, trace.Cast.World)
        && TracePlayers(filter, candidate, trace)
        && AbilityCardFilterPlayAreas.Keeps(filter, AbilityCardFilterPlayAreas.Traced(candidate, trace), trace.Cast.Context.Query)
        && TraceTraits(filter, candidate, trace);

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
        filter.OutOfPlay ? AbilityCardFilterAreas.Open(filter, cast.Context.Query) : cast.World.Areas.SelectMany(area => area.Cards)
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

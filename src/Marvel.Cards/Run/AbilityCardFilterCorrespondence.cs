using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The card that corresponds to the one a filter's <see cref="AbilityCardFilter.CorrespondingTo"/> names.</summary>
/// <remarks>
/// <para>
/// pack:mc03:additional-setup: "Place each side scheme directly above its corresponding villain,
/// as identified in the side scheme’s text box". The pairs are fixed at setup
/// (<see cref="EncounterDeckGroup"/>); a villain's later stage keeps its side scheme
/// (rr:villain-defeat.3.1: the stages are "the same character").
/// </para>
/// <para>
/// A scenario with no pairs has no corresponding cards, and no rule says what a card that asks
/// for one then finds, so every reading raises. pack:mc03:new-rules: "When a villain is defeated,
/// their side scheme is also removed", so a living villain with no side scheme in play is a board
/// no rule describes, and that raises too. A side scheme that left play names no villain.
/// </para>
/// </remarks>
internal static class AbilityCardFilterCorrespondence
{
    /// <summary>The corresponding card on the live board, or null when the reference names no card.</summary>
    internal static Card? Live(AbilityCardFilter filter, AbilityQueryContext context)
    {
        _ = Groups(context.World);
        return AbilityCardFilterReferences.Live(filter.CorrespondingTo!, context) is { } named ? Live(context.World, named) : null;
    }

    /// <summary>The card that corresponds to <paramref name="named"/> on the live board.</summary>
    internal static Card? Live(World world, Card named) =>
        !DeckTypes.IsInPlay(named.Area.Type) && SchemeGroup(Groups(world), named) is not null
            ? null : EncounterSchemeRelations.Corresponding(world, named);

    /// <summary>The corresponding card as a projected board holds it.</summary>
    internal static Card? Projected(AbilityCardFilter filter, AreaProjectionState state, AbilityAdmissionContext context)
    {
        _ = Groups(context.World);
        return AbilityCardFilterReferences.Projected(filter.CorrespondingTo!, state, context) is { } named
            ? Projected(named, state, context) : null;
    }

    /// <summary>The card that corresponds to <paramref name="named"/> as a projected board holds it.</summary>
    internal static Card? Projected(Card named, AreaProjectionState state, AbilityAdmissionContext context)
    {
        var world = context.World;
        var groups = Groups(world);
        Card? Current(EncounterDeckGroup group) => AbilityAreaEncounterProjection.Current(world, state, group.Villain);
        if (SchemeGroup(groups, named) is { } paired)
            return state.Departed.Contains(named.ObjectId) ? null : Current(paired);
        var group = StageGroup(groups, named);
        bool schemeInPlay = !state.Departed.Contains(group.Scheme.ObjectId)
            && (group.Scheme.Area.Type == DeckType.SideSchemesArea || state.Entered.Contains(group.Scheme.ObjectId));
        return Current(group)?.ObjectId == named.ObjectId && schemeInPlay ? group.Scheme
            : throw new RulesNotImplementedException("a projected villain has no live corresponding side scheme");
    }

    /// <summary>The corresponding card as a trace holds it.</summary>
    internal static Card? Traced(AbilityCardFilter filter, AbilitySelectorTraceContext trace)
    {
        _ = Groups(trace.Cast.World);
        return AbilityCardFilterReferences.Traced(filter.CorrespondingTo!, trace) is { } named ? Traced(named, trace) : null;
    }

    /// <summary>The card that corresponds to <paramref name="named"/> as a trace holds it.</summary>
    internal static Card? Traced(Card named, AbilitySelectorTraceContext trace)
    {
        var groups = Groups(trace.Cast.World);
        return SchemeGroup(groups, named) is { } paired ? TracedVillain(paired, trace) : TracedScheme(StageGroup(groups, named), named, trace);
    }

    private static Card? TracedVillain(EncounterDeckGroup group, AbilitySelectorTraceContext trace)
    {
        if (trace.EncounterStages is null)
            throw new RulesNotImplementedException("a corresponding villain requires projected encounter stages");
        var villain = AbilityPowerEncounterProjection.Current(group.Villain, trace.Cast, trace.EncounterStages);
        return villain is null || trace.Discarded.Contains(villain.ObjectId) ? null : villain;
    }

    private static Card TracedScheme(EncounterDeckGroup group, Card stage, AbilitySelectorTraceContext trace)
    {
        bool current = trace.EncounterStages is { } stages
            && stages.TryGetValue(group.Villain.ObjectId, out int traced) && traced == stage.ObjectId
            && !trace.Discarded.Contains(stage.ObjectId);
        return current && !trace.Discarded.Contains(group.Scheme.ObjectId) && group.Scheme.Area.Type == DeckType.SideSchemesArea
            ? group.Scheme
            : throw new RulesNotImplementedException("a projected villain has no live corresponding side scheme");
    }

    /// <summary>The cards in the order their pairs were set up.</summary>
    /// <remarks>
    /// The order is ours. A selection ranked on corresponding cards, and one that names each other
    /// pair, is read pair by pair, so its order does not change when a villain's next stage enters play.
    /// </remarks>
    internal static IEnumerable<Card> InPairOrder(World world, IEnumerable<Card> cards)
    {
        var groups = Groups(world);
        int Pair(Card card) => groups.TakeWhile(group => !ReferenceEquals(group.Scheme, card) && !group.Stages.Contains(card)).Count();
        return cards.OrderBy(Pair);
    }

    /// <summary>The card a ranking on corresponding cards reads its value on.</summary>
    internal static Card Required(Card ranked, Card? corresponding) => corresponding
        ?? throw new RulesNotImplementedException($"'{ranked.FaceId}' is ranked on a corresponding card it does not have");

    /// <summary>The areas whose cards decide the answer: where the villains and the side schemes are.</summary>
    internal static IEnumerable<DeckType> AreasRead(AbilityCardFilter filter) => filter.ReadsCorrespondence ? PairAreas : [];

    /// <summary>Where the cards a scenario pairs are in play.</summary>
    internal static ImmutableArray<DeckType> PairAreas { get; } = [DeckType.VillainArea, DeckType.SideSchemesArea];

    private static EncounterDeckGroup? SchemeGroup(IReadOnlyList<EncounterDeckGroup> groups, Card card) =>
        groups.SingleOrDefault(group => ReferenceEquals(group.Scheme, card));

    private static EncounterDeckGroup StageGroup(IReadOnlyList<EncounterDeckGroup> groups, Card card) =>
        groups.SingleOrDefault(group => group.Stages.Contains(card))
        ?? throw new RulesNotImplementedException($"'{card.FaceId}' has no corresponding villain or side scheme");

    private static IReadOnlyList<EncounterDeckGroup> Groups(World world) =>
        world.EncounterTopology?.Groups
        ?? throw new RulesNotImplementedException("corresponding cards require a scenario that pairs villains with side schemes");
}

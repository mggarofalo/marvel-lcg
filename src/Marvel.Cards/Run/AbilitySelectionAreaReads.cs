using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

// Explicit area reads belong to the compiled selection, including wrappers.
internal static class AbilitySelectionAreaReads
{
    internal static HashSet<DeckType> For(AbilityCardSelection selection)
    {
        var areas = new HashSet<DeckType>();
        Collect(selection, areas);
        return areas;
    }

    private static void Collect(AbilityCardSelection selection, HashSet<DeckType> areas)
    {
        areas.UnionWith(OpenAreas(selection));
        if (selection is AbilityCardSelection.Ranked { OnCorresponding: true }) areas.UnionWith(AbilityCardFilterCorrespondence.PairAreas);
        if (Operand(selection) is { } child) Collect(child, areas);
        foreach (var part in Parts(selection)) Collect(part, areas);
        switch (selection)
        {
            case AbilityCardSelection.Query query:
                areas.UnionWith(QueryAreas(query.Kind)); break;
            case AbilityCardSelection.FirstAvailable or AbilityCardSelection.Union: break;
            case AbilityCardSelection.InPlayerArea named: areas.Add(named.Area); break;
            case AbilityCardSelection.DefeatedAllyInYourDiscardPile: areas.Add(DeckType.DiscardPile); break;
            case AbilityCardSelection.WithMatchingPlayerArea filtered:
                areas.Add(filtered.Area); break;
            case AbilityCardSelection.WithTrait or AbilityCardSelection.WithStatus or AbilityCardSelection.FaceDown
                or AbilityCardSelection.Last or AbilityCardSelection.InObjectIdOrder
                or AbilityCardSelection.WithoutAnotherCopyAttached or AbilityCardSelection.Discardable
                or AbilityCardSelection.Ranked:
            case AbilityCardSelection.StatusCardsOn or AbilityCardSelection.DefeatedWithProfile or AbilityCardSelection.Bound
                or AbilityCardSelection.Named
                // The resolution's own receipt, not an area: the step that added a card read where it lay.
                or AbilityCardSelection.Receipt
                or AbilityCardSelection.Titled or AbilityCardSelection.EnemiesWithTrait
                // In-play membership: a projection follows what enters and leaves play; OpenAreas names
                // the open areas a selection outside play reads. A deck top, a random draw and a hidden
                // area are read when their action takes them, never before;
                // AbilityTakenCardsAdmission.Areas names the areas a take reads.
                or AbilityCardSelection.Filtered
                or AbilityCardSelection.TopOf or AbilityCardSelection.AtRandom: break;
            default: throw new InvalidOperationException("Unknown compiled selector in area-dependency analysis");
        }
    }

    private static IEnumerable<DeckType> OpenAreas(AbilityCardSelection selection) => selection switch
    {
        AbilityCardSelection.Filtered select =>
            AbilityCardFilterAreas.OpenAreasRead(select.Filter).Concat(AbilityCardFilterCorrespondence.AreasRead(select.Filter)),
        // The status cards on one character lie where every status card does.
        AbilityCardSelection.StatusCardsOn => [DeckType.StatusArea],
        _ => [],
    };

    private static IEnumerable<DeckType> QueryAreas(AbilityCardQuery query) => query switch
    {
        AbilityCardQuery.ObligationsInThisGameArea => [DeckType.ObligationsArea],
        // The resolution's own discard receipt, not an area: a later step that
        // moves a discarded card does not change which cards were discarded this way.
        AbilityCardQuery.UncountedDiscarded => [],
        // No authored ability reads this query in a projected or dependent trace;
        // declaring the read keeps a future one refusing rather than reading stale.
        AbilityCardQuery.MinionsInThisGameArea => [DeckType.EngagedEnemiesArea],
        AbilityCardQuery.InvocationTop => [DeckType.AdditionalDeck],
        AbilityCardQuery.OtherVillainSideSchemes => [DeckType.VillainArea, DeckType.SideSchemesArea],
        _ => [],
    };

    // The selections a fallback or a union is made of; each reads its own areas.
    private static System.Collections.Immutable.ImmutableArray<AbilityCardSelection> Parts(AbilityCardSelection selection) => selection switch
    {
        AbilityCardSelection.FirstAvailable fallback => fallback.Options,
        AbilityCardSelection.Union union => union.Members,
        _ => [],
    };

    private static AbilityCardSelection? Operand(AbilityCardSelection selection) => selection switch
    {
        AbilityCardSelection.WithMatchingPlayerArea filtered => filtered.Cards,
        AbilityCardSelection.WithTrait filtered => filtered.Cards,
        AbilityCardSelection.WithStatus filtered => filtered.Cards,
        AbilityCardSelection.FaceDown filtered => filtered.Cards,
        AbilityCardSelection.Last filtered => filtered.Cards,
        AbilityCardSelection.InObjectIdOrder ordered => ordered.Cards,
        AbilityCardSelection.WithoutAnotherCopyAttached filtered => filtered.Cards,
        AbilityCardSelection.Discardable filtered => filtered.Cards,
        AbilityCardSelection.Ranked ranked => ranked.Cards,
        AbilityCardSelection.TopOf { Deck: AbilityDeck.VillainDeckOf villain } => villain.Villain,
        _ => null,
    };
}

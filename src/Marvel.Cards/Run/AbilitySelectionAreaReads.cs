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
        AbilityInPlayCardQuery.CollectAreas(selection, areas);
        areas.UnionWith(OpenAreas(selection));
        if (Operand(selection) is { } child) Collect(child, areas);
        switch (selection)
        {
            case AbilityCardSelection.Query query:
                areas.UnionWith(QueryAreas(query.Kind)); break;
            case AbilityCardSelection.FirstAvailable fallback:
                foreach (var option in fallback.Options) Collect(option, areas);
                break;
            case AbilityCardSelection.InAreas searched:
                areas.UnionWith(searched.Areas.SelectMany(SearchTypes)); break;
            case AbilityCardSelection.InPlayerArea named: areas.Add(named.Area); break;
            case AbilityCardSelection.DefeatedAllyInYourDiscardPile: areas.Add(DeckType.DiscardPile); break;
            case AbilityCardSelection.WithMatchingPlayerArea filtered:
                areas.Add(filtered.Area); break;
            case AbilityCardSelection.WithTrait or AbilityCardSelection.WithStatus or AbilityCardSelection.FaceDown
                or AbilityCardSelection.Last or AbilityCardSelection.InObjectIdOrder
                or AbilityCardSelection.WithoutAnotherCopyAttached or AbilityCardSelection.Discardable
                or AbilityCardSelection.Ranked:
            case AbilityCardSelection.StatusCardsOn or AbilityCardSelection.DefeatedWithProfile or AbilityCardSelection.Bound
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

    private static IEnumerable<DeckType> OpenAreas(AbilityCardSelection selection) =>
        selection is AbilityCardSelection.Filtered select ? AbilityCardFilters.OpenAreasRead(select.Filter) : [];

    private static IEnumerable<DeckType> QueryAreas(AbilityCardQuery query) => query switch
    {
        AbilityCardQuery.VillainAndMinionsEngagedWithYou =>
            [DeckType.VillainArea, DeckType.EngagedEnemiesArea],
        AbilityCardQuery.VillainInThisGameArea => [DeckType.VillainArea],
        AbilityCardQuery.ObligationsInThisGameArea => [DeckType.ObligationsArea],
        // The resolution's own discard receipt, not an area: a later step that
        // moves a discarded card does not change which cards were discarded this way.
        AbilityCardQuery.UncountedDiscarded => [],
        // No authored ability reads this query in a projected or dependent trace;
        // declaring the read keeps a future one refusing rather than reading stale.
        AbilityCardQuery.MinionsInThisGameArea => [DeckType.EngagedEnemiesArea],
        AbilityCardQuery.InvocationTop => [DeckType.AdditionalDeck],
        AbilityCardQuery.StatusCards => [DeckType.StatusArea],
        _ when ReadsPairedScheme(query) => [DeckType.VillainArea, DeckType.SideSchemesArea],
        _ => [],
    };

    private static bool ReadsPairedScheme(AbilityCardQuery query) =>
        query is AbilityCardQuery.OtherVillainSideSchemes or AbilityCardQuery.ActiveVillainSideScheme or AbilityCardQuery.VillainOfAttachedScheme || AbilityEncounterSchemeQueries.IsRanked(query);

    private static IEnumerable<DeckType> SearchTypes(AbilitySearchArea area) =>
        area is AbilitySearchArea.YourPlayArea or AbilitySearchArea.PlayerPlayAreas or AbilitySearchArea.VillainPlayArea ? Enum.GetValues<DeckType>().Where(DeckTypes.IsInPlay)
            : [AbilitySelectorEvaluation.AreaType(area)];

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

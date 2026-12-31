using Marvel.Cards.Dsl;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityRuntimeQueries;
using static Marvel.Cards.Run.AbilityProjectedStateQueries;

namespace Marvel.Cards.Run;

/// <summary>Ranks the selected candidates on one projected board.</summary>
internal static class AbilityAreaRankedSelection
{
    internal static List<Card> Select(
        AbilityCardSelection.Ranked ranked, AreaProjectionState state,
        AbilityAdmissionContext context)
    {
        var among = ranked.OnCorresponding
            ? AbilityCardFilterCorrespondence.InPairOrder(context.World, ProjectedEvery(ranked.Cards, state, context)).ToList()
            : ProjectedEvery(ranked.Cards, state, context).ToList();
        if (among.Count == 0)
        {
            return [];
        }
        Card Read(Card card) => ranked.OnCorresponding
            ? AbilityCardFilterCorrespondence.Required(card, AbilityCardFilterCorrespondence.Projected(card, state, context)) : card;
        var statistic = AbilityStatistics.Of(ranked.By);
        long Rank(Card card) => AbilityStatisticReading.Projected(state, context, statistic, Read(card));
        long extreme = ranked.Maximum ? among.Max(Rank) : among.Min(Rank);
        return [.. among.Where(card => Rank(card) == extreme)];
    }
}

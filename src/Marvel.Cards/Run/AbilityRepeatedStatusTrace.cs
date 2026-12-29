using static Marvel.Cards.Run.AbilityRepeatedCharacteristicTrace;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityChoiceAnalysis;
using static Marvel.Cards.Run.AbilityPowerProjection;
using static Marvel.Cards.Run.AbilityPowerTrace;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityProjection;
using static Marvel.Cards.Run.AbilityRepeatedEffectAnalysis;
using static Marvel.Cards.Run.AbilityResolutionAdmission;
using static Marvel.Cards.Run.AbilityInitiation;
using static Marvel.Cards.Run.AbilityEffectStructure;
using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

using static Marvel.Cards.Run.AbilityRepeatedDamageTrace;
using static Marvel.Cards.Run.AbilityRepeatedDamageAnalysis;
using static Marvel.Cards.Run.AbilityRepeatedSelectorTrace;
using static Marvel.Cards.Run.AbilityRepeatedStatusTrace;
namespace Marvel.Cards.Run;

internal static class AbilityRepeatedStatusTrace
{
    internal static int TraceStatusLimit(
        Card card, string status, AbilityAdmissionScope cast, HashSet<int> discarded,
        Dictionary<(int Card, string Field), long> modifiers)
    {
        if (status is not (Statuses.Stunned or Statuses.Confused))
        {
            return 1;
        }
        if (TraceModified(card, "stalwart", cast, discarded, modifiers) > 0)
        {
            return 0;
        }
        return TraceModified(card, "steady", cast, discarded, modifiers) > 0
            ? 2
            : 1;
    }

    internal static void TraceStatusesLeave(
        int cardId, AbilityAdmissionScope cast,
        Dictionary<(int Card, string Status), int> statusCounts,
        HashSet<(int Card, string Status)> statusChanges)
    {
        var statuses = statusCounts.Keys
            .Where(key => key.Card == cardId)
            .Select(key => key.Status)
            .Concat(cast.World.Areas
                .Where(area => area.Type == DeckType.StatusArea
                    && area.Host == cardId)
                .SelectMany(area => area.Cards)
                .Select(card => card.FaceId))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        foreach (string status in statuses)
        {
            TraceSetStatusCount(
                cast.World.Cards[cardId], status, 0, cast,
                statusCounts, statusChanges);
        }
    }

    internal static void TraceSetStatusCount(
        Card card, string status, int count, AbilityAdmissionScope cast,
        Dictionary<(int Card, string Status), int> statusCounts,
        HashSet<(int Card, string Status)> statusChanges)
    {
        var key = (card.ObjectId, status);
        int live = Statuses.Count(cast.World, card, status);
        if (count == live)
        {
            statusCounts.Remove(key);
        }
        else
        {
            statusCounts[key] = count;
        }
        if ((count > 0) == (live > 0))
        {
            statusChanges.Remove(key);
        }
        else
        {
            statusChanges.Add(key);
        }
    }

    internal static bool TraceStatusMakesVulnerable(
        Card card, string status, int count, int limit, AbilityAdmissionScope cast,
        HashSet<int> discarded,
        Dictionary<(int Card, string Field), long> modifiers) =>
        status is Statuses.Stunned or Statuses.Confused
        && limit > 0
        && count >= limit
        && TraceModified(
            card, "vulnerable", cast, discarded, modifiers) > 0;

    internal static bool AnotherCopyAttachedInTrace(
        Card current, AbilityAdmissionScope cast, HashSet<int> discarded)
    {
        int boardVillain = AbilityProjectedAttachmentHosts.BoardVillain(current, cast);
        string sourceTitle = cast.World.Facts.Title(cast.Source.FaceId);
        bool carried = boardVillain >= 0 && string.Equals(
            cast.World.Facts.Title(cast.World.Cards[boardVillain].FaceId),
            cast.World.Facts.Title(current.FaceId), StringComparison.Ordinal);
        return cast.World.Areas
            .Where(area => area.Host == current.ObjectId
                || carried && area.Host == boardVillain)
            .SelectMany(area => area.Cards)
            .Any(attached => attached.ObjectId != cast.Source.ObjectId
                && !discarded.Contains(attached.ObjectId)
                && string.Equals(
                    cast.World.Facts.Title(attached.FaceId), sourceTitle,
                    StringComparison.Ordinal));
    }

    internal static bool TraceRankedCandidatesInclude(
        List<Card> candidates, Card candidate, AbilityCardSelection.Ranked ranked,
        AbilitySelectorTraceContext trace)
    {
        var cast = trace.Cast;
        var discarded = trace.Discarded;
        var modifiers = trace.Modifiers;
        Card Read(Card among) => ranked.OnCorresponding
            ? AbilityCardFilterCorrespondence.Required(among, AbilityCardFilterCorrespondence.Traced(among, trace)) : among;
        long Rank(Card among) => Read(among) is var card ? ranked.By switch
        {
            AbilityCardRank.Threat => (trace.SchemeThreat
                ?? throw new RulesNotImplementedException("threat ranking requires projected scheme threat"))
                .GetValueOrDefault(card.ObjectId, card.Tokens.GetValueOrDefault("k_threat")),
            AbilityCardRank.Cost => cast.World.Facts.PrintedValue(
                card.FaceId, "Cost", cast.World.Players),
            AbilityCardRank.Attack => TraceModified(
                card, "attack", cast, discarded, modifiers),
            AbilityCardRank.PrintedHealth => EffectiveCards.BaseValue(
                card, cast.World.Facts, "HP", cast.World.Players),
            AbilityCardRank.RemainingHealth => Math.Max(0, EffectiveCards.BaseValue(
                card, cast.World.Facts, "HP", cast.World.Players)
                + TraceModified(card, "health", cast, discarded, modifiers) - card.Damage),
            _ => throw new InvalidOperationException("Unknown compiled rank in a projected selector"),
        } : 0;
        long extreme = ranked.Maximum ? candidates.Max(Rank) : candidates.Min(Rank);
        return Rank(candidate) == extreme;
    }

    internal static long MutationTotal(
        AbilityEffect node, AbilityAdmissionScope cast, RepeatedChange assumed, bool binding,
        long own,
        Func<AbilityEffect, long> childAmount)
    {
        if (node.OperationName() == "if")
        {
            var test = ConditionalOf(node, cast).Test;
            if (RepeatedTestCanChange(test, assumed)
                || binding && BindingCanChange(test))
            {
                long possible = ConditionalBranches((AbilityEffect.Conditional)node)
                    .Where(value => value is not null)
                    .Select(value => childAmount(value))
                    .DefaultIfEmpty(0)
                    .Max();
                return SaturatingSum(own, [possible]);
            }

            bool passes = Test(test, cast);
            long active = ConditionalBranch(node, passes ? "then" : "else") is { } branch
                ? childAmount(branch)
                : 0;
            return SaturatingSum(own, [active]);
        }

        var amounts = MutationChildren(node).Select(childAmount).ToList();

        // The engine chooses one option. Ordered and simultaneous children all
        // resolve, so only those amounts combine.
        long descendants = node.OperationName() switch
        {
            "choose" => amounts.DefaultIfEmpty(0).Max(),
            "forEach" => SaturatingMultiply(
                amounts.SingleOrDefault(), ForEachCount(node, cast)),
            _ => SaturatingSum(0, amounts),
        };
        return SaturatingSum(own, [descendants]);
    }

    internal static long SaturatingSum(long own, IEnumerable<long> rest)
        => AbilityAmounts.SaturatingSum(own, rest);

    internal static long SaturatingMultiply(long amount, long multiplier)
    {
        if (amount <= 0 || multiplier <= 0)
        {
            return 0;
        }
        return amount > long.MaxValue / multiplier
            ? long.MaxValue
            : amount * multiplier;
    }

    internal static bool CanExhaust(
        long amountPerFrame, int frames, long remaining) =>
        amountPerFrame > 0 && frames > 0
        && amountPerFrame >= (remaining + frames - 1) / frames;

    internal static IEnumerable<AbilityEffect> MutationChildren(AbilityEffect node) =>
        node.OperationName() is "attack" or "thwart"
            ? [EffectBody(node)]
            : ContinuationChildren(node);

    internal static IEnumerable<AbilityEffect> ContinuationChildren(AbilityEffect node) =>
        node.OperationName() switch
        {
            "choose" => ((AbilityEffect.Choose)node).Options,
            "chooseCard" or "eachPlayer" or "forEach" =>
                [EffectBody(node)],
            "eachTime" =>
            [
                EffectBody(node),
                EffectFollowing(node),
            ],
            "afterActivation" => [EffectBody(node)],
            "payOrEffect" or "payOrExhaust" => [EffectFollowing(node)],
            "thwartSchemes" or "distributeThreat" or "legalPractice" =>
                [((AbilityEffect.ThwartGroup)node).Thwart],
            _ => ResolutionChildren(node),
        };

    /// <summary>Whether this player-card effect can remove any threat.</summary>
    internal static bool CanRemoveThreat(AbilityEffect node, AbilityAdmissionScope cast)
    {
        var scheme = Find(ThreatSelectionOf(node, cast), cast);
        return scheme is not null
            && scheme.Tokens.GetValueOrDefault("k_threat") > 0
            && AbilityEventModifiers.ThreatRemovalAmount(EffectOf<AbilityEffect.RemoveThreat>(node, cast), cast.World, cast.Source, Amount(EffectOf<AbilityEffect.RemoveThreat>(node, cast).Amount, cast)) > 0
            && CanRemoveThreatFrom(node, cast, scheme);
    }

    internal static bool CanRemoveThreatFrom(AbilityEffect node, AbilityAdmissionScope cast, Card scheme) =>
        AbilityProgramQueries.CanRemoveThreat(
            cast.World, cast.Context.Program, scheme,
            OverriddenThreatRemovalSource(node, cast), cast.Context.Power == BasicPowers.ThwartVerb)
        && !(IsPlayerCard(cast) && MainScheme.CrisisBinds(cast.World, cast.World.Facts, scheme, AbilityIgnores.At(node, cast)))
        && ThwartReaches(node, cast, scheme);

    // rr:thwart.2.1 makes a labelled thwart one thwart, so a scheme a later sentence of it reaches
    // is thwarted and must be one the thwart may target then: rr:patrol.1, "The engaged player
    // cannot thwart the main scheme". The scheme the thwart was initiated against passed that
    // judgement when it was (ruling:ca713a04a3ff5491). That patrol binds a later scheme is ours:
    // no ruling asks it.
    private static bool ThwartReaches(AbilityEffect node, AbilityAdmissionScope cast, Card scheme) =>
        cast.Context.Power != BasicPowers.ThwartVerb
        || cast.World.Agenda.PlayerThwartOf(cast.Context.PowerOccurrence) is not { } thwart
        || thwart.Scheme == scheme.ObjectId
        || BasicPowers.Thwartable(cast.World, cast.World.Facts, Resolver(cast), AbilityIgnores.At(node, cast))
            .Any(candidate => candidate.ObjectId == scheme.ObjectId);

    internal static int OverriddenThreatRemovalSource(AbilityEffect node, AbilityAdmissionScope cast) =>
        EffectOf<AbilityEffect.RemoveThreat>(node, cast).OverridesCannotFrom is { } source
            ? Find(source, cast)?.ObjectId ?? -1
            : -1;

    /// <summary>Whether at least one named player can draw a card.</summary>
    internal static bool CanDraw(AbilityEffect node, AbilityAdmissionScope cast) =>
        EffectOf<AbilityEffect.Draw>(node, cast) is var draw
        && draw.Count > 0
        && Seats(draw.Players, cast).Any(player =>
            CanDraw(cast.World, player));

    internal static bool CanDraw(World world, int player) =>
        world.Seats[player].Deck.Cards.Count > 0;

    /// <summary>Whether an area a search names holds a card to look through.</summary>
    /// <remarks>
    /// ruling:3bdad6b3608ce352: a search needs only "1 or more cards" in the searched area, and
    /// knowing what it holds "does not prevent the search". Nothing here reads which cards those are.
    /// An area that is empty when the ability is initiated may hold a card once the cost or an
    /// earlier step has resolved; that such a search is admitted is ours.
    /// </remarks>
    internal static bool HasSearchableArea(AbilityEffect node, AbilityAdmissionScope cast)
    {
        if (AbilityCardFilterAreas.HoldsACard(EffectOf<AbilityEffect.Search>(node, cast).For, cast.Context.Query)) return true;
        var searched = SearchAreaTypes(node, cast);
        return cast.Reachability.CheckingInitiation
            && (cast.Reachability.PriorSteps.Any(step => MayChangeAnyArea(step, searched, cast))
                || cast.Reachability.PaymentCost is { } cost && CostMayChangeAnyArea(cost, searched, cast));
    }

}

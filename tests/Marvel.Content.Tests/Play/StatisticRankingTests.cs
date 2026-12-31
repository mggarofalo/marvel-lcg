using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>A ranking reads its statistic through the one reader, so each board gives the answer its own state holds.</summary>
public sealed class StatisticRankingTests
{
    // Wrecker, Thunderball, Piledriver and Bulldozer print SCH 2, 3, 2 and 1.
    private const int Thunderball = 1, Bulldozer = 3;

    [Theory]
    [InlineData(true, Thunderball)]
    [InlineData(false, Bulldozer)]
    [Rule("rr:modifiers")]
    public void ARankingBySchemeAnswersOnTheLiveProjectedAndTracedBoards(bool maximum, int expected)
    {
        var (_, groups, scope) = WreckingProjectionFixture.Create();
        var selection = ByScheme(maximum);
        var villain = groups[expected].Villain;

        Assert.Same(villain, Assert.Single(AbilityRuntimeQueries.Every(selection, scope.Context)));
        Assert.Same(villain, Assert.Single(AbilityAreaRankedSelection.Select(selection, new(scope.Context), scope.Context)));
        Assert.True(Traced(groups, villain, selection, scope, []));
        Assert.All(groups.Where(group => group.Villain != villain),
            group => Assert.False(Traced(groups, group.Villain, selection, scope, [])));
    }

    [Fact]
    [Rule("rr:modifiers")]
    public void AProjectedSchemeModifierChangesTheRankWithoutChangingTheLiveBoard()
    {
        // rr:modifiers: "Any time a new modifier is applied or removed, the entire quantity is
        // recalculated", so a board that holds one more modifier ranks by the value with it.
        var (_, groups, scope) = WreckingProjectionFixture.Create();
        var selection = ByScheme(maximum: true);
        var raised = groups[Bulldozer].Villain;
        var area = new AreaProjectionState(scope.Context);
        area.Modifiers[(raised.ObjectId, "scheme")] = 5;
        Dictionary<(int Card, string Field), long> modifiers = new() { [(raised.ObjectId, "scheme")] = 5 };

        Assert.Same(raised, Assert.Single(AbilityAreaRankedSelection.Select(selection, area, scope.Context)));
        Assert.True(Traced(groups, raised, selection, scope, modifiers));
        Assert.False(Traced(groups, groups[Thunderball].Villain, selection, scope, modifiers));
        Assert.Same(groups[Thunderball].Villain, Assert.Single(AbilityRuntimeQueries.Every(selection, scope.Context)));
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 3)]
    [Rule("rr:threat")]
    public void ALiveRankingByThreatReadsTheQuantitiesItsQueryIsAskedAbout(bool maximum, int expected)
    {
        // A query asked at one projected payment step carries the tokens that step leaves. Remaining
        // hit points already rank by them; threat ranks by the same overlay and not the board beneath.
        var (_, groups, scope) = WreckingProjectionFixture.Create();
        for (int index = 0; index < groups.Length; index++)
            groups[index].Scheme.PlaceTokens("k_threat", index + 1);
        var overlay = new AbilityQueryProjection(ImmutableDictionary<int, CardInstanceState>.Empty)
            .WithCounters(groups[0].Scheme, "k_threat", 8).WithCounters(groups[3].Scheme, "k_threat", 0);
        var query = scope.Context.Query with { Projection = overlay };
        var selection = new AbilityCardSelection.Ranked(
            new AbilityCardSelection.Filtered(new AbilityCardFilter([CardKind.EncounterSideScheme])), AbilityStatistics.Threat, maximum);

        Assert.Same(groups[expected].Scheme, Assert.Single(new AbilitySelectorEvaluation(query).Every(selection)));
        Assert.Equal(1, groups[0].Scheme.Tokens["k_threat"]);
    }

    [Fact]
    [Rule("rr:base-value")]
    public void ARankingByPrintedHitPointsIgnoresAModifierThatTheCurrentValueTakes()
    {
        // rr:base-value: a base value is "a defined value before modifiers are applied". A villain
        // that does not print the most hit points is given far more than any prints.
        var (world, groups, scope) = WreckingProjectionFixture.Create();
        var villains = new AbilityCardSelection.Filtered(new AbilityCardFilter([CardKind.EncounterVillain]));
        var printed = new AbilityCardSelection.Ranked(villains, AbilityStatistics.PrintedHealth, Maximum: true);
        var current = new AbilityCardSelection.Ranked(villains, AbilityStatistics.Current("health"), Maximum: true);
        var most = AbilityRuntimeQueries.Every(printed, scope.Context);
        var raised = groups.Select(group => group.Villain).First(villain => !most.Contains(villain));
        world.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect, "health", 100, Affects: raised.ObjectId));

        Assert.Equal(most, AbilityRuntimeQueries.Every(printed, scope.Context));
        Assert.Same(raised, Assert.Single(AbilityRuntimeQueries.Every(current, scope.Context)));
    }

    [Fact]
    [Rule("rr:sustained-damage")]
    public void ARankingByDamageKeepsEveryTiedCard()
    {
        // Ruling d2f7dc61103dead6: with several cards tied for the most, the choice among them is
        // made by a player, so the selection must hold each of them.
        var (_, groups, scope) = WreckingProjectionFixture.Create();
        groups[0].Villain.TakeDamage(1);
        groups[1].Villain.TakeDamage(3);
        groups[2].Villain.TakeDamage(3);
        var villains = new AbilityCardSelection.Filtered(new AbilityCardFilter([CardKind.EncounterVillain]));

        Assert.Equal([groups[1].Villain, groups[2].Villain],
            AbilityRuntimeQueries.Every(new AbilityCardSelection.Ranked(villains, AbilityStatistics.Damage, Maximum: true), scope.Context));
        Assert.Same(groups[3].Villain, Assert.Single(
            AbilityRuntimeQueries.Every(new AbilityCardSelection.Ranked(villains, AbilityStatistics.Damage, Maximum: false), scope.Context)));
    }

    private static bool Traced(
        EncounterDeckGroup[] groups, Card candidate, AbilityCardSelection.Ranked selection,
        AbilityAdmission.AbilityAdmissionScope scope, Dictionary<(int Card, string Field), long> modifiers) =>
        AbilityRepeatedStatusTrace.TraceRankedCandidatesInclude(
            groups.Select(group => group.Villain).ToList(), candidate, selection,
            new AbilitySelectorTraceContext(-1, scope, [], [], modifiers, []));

    private static AbilityCardSelection.Ranked ByScheme(bool maximum) =>
        new(new AbilityCardSelection.Filtered(new AbilityCardFilter([CardKind.EncounterVillain])), AbilityStatistics.Current("scheme"), maximum);
}

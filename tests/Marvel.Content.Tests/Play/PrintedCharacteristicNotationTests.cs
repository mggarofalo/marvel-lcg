using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>A printed value the card data does not give as a number is refused, never read as zero.</summary>
public sealed class PrintedCharacteristicNotationTests
{
    private const string Hela = "21136b";

    private static readonly AbilityStatistic PrintedHealth = new AbilityStatistic.Characteristic("health", Base: true);
    private static readonly AbilityStatistic Stage = new AbilityStatistic.Characteristic("printed_stage", Base: false);

    [Fact]
    [Rule("rr:hit-points")]
    public void RemainingHitPointsOfAnUnboundedDialRaiseOnEveryBoard()
    {
        // What is left of hit points that have no number is no number either.
        var (_, groups, scope) = WreckingProjectionFixture.Create(firstVillain: Hela);
        var hela = groups[0].Villain;
        var remaining = new AbilityStatistic.Quantity(AbilityCardQuantity.RemainingHealth);

        Assert.Throws<RulesNotImplementedException>(() => AbilityStatisticReading.Live(scope.Context.Query, remaining, hela));
        Assert.Throws<RulesNotImplementedException>(() =>
            AbilityStatisticReading.Projected(new AreaProjectionState(scope.Context), scope.Context, remaining, hela));
        Assert.Throws<RulesNotImplementedException>(() => AbilityStatisticReading.Traced(Trace(scope), remaining, hela));
    }

    [Fact]
    [Rule("rr:hit-points")]
    public void UnboundedPrintedHitPointsRaiseOnEveryBoard()
    {
        // Hela prints HP as unbounded. Zero would be a plausible wrong number: "the highest printed
        // hit points" would then rank her last.
        var (_, groups, scope) = WreckingProjectionFixture.Create(firstVillain: Hela);
        var hela = groups[0].Villain;

        Assert.Throws<RulesNotImplementedException>(() => AbilityStatisticReading.Live(scope.Context.Query, PrintedHealth, hela));
        Assert.Throws<RulesNotImplementedException>(() =>
            AbilityStatisticReading.Projected(new AreaProjectionState(scope.Context), scope.Context, PrintedHealth, hela));
        Assert.Throws<RulesNotImplementedException>(() => AbilityStatisticReading.Traced(Trace(scope), PrintedHealth, hela));
    }

    [Fact]
    [Rule("rr:per-player-icon")]
    public void PrintedHitPointsWithAPerPlayerIconReadTheNumberTimesThePlayers()
    {
        // Wrecker prints 14 hit points per player; the table has one player.
        var (world, groups, scope) = WreckingProjectionFixture.Create();

        Assert.Equal(14 * world.Players, AbilityStatisticReading.Live(scope.Context.Query, PrintedHealth, groups[0].Villain));
    }

    [Fact]
    [Rule("rr:non-numerical-variable")]
    public void AStagePrintedAsALetterAloneHasNoStageNumberAndReadsZero()
    {
        // Ruling c76378de0cc4c207: "A villain's 'stage number' corresponds to the roman or arabic
        // numeral in their top right corner. If a villain does not have either, then they have no
        // stage number." Wrecker prints stage A.
        var (_, groups, scope) = WreckingProjectionFixture.Create();
        var wrecker = groups[0].Villain;

        Assert.Equal(0, AbilityStatisticReading.Live(scope.Context.Query, Stage, wrecker));
        Assert.Equal(0, AbilityStatisticReading.Projected(new AreaProjectionState(scope.Context), scope.Context, Stage, wrecker));
        Assert.Equal(0, AbilityStatisticReading.Traced(Trace(scope), Stage, wrecker));
    }

    [Fact]
    public void AStagePrintedAsALetterAndANumeralRaisesUntilTheCardDataSeparatesTheNumeral()
    {
        // The same ruling: "A1 of Hela is her Stage 1, and A2 of Hela is her stage 2." The card data
        // holds "A2" whole, so the number is not read, and zero would be wrong.
        var (_, groups, scope) = WreckingProjectionFixture.Create(firstVillain: Hela);
        var hela = groups[0].Villain;

        Assert.Throws<RulesNotImplementedException>(() => AbilityStatisticReading.Live(scope.Context.Query, Stage, hela));
        Assert.Throws<RulesNotImplementedException>(() =>
            AbilityStatisticReading.Projected(new AreaProjectionState(scope.Context), scope.Context, Stage, hela));
        Assert.Throws<RulesNotImplementedException>(() => AbilityStatisticReading.Traced(Trace(scope), Stage, hela));
        Assert.Throws<RulesNotImplementedException>(() => AbilityStatisticReading.Live(
            scope.Context.Query, new AbilityStatistic.Characteristic("printed_stage", Base: true), hela));
    }

    private static AbilitySelectorTraceContext Trace(AbilityAdmission.AbilityAdmissionScope scope) =>
        new(-1, scope, [], [], [], []);
}

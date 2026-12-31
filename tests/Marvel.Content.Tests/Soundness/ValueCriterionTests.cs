using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>What a filter's printed-value criterion keeps, and what the largest group of a measure counts.</summary>
public sealed class ValueCriterionTests
{
    private const string Characters = "\"kind\":[\"hero\",\"alterEgo\",\"ally\"]";

    [Fact]
    [Rule("rr:printed")]
    public void ACriterionKeepsACardByTheValueItPrintsAndNotByItsCurrentValue()
    {
        // rr:printed: what is "physically printed on the card". Black Cat prints 2 hit points and
        // Spider-Man 10; five more hit points from a modifier do not make Black Cat print 6.
        var (context, mover, identity) = MeasureStatisticTests.Dealt();
        context.World.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect, "health", Amount: 5, Affects: mover.ObjectId));

        Assert.Equal([identity], Kept(context, "\"by\":\"health\",\"printed\":\"true\",\"atLeast\":6"));
        Assert.Equal(2, Kept(context, "\"by\":\"health\",\"printed\":\"true\",\"atLeast\":2").Count);
        Assert.Empty(Kept(context, "\"by\":\"health\",\"printed\":\"true\",\"atLeast\":11"));
    }

    [Fact]
    [Rule("rr:resource")]
    public void ACriterionCountsAPrintedCostAndThePrintedResourcesOfOneType()
    {
        // Black Cat costs 2 and prints one energy resource; an identity prints neither.
        var (context, mover, _) = MeasureStatisticTests.Dealt();

        Assert.Equal([mover], Kept(context, "\"by\":\"cost\",\"atLeast\":2"));
        Assert.Empty(Kept(context, "\"by\":\"cost\",\"atLeast\":3"));
        Assert.Equal([mover], Kept(context, "\"by\":\"printedResources\",\"atLeast\":1"));
        Assert.Equal([mover], Kept(context, "\"by\":\"printedResources\",\"resource\":\"energy\",\"atLeast\":1"));
        Assert.Empty(Kept(context, "\"by\":\"printedResources\",\"resource\":\"mental\",\"atLeast\":1"));
        Assert.Empty(Kept(context, "\"by\":\"printedResources\",\"resource\":\"energy\",\"atLeast\":2"));
        Assert.Equal(2, Kept(context, "\"by\":\"cost\",\"atLeast\":0").Count);
    }

    [Fact]
    public void TheMostCommonValueIsTheSizeOfTheLargestGroupOfCardsAndOfNoCardZero()
    {
        // Ruling 650f96ee0ca7dda4: "three events in her hand, which is the most common card type in
        // her hand, so Stryfe has 3 ATK". The number is of cards in the largest group, not of types.
        var (context, mover, _) = MeasureStatisticTests.Dealt();
        var evaluator = context.Evaluator();
        long Read(string of) => evaluator.Amount(MeasureSelectionLoweringTests.Lower("{\"measure\":{\"of\":" + of + ",\"mostCommon\":\"type\"}}"));
        var inPlay = context.Selectors().Every(new AbilityCardSelection.Filtered(new AbilityCardFilter([])));
        var groups = inPlay.GroupBy(card => context.World.Facts.Kind(card.FaceId)).Select(group => group.LongCount()).ToList();

        Assert.NotEqual(groups.Count, groups.Max());
        Assert.Equal(groups.Max(), Read("{\"select\":{}}"));
        Assert.Equal(1, Read("\"this\""));
        Assert.Equal(0, Read("{\"select\":{\"title\":\"Nobody\"}}"));
        // The count is read again of the board as it stands: one more ally makes the allies' group larger.
        long allies = Read("{\"select\":{\"kind\":\"ally\"}}");
        context.World.CreateCard(mover.FaceId, mover.Area);
        Assert.Equal(allies + 1, Read("{\"select\":{\"kind\":\"ally\"}}"));
    }

    [Fact]
    public void ACriterionAndTheMostCommonValueAreStatedFromTheirRecords()
    {
        var hitPoints = Filter("\"by\":\"health\",\"printed\":\"true\",\"atLeast\":6");
        var energy = Filter("\"by\":\"printedResources\",\"resource\":\"energy\",\"atLeast\":1");
        var cost = Filter("\"by\":\"cost\",\"atLeast\":2");

        Assert.Contains("with at least 6 printed hit points", AbilitySelectionPhrase.Of(hitPoints), StringComparison.Ordinal);
        Assert.Contains("with at least 1 printed energy resource", AbilitySelectionPhrase.Of(energy), StringComparison.Ordinal);
        Assert.DoesNotContain("resources", AbilitySelectionPhrase.Of(energy), StringComparison.Ordinal);
        Assert.Contains("with a printed cost of at least 2", AbilitySelectionPhrase.Of(cost), StringComparison.Ordinal);
        Assert.Equal("the number of cards that share the most common of the card types among this card", AbilityValuePhrase.Amount(
            MeasureSelectionLoweringTests.Lower("""{"measure":{"of":"this","mostCommon":"type"}}""")));
    }

    private static IReadOnlyList<Card> Kept(AbilityAdmissionContext context, string criterion) =>
        context.Selectors().Every(Filter(criterion));

    private static AbilityCardSelection Filter(string criterion) =>
        Assert.IsType<AbilityNumber.Count>(MeasureSelectionLoweringTests.Lower(
            "{\"count\":{\"select\":{" + Characters + ",\"value\":{" + criterion + "}}}}")).Cards;
}

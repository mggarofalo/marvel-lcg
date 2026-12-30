using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>What a choice offers when one of its options is to spend resources.</summary>
public sealed class SpendOptionTests
{
    // Ruling 83a89ecd98c0099b, on the card: "Sonic Boom is a choice, but you must choose an option that you can fulfill. If you cannot
    // fulfill either option, then you must do as much as you can, which typically means discarding
    // one or two different resource icons from your hand."

    // The general ruling the tests cite, which the rules graph records against rr:choose-option.1:
    // "When an encounter card ability has a player choose between multiple options, they must
    // choose the option they can fully resolve; if there isn't one, they must choose what they can
    // most fully resolve".
    private const string MostFully = "ruling:304a4798e0b453b4";

    // 01123 Sonic Boom: "Choose: Either spend [energy][mental][physical] resources, or exhaust
    // each character you control."
    [Theory]
    [Rule("rr:choose-option.1")]
    [Rule(MostFully)]
    [InlineData("emp", "ready", "spend,exhaust", "3", "YBR")]
    [InlineData("emp", "exhausted", "spend", "3", "YBR")]
    [InlineData("mp", "ready", "exhaust", null, null)]
    [InlineData("e", "ready", "exhaust", null, null)]
    [InlineData("none", "ready", "exhaust", null, null)]
    public void SonicBoomOffersEachOptionThatCanBeResolved(string hand, string board, string offered, string? cost, string? types)
    {
        // rr:choose-option.1: "they cannot choose an option that requires one or more targets if
        // there are no valid targets for that option", and no exhausted character is one
        // (rr:exhausted.1: "An exhausted card cannot be exhausted again until it is ready."). The
        // card's ruling: "If possible, you would have to spend the resources, if all the characters you
        // control are already exhausted."
        var prompt = SpendOptionOutcomes.Reached("01123", hand, board).Prompt!;

        Assert.Equal(offered.Split(','), prompt.Affordances.Select(option => option.Label));
        Assert.False(prompt.Cancellable);
        AssertPrice(prompt, cost, types);
    }

    [Theory]
    [Rule(MostFully)]
    [InlineData("mp", "2", "BR")]
    [InlineData("e", "1", "Y")]
    [InlineData("pp", "1", "R")]
    // A wild stands for the first type in written order that nothing else pays; that order is ours.
    [InlineData("ew", "2", "YB")]
    [InlineData("w", "1", "Y")]
    public void SonicBoomWithEveryCharacterExhaustedSpendsAsMuchOfItsPriceAsCanBePaid(string hand, string cost, string types)
    {
        // Neither option can be resolved in full: nothing is ready to exhaust and the hand cannot
        // pay all three types. The part of the price that can be paid is what must be spent.
        var (world, runner, held, prompt) = SpendOptionOutcomes.Reached("01123", hand, "exhausted");

        var spend = Assert.Single(prompt!.Affordances);
        Assert.Equal("spend", spend.Label);
        AssertPrice(prompt, cost, types);
        var option = Assert.Single(spend.CostOptions);
        int[] paying = [.. held.Take(int.Parse(cost, System.Globalization.CultureInfo.InvariantCulture))];
        Sequence.Answer(world, world.Facts, runner, prompt,
            new Decision(spend.Id, [], paying, Allocations: ResourcePayment.Allocate(option, paying)!), []);

        Assert.Equal(held.Count - paying.Length, world.Seats[1].Hand.Cards.Count);
        Assert.DoesNotContain(world.Seats[1].Hand.Cards, card => paying.Contains(card.ObjectId));
        Assert.All(world.Seats, seat => Assert.False(seat.IdentityCard.Ready));
        Assert.Null(Sequence.Work(world, world.Facts, runner, []));
    }

    [Fact]
    [Rule(MostFully)]
    public void SonicBoomWithNothingToSpendAndNothingReadyAsksNothing()
    {
        // As much as can be done is nothing. That the choice is then not asked is ours.
        Assert.Null(SpendOptionOutcomes.Reached("01123", "none", "exhausted").Prompt);
    }

    // 14028 Earthquake: "Choose: Either spend [physical][physical] resources, or exhaust your identity."
    [Theory]
    [Rule("rr:choose-option.1")]
    [Rule("rr:exhausted.1")]
    [InlineData("pp", "ready", "spend,exhaust", "2", "RR")]
    [InlineData("p", "ready", "exhaust", null, null)]
    [InlineData("pp", "exhausted", "spend", "2", "RR")]
    public void EarthquakeOffersEachOptionThatCanBeResolved(string hand, string board, string offered, string? cost, string? types)
    {
        // An exhausted identity cannot exhaust, so with the price in hand the spend is all that is left.
        var prompt = SpendOptionOutcomes.Reached("14028", hand, board).Prompt!;

        Assert.Equal(offered.Split(','), prompt.Affordances.Select(option => option.Label));
        AssertPrice(prompt, cost, types);
    }

    [Theory]
    [Rule(MostFully)]
    [InlineData("p")]
    [InlineData("w")]
    [InlineData("mp")]
    public void EarthquakeWithItsIdentityExhaustedSpendsTheOnePhysicalItCan(string hand)
    {
        var prompt = SpendOptionOutcomes.Reached("14028", hand, "exhausted").Prompt!;

        Assert.Equal("spend", Assert.Single(prompt.Affordances).Label);
        AssertPrice(prompt, "1", "R");
    }

    [Theory]
    [Rule(MostFully)]
    [InlineData("none")]
    [InlineData("e")]
    // No part of either option can be resolved. That the choice is then not asked is ours.
    public void EarthquakeWithNoPhysicalAndItsIdentityExhaustedAsksNothing(string hand) =>
        Assert.Null(SpendOptionOutcomes.Reached("14028", hand, "exhausted").Prompt);

    [Fact]
    [Rule("rr:choose-option.1")]
    public void BlindSideOffersItsThreeOptionsInPrintedOrder()
    {
        // 16145: "Choose one: -Exhaust the Milano. -Spend [physical][physical] resources.
        // -Stun the first player."
        var prompt = SpendOptionOutcomes.Reached("16145", "pp", "ready").Prompt!;

        Assert.Equal([0, 1, 2], prompt.Affordances.Select(option => option.Id));
        Assert.Equal(["Exhaust the Milano", "Spend 2 physical resources", "Stun the first player"],
            prompt.Affordances.Select(option => option.Description));
        AssertPrice(prompt, "2", "RR");
    }

    [Fact]
    [Rule(MostFully)]
    public void BlindSideSpendsNoPartOfItsPriceWhileAnotherOptionCanBeResolved()
    {
        // One physical and an exhausted Milano: the stun can be resolved in full, so it is the option.
        var prompt = SpendOptionOutcomes.Reached("16145", "p", "exhausted").Prompt!;

        Assert.Equal("Stun the first player", Assert.Single(prompt.Affordances).Description);
    }

    [Theory]
    [Rule(MostFully)]
    [InlineData("YB", "YBR", 0, "YB")]
    [InlineData("BR", "YBR", 0, "BR")]
    [InlineData("R", "YBR", 0, "R")]
    [InlineData("YY", "YBR", 0, "Y")]
    [InlineData("G", "YBR", 0, "Y")]
    [InlineData("GG", "YBR", 0, "YB")]
    [InlineData("YG", "YBR", 0, "YB")]
    [InlineData("R", "RR", 0, "R")]
    [InlineData("YYY", "", 4, "")]
    public void TheLargestPartOfAPriceKeepsAsManyOfItsResourcesAsCanBePaid(string generated, string types, int any, string kept)
    {
        var part = AbilitySpendOption.Largest(generated, new AbilityEffect.Spend(types, any))!;

        Assert.Equal(kept, part.Resources);
        Assert.Equal(any == 0 ? 0 : generated.Length, part.Generic);
    }

    [Theory]
    [Rule(MostFully)]
    [InlineData("", "YBR", 0)]
    [InlineData("B", "RR", 0)]
    [InlineData("", "", 2)]
    [InlineData("Y", "Y", 0)]
    public void NoPartOfAPriceIsLeftWhenNothingLessThanTheWholeCanBePaid(string generated, string types, int any) =>
        Assert.Null(AbilitySpendOption.Largest(generated, new AbilityEffect.Spend(types, any)));

    [Fact]
    [Rule("rr:cost.3")]
    public void PartOfAPriceOfNamedTypesAndANumberRaises() =>
        // No card prints such a price as an option; which of its resources would be kept is undecided.
        Assert.Throws<RulesNotImplementedException>(() => AbilitySpendOption.Largest("Y", new AbilityEffect.Spend("YB", 1)));

    private static void AssertPrice(Prompt prompt, string? cost, string? types)
    {
        var spend = prompt.Affordances.SingleOrDefault(option => option.Label == "spend");
        if (cost is null)
        {
            Assert.Null(spend);
            return;
        }
        var price = Assert.Single(spend!.CostOptions);
        Assert.Equal(cost, price.Cost);
        Assert.Equal([types!], price.Rule);
    }
}

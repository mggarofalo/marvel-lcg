using Marvel.Cards.Dsl;
using Xunit;

namespace Marvel.Content.Tests.Cards;

public sealed class AbilityCostLoweringTests
{
    private static readonly AbilityLocation Location = new("01005", 0, "cost");

    [Fact]
    public void DiscardAndEngageLowersAsOneArrowCost()
    {
        Assert.IsType<AbilityCost.DiscardUntilMinionEngaged>(Lower("""{"discardUntilMinionEngaged":"you"}"""));
        Assert.Throws<AbilityException>(() => Lower("""{"discardUntilMinionEngaged":"firstPlayer"}"""));
    }

    [Fact]
    public void NamedReturnRetainsItsPrintedTitle()
    {
        Assert.Equal(new AbilityCost.ReturnTitledToHand("Captain America's Shield"),
            Lower("""{"returnTitledToHand":"Captain America's Shield"}"""));
    }

    [Fact]
    public void EveryCoreArrowCostLowersWithoutAWorld()
    {
        var costs = AuthoredCards.Book.Abilities.Where(ability => ability.Cost is not null).ToList();
        Assert.NotEmpty(costs);
        foreach (var authored in costs)
        {
            // Macros expand before lowering, as the book lowering does.
            var ability = AbilityMacroExpansion.Expand(authored, 0, AuthoredCards.Book.Macros).Ability;
            var cost = ability.Cost!;
            Assert.IsAssignableFrom<AbilityCost>(AbilityLowering.Cost(
                Node(cost), new AbilityLocation(ability.Card, 0, "cost")));
        }
    }

    [Fact]
    public void CombinedCostRetainsOrderAndDistinctDamagePaymentSemantics()
    {
        var cost = Assert.IsType<AbilityCost.Sequence>(Lower(
            """{"and":[{"exhaust":"this"},{"dealDamage":{"cards":"you","amount":2}},{"takeDamage":{"cards":"you","amount":1}}]}"""));

        Assert.Collection(cost.Costs,
            first => Assert.Equal(new AbilityCost.Exhaust(AbilityCostCard.Source), first),
            second => Assert.Equal(new AbilityCost.Damage(AbilityCostCard.Identity, 2, false), second),
            third => Assert.Equal(new AbilityCost.Damage(AbilityCostCard.Identity, 1, true), third));
    }

    [Fact]
    public void PrintedAndGeneratedResourceCostsStayDistinct()
    {
        Assert.Equal(new AbilityCost.Spend("BYR", PrintedOnly: false),
            Lower("""{"spend":["mental","energy","physical"]}"""));
        Assert.Equal(new AbilityCost.Spend("BYR", PrintedOnly: true),
            Lower("""{"spend":{"printed":["mental","energy","physical"]}}"""));
    }

    // rr:resource.2: "There are four types of resources in the game: energy, mental, and
    // physical, and wild." A row writes a type by that name; the letters are the engine's.
    [Theory]
    [InlineData("energy", "Y")]
    [InlineData("mental", "B")]
    [InlineData("physical", "R")]
    [InlineData("wild", "G")]
    public void AResourceTypeIsWrittenByTheNameTheRulesGiveIt(string name, string letter)
    {
        Assert.Equal(new AbilityCost.Spend(letter, PrintedOnly: false), Lower($$"""{"spend":"{{name}}"}"""));
        Assert.Equal(new AbilityCost.Spend(letter + letter, PrintedOnly: false),
            Lower($$"""{"spend":["{{name}}","{{name}}"]}"""));
    }

    // rr:resource.3: "any type (or mix of types) of resources can be used to pay this cost".
    [Fact]
    public void ACountSpendsThatManyResourcesOfAnyType()
    {
        var spend = Assert.IsType<AbilityCost.Spend>(Lower("""{"spend":{"count":2}}"""));
        Assert.Equal("", spend.Resources);
        Assert.Equal(2, spend.Generic);
        Assert.False(spend.DistinctTypes);
        Assert.False(spend.PrintedOnly);
    }

    // rr:cost.5: "If multiple costs for a single card or ability require payment, those costs
    // must be paid simultaneously." The parts are joined by "and", in one flat list.
    [Theory]
    [InlineData("""{"seq":[{"exhaust":"this"},{"spend":"energy"}]}""", "'seq' cannot stand before the arrow")]
    [InlineData("""{"and":[{"exhaust":"this"}]}""", "two or more cost parts")]
    [InlineData("""{"and":[]}""", "two or more cost parts")]
    [InlineData("""{"and":{"exhaust":"this"}}""", "two or more cost parts")]
    [InlineData("""{"and":[{"exhaust":"this"},{"and":[{"spend":"energy"},{"discard":"this"}]}]}""", "does not nest")]
    public void TheJoinOfCostPartsHasOneSpelling(string cost, string message)
    {
        Assert.Contains(message, Assert.Throws<AbilityException>(() => Lower(cost)).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"spend":"Y"}""", "expected a resource type")]
    [InlineData("""{"spend":"YBR"}""", "expected a resource type")]
    [InlineData("""{"spend":["energy"]}""", "names two or more")]
    [InlineData("""{"spend":[]}""", "names two or more")]
    [InlineData("""{"spend":["energy","Y"]}""", "expected a resource type")]
    [InlineData("""{"spend":{}}""", "missing argument 'count'")]
    [InlineData("""{"spend":{"distinct":1}}""", "missing argument 'count'")]
    [InlineData("""{"spend":{"count":2,"distinct":2}}""", "expected the marker 1")]
    [InlineData("""{"spend":{"count":4,"distinct":1,"printed":"energy"}}""", "takes no other slot")]
    [InlineData("""{"spend":{"printed":"energy","count":1}}""", "takes no other slot")]
    [InlineData("""{"spend":{"printed":"Q"}}""", "expected a resource type")]
    [InlineData("""{"spend":{"generic":2}}""", "unknown argument 'generic'")]
    [InlineData("""{"spendDistinct":2}""", "not a cost operation")]
    [InlineData("""{"spendPrinted":"energy"}""", "not a cost operation")]
    public void EachResourcePriceHasOneSpelling(string cost, string message)
    {
        Assert.Contains(message, Assert.Throws<AbilityException>(() => Lower(cost)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FourDistinctResourcesAreTheMost()
    {
        Assert.Equal(4, Assert.IsType<AbilityCost.Spend>(Lower("""{"spend":{"count":4,"distinct":1}}""")).Amount);
    }

    [Fact]
    public void DistinctResourcesRetainTheirTypedConstraint()
    {
        var spend = Assert.IsType<AbilityCost.Spend>(Lower("""{"spend":{"count": 2, "distinct": 1}}"""));
        Assert.Equal(2, spend.Amount);
        Assert.True(spend.DistinctTypes);
    }

    [Fact]
    public void CostSelectionHasOneCheckedRange()
    {
        Assert.Equal(new AbilityCost.ExhaustChosen(AbilityCardQuery.HeroesAndAllies,
            new AbilityCostRange.UpTo(2)), Lower(
            """{"exhaustChosen":{"from":{"select":{"kind":["hero","ally"]} },"count":{"min":1,"max":2}}}"""));
        Assert.Equal(new AbilityCost.DiscardFromHand(new AbilityCostRange.Exact(2)),
            Lower("""{"discardFromHand":2}"""));
        Assert.Equal(new AbilityCost.DiscardFromHand(new AbilityCostRange.Any()),
            Lower("""{"discardFromHand":{"min":1}}"""));
    }

    [Fact]
    public void ATypedHandDiscardIsOneCardPrintingThatResource()
    {
        var discard = Assert.IsType<AbilityCost.DiscardFromHand>(Lower("""{"discardResourceFromHand":"physical"}"""));
        Assert.Equal(new AbilityCostRange.Exact(1), discard.Range);
        Assert.Equal(new AbilityHandFilter.PrintedResource('R'), discard.Filter);
        Assert.Null(Assert.IsType<AbilityCost.DiscardFromHand>(Lower("""{"discardFromHand":1}""")).Filter);
    }

    [Theory]
    [InlineData("{\"exhaustChosen\":{\"from\":{\"select\":{\"kind\":[\"hero\",\"ally\"]} },\"count\":{\"min\":0}}}", "at least one card")]
    [InlineData("{\"discardFromHand\":{\"min\":2}}", "at least one card")]
    [InlineData("{\"discardFromHand\":{\"max\":2}}", "missing argument 'min'")]
    [InlineData("{\"discardFromHand\":{\"min\":1,\"max\":0}}", "positive integer")]
    [InlineData("{\"discardFromHand\":{\"min\":1,\"most\":2}}", "most")]
    [InlineData("{\"exhaustChosen\":{\"from\":\"theVillain\"}}", "supported exhaust-cost relation")]
    [InlineData("{\"exhaustChosen\":{\"from\":{\"select\":{\"kind\":[\"hero\",\"ally\"]} },\"anyNumber\":\"true\"}}", "anyNumber")]
    [InlineData("{\"discardAnyFromHand\":\"yourHand\"}", "not a cost operation")]
    [InlineData("{\"discardUpToFromHand\":2}", "not a cost operation")]
    [InlineData("{\"discardFromHand\":0}", "positive integer")]
    [InlineData("{\"returnTitledToHand\":\" \"}", "nonempty printed title")]
    [InlineData("{\"discardFromHand\":2147483648}", "exceeds the engine range")]
    [InlineData("{\"removeCounters\":{\"card\":\"this\",\"counter\":\"\",\"count\":1}}", "nonempty counter")]
    [InlineData("{\"removeCounters\":{\"card\":\"this\",\"counter\":\"web\",\"count\":0}}", "positive integer")]
    [InlineData("{\"takeDamage\":{\"cards\":\"chosen\",\"amount\":1}}", "not a card supported by this cost")]
    [InlineData("{\"takeDamage\":{\"cards\":\"you\",\"amount\":1,\"ignorePrevention\":1}}", "unknown argument")]
    [InlineData("{\"spend\":{\"count\": 0, \"distinct\": 1}}", "positive integer")]
    [InlineData("{\"spend\":{\"count\": 5, \"distinct\": 1}}", "exceeds the resource types")]
    [InlineData("{\"spend\":\"Q\"}", "expected a resource type")]
    [InlineData("{\"discardResourceFromHand\":\"Q\"}", "expected a resource type")]
    [InlineData("{\"spend\":{\"count\":\"anyNumber\"}}", "names one type with 'resource'")]
    [InlineData("{\"spend\":{\"count\":\"anyNumber\",\"resource\":\"energy\",\"distinct\":1}}", "a chosen number of resources is of one type")]
    [InlineData("{\"spend\":{\"count\":2,\"resource\":\"energy\"}}", "written as a list of that type")]
    [InlineData("{\"spend\":{\"count\":\"anyNumber\",\"resource\":\"gold\"}}", "expected a resource type")]
    [InlineData("{\"draw\":{\"player\":\"you\",\"count\":1}}", "not a cost operation")]
    public void InvalidCostsAreRejectedBeforePayment(string json, string expected)
    {
        var failure = Assert.Throws<AbilityException>(() => Lower(json));

        Assert.Contains("'01005' ability 0 at 'cost/", failure.Message, StringComparison.Ordinal);
        Assert.Contains(expected, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACombinedCostCannotHideAnInvalidLaterComponent()
    {
        var failure = Assert.Throws<AbilityException>(() => Lower(
            """{"and":[{"exhaust":"this"},{"discardFromHand":"one"}]}"""));

        Assert.Contains("cost/and/1/discardFromHand", failure.Message, StringComparison.Ordinal);
    }

    private static AbilityCost Lower(string json)
    {
        var cost = AbilityCatalog.Parse($$$"""
            {"cards":[{"card":"01005","abilities":[{
              "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
              "cost":{{{json}}},"effect":{"draw":{"player":"you","count":1}}
            }]}]}
            """).Abilities[0].Cost!;
        return AbilityLowering.Cost(Node(cost), Location);
    }

    private static AbilityValue.Map Node(AbilityNode node) =>
        new(new Dictionary<string, AbilityValue>(StringComparer.Ordinal) { [node.Kind] = node.Argument });
}

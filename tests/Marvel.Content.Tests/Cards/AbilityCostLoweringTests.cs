using Marvel.Cards.Dsl;
using Xunit;

namespace Marvel.Content.Tests.Cards;

public sealed class AbilityCostLoweringTests
{
    private static readonly AbilityLocation Location = new("01005", 0, "cost");

    [Fact]
    public void DiscardAndEngageLowersAsOneArrowCost()
    {
        Assert.IsType<AbilityCostEffect.DiscardUntilMinionEngaged>(Part("""{"discardUntilMinionEngaged":"you"}"""));
        Assert.Throws<AbilityException>(() => Lower("""{"discardUntilMinionEngaged":"firstPlayer"}"""));
    }

    [Fact]
    public void NamedReturnRetainsItsPrintedTitle()
    {
        var move = Assert.IsType<AbilityEffect.MoveCard>(
            Part("""{"moveCard":{"card":{"select":{"title":"Captain America's Shield","controller":"you"}},"to":"ownerHand"}}"""));
        Assert.Equal("Captain America's Shield", AbilityCostShape.Title(move.Cards));
    }

    // The text before the arrow is lowered as an effect and held to what a payment performs:
    // a fixed card (this, you or a titled card you control) and a fixed positive amount.
    [Fact]
    public void ACostWordLowersToTheEffectRecordItsPaymentReads()
    {
        var titled = Part("""{"exhaust":{"select":{"title":"Helicarrier","controller":"you"}}}""");
        Assert.Equal(AbilityCardInstruction.Exhaust, Assert.IsType<AbilityEffect.CardAction>(titled).Instruction);
        Assert.Equal("Helicarrier", AbilityCostShape.Title(AbilityCostShape.Card(titled)!));
        var exhaust = Part("""{"exhaust":"you"}""");
        Assert.Equal(AbilityCardInstruction.Exhaust, Assert.IsType<AbilityEffect.CardAction>(exhaust).Instruction);
        Assert.True(AbilityCostShape.IsYou(AbilityCostShape.Card(exhaust)));
        Assert.False(AbilityCostShape.ExhaustsThis(exhaust));
        Assert.True(AbilityCostShape.ExhaustsThis(Part("""{"exhaust":"this"}""")));
        Assert.True(AbilityCostShape.DiscardsThis(Part("""{"discard":{"card":"this"}}""")));
        var returned = Assert.IsType<AbilityEffect.MoveCard>(Part("""{"moveCard":{"card":"this","to":"ownerHand"}}"""));
        Assert.Equal(new AbilityCardSelection.Bound(AbilityCardBinding.This), returned.Cards);
        Assert.Equal(2, AbilityCostShape.Amount(Assert.IsType<AbilityEffect.PlaceThreat>(
            Part("""{"placeThreat":{"scheme":"theMainScheme","amount":2}}""")).Amount));
        var counters = Assert.IsType<AbilityCounterEffect.RemoveCounters>(Part("""{"removeCounters":{"card":"this","counter":"web","count":1}}"""));
        Assert.Equal((new AbilityCardSelection.Bound(AbilityCardBinding.This), "web", new AbilityNumber.Constant(1)), ((AbilityCardSelection.Bound)counters.Card, counters.Counter, counters.Count));
        var heal = Assert.IsType<AbilityEffect.Heal>(Part("""{"heal":{"card":"you","amount":2}}"""));
        Assert.True(AbilityCostShape.IsYou(heal.Card));
        Assert.Equal(2, AbilityCostShape.Amount(heal.Amount));
        var dealt = Assert.IsType<AbilityEffect.Damage>(Part("""{"dealDamage":{"cards":"this","amount":2}}"""));
        Assert.Equal((false, 2L), (dealt.Taken, AbilityCostShape.Amount(dealt.Amount)));
        Assert.False(AbilityCostShape.IsYou(dealt.Cards));
        var taken = Assert.IsType<AbilityEffect.Damage>(Part("""{"takeDamage":{"cards":"you","amount":1}}"""));
        Assert.Equal((true, 1L), (taken.Taken, AbilityCostShape.Amount(taken.Amount)));
        Assert.True(AbilityCostShape.IsYou(taken.Cards));
        var top = Assert.IsType<AbilityEffect.DiscardTop>(Part("""{"discardTop":{"from":"encounterDeck","count":1}}"""));
        Assert.Equal((AbilitySearchArea.EncounterDeck, 1), (top.From, AbilityCostShape.Count(top.Count)));
        Assert.Equal(1, AbilityCostShape.RandomDiscards(Part("""{"discard":{"atRandom":{"player":"you","count":1}}}""")));
        Assert.Null(AbilityCostShape.RandomDiscards(exhaust));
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
            Assert.NotEmpty(AbilityLowering.Cost(
                Node(cost), new AbilityLocation(ability.Card, 0, "cost")));
        }
    }

    [Fact]
    public void CombinedCostRetainsOrderAndDistinctDamagePaymentSemantics()
    {
        var cost = Lower(
            """{"and":[{"exhaust":"this"},{"dealDamage":{"cards":"you","amount":2}},{"takeDamage":{"cards":"you","amount":1}}]}""");

        Assert.Collection(cost,
            first => Assert.True(AbilityCostShape.ExhaustsThis(first)),
            second => Assert.Equal((false, 2L), (Assert.IsType<AbilityEffect.Damage>(second).Taken, AbilityCostShape.Amount(((AbilityEffect.Damage)second).Amount))),
            third => Assert.Equal((true, 1L), (Assert.IsType<AbilityEffect.Damage>(third).Taken, AbilityCostShape.Amount(((AbilityEffect.Damage)third).Amount))));
    }

    [Fact]
    public void PrintedAndGeneratedResourceCostsStayDistinct()
    {
        Assert.Equal(new AbilityEffect.Spend("BYR", 0),
            Part("""{"spend":["mental","energy","physical"]}"""));
        Assert.Equal(new AbilityEffect.Spend("BYR", 0, PrintedOnly: true),
            Part("""{"spend":{"printed":["mental","energy","physical"]}}"""));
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
        Assert.Equal(new AbilityEffect.Spend(letter, 0), Part($$"""{"spend":"{{name}}"}"""));
        Assert.Equal(new AbilityEffect.Spend(letter + letter, 0),
            Part($$"""{"spend":["{{name}}","{{name}}"]}"""));
    }

    // rr:resource.3: "any type (or mix of types) of resources can be used to pay this cost".
    [Fact]
    public void ACountSpendsThatManyResourcesOfAnyType()
    {
        var spend = Assert.IsType<AbilityEffect.Spend>(Part("""{"spend":{"count":2}}"""));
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
    [InlineData("""{"spendDistinct":2}""", "not a supported effect operation")]
    [InlineData("""{"spendPrinted":"energy"}""", "not a supported effect operation")]
    public void EachResourcePriceHasOneSpelling(string cost, string message)
    {
        Assert.Contains(message, Assert.Throws<AbilityException>(() => Lower(cost)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FourDistinctResourcesAreTheMost()
    {
        Assert.Equal(new AbilityEffect.Spend("", 4, DistinctTypes: true), Part("""{"spend":{"count":4,"distinct":1}}"""));
    }

    [Fact]
    public void DistinctResourcesRetainTheirTypedConstraint()
    {
        var spend = Assert.IsType<AbilityEffect.Spend>(Part("""{"spend":{"count": 2, "distinct": 1}}"""));
        Assert.Equal(2, spend.Generic);
        Assert.True(spend.DistinctTypes);
    }

    [Fact]
    public void CostSelectionHasOneCheckedRange()
    {
        var allies = Choice("""{"chooseCard":{"from":{"select":{"kind":"ally","controller":"you"}},"count":{"upTo":2},"effect":{"exhaust":"chosen"}}}""");
        Assert.Equal((true, new AbilityCostRange.UpTo(2)), (allies.Exhausts, allies.Count));
        Assert.True(allies.Filter.SelectsAlliesYouControl);
        var avengers = Choice("""{"chooseCard":{"from":{"select":{"kind":["hero","alterEgo","ally"],"controller":"you","trait":"AVENGER"}},"effect":{"exhaust":"chosen"}}}""");
        Assert.Equal((true, new AbilityCostRange.Exact(1), "AVENGER"), (avengers.Exhausts, avengers.Count, avengers.Filter.Trait));
        Assert.True((avengers.Filter with { Trait = null }).SelectsCharactersYouControl);
        var two = Choice("""{"chooseCard":{"from":{"select":{"in":"yourHand"}},"count":2,"effect":{"discard":"chosen"}}}""");
        Assert.Equal((true, new AbilityCostRange.Exact(2)), (two.Discards, two.Count));
        var any = Choice("""{"chooseCard":{"from":{"select":{"in":"yourHand"}},"count":"anyNumber","effect":{"discard":"chosen"}}}""");
        Assert.Equal((true, new AbilityCostRange.Any()), (any.Discards, any.Count));
        var scheme = Choice("""{"chooseCard":{"from":{"select":{"kind":["mainScheme","sideScheme"]}}}}""");
        Assert.True(scheme.ChoosesScheme);
        Assert.False(scheme.ChoosesFromDiscard);
        var discarded = Choice("""{"chooseCard":{"from":{"select":{"in":"yourDiscardPile","trait":"PREPARATION"}}}}""");
        Assert.True(discarded.ChoosesFromDiscard);
        Assert.Equal("PREPARATION", discarded.Filter.Trait);
    }

    [Fact]
    public void ATypedHandDiscardIsOneCardPrintingThatResource()
    {
        var discard = Choice(
            """{"chooseCard":{"from":{"select":{"in":"yourHand","resource":"physical"}},"effect":{"discard":"chosen"}}}""");
        Assert.Equal(new AbilityCostRange.Exact(1), discard.Count);
        Assert.Equal('R', discard.Filter.Resource);
        Assert.Null(Choice(
            """{"chooseCard":{"from":{"select":{"in":"yourHand"}},"effect":{"discard":"chosen"}}}""").Filter.Resource);
        Assert.Equal(["Hero"], Choice(
            """{"chooseCard":{"from":{"select":{"in":"yourHand","class":"Hero"}},"effect":{"discard":"chosen"}}}""").Filter.Classes);
    }

    [Theory]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourHand\"}},\"count\":0,\"effect\":{\"discard\":\"chosen\"}}}", "positive integer")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourHand\"}},\"count\":{\"upTo\":0},\"effect\":{\"discard\":\"chosen\"}}}", "positive integer")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourHand\"}},\"count\":{\"min\":1},\"effect\":{\"discard\":\"chosen\"}}}", "unknown argument 'min'")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourHand\"}},\"count\":2147483648,\"effect\":{\"discard\":\"chosen\"}}}", "exceeds the engine range")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourHand\",\"resource\":\"Q\"}},\"effect\":{\"discard\":\"chosen\"}}}", "expected a resource type")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourHand\",\"resource\":\"energy\",\"class\":\"Hero\"}},\"effect\":{\"discard\":\"chosen\"}}}", "one printed resource or one classification at most")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourHand\",\"trait\":\"TECH\"}},\"effect\":{\"discard\":\"chosen\"}}}", "one printed resource or one classification at most")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourHand\"}},\"effect\":{\"ready\":\"chosen\"}}}", "an exhaust or a discard of it")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourHand\"}},\"effect\":{\"discard\":\"this\"}}}", "an exhaust or a discard of it")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourHand\"}}}}", "a cost only chooses a scheme in play or a card with a trait in your discard pile")]
    [InlineData("{\"chooseCard\":{\"from\":\"theVillain\",\"effect\":{\"exhaust\":\"chosen\"}}}", "a cost choice is made from a select")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"kind\":[\"hero\",\"ally\"]}},\"effect\":{\"exhaust\":\"chosen\"}}}", "supported exhaust-cost relation")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"kind\":\"ally\",\"controller\":\"you\"}},\"anyNumber\":\"true\",\"effect\":{\"exhaust\":\"chosen\"}}}", "anyNumber")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"kind\":\"ally\",\"controller\":\"you\"}},\"effect\":{\"exhaust\":\"chosen\"},\"as\":\"paid\"}}", "unknown argument 'as'")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"kind\":[\"mainScheme\",\"sideScheme\"]}},\"count\":2}}", "a cost that only chooses chooses one card")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourDiscardPile\"}}}}", "a cost only chooses a scheme in play or a card with a trait in your discard pile")]
    [InlineData("{\"exhaustChosen\":{\"from\":\"theVillain\"}}", "not a supported effect operation")]
    [InlineData("{\"discardFromHand\":1}", "not a supported effect operation")]
    [InlineData("{\"discardResourceFromHand\":\"physical\"}", "not a supported effect operation")]
    [InlineData("{\"discardClassFromHand\":\"Hero\"}", "not a supported effect operation")]
    [InlineData("{\"chooseFromDiscard\":\"PREPARATION\"}", "not a supported effect operation")]
    [InlineData("{\"chooseScheme\":\"chosen\"}", "not a supported effect operation")]
    [InlineData("{\"discardAnyFromHand\":\"yourHand\"}", "not a supported effect operation")]
    [InlineData("{\"discardUpToFromHand\":2}", "not a supported effect operation")]
    [InlineData("{\"returnTitledToHand\":\"Helicarrier\"}", "not a supported effect operation")]
    [InlineData("{\"exhaustTitled\":\"Helicarrier\"}", "not a supported effect operation")]
    [InlineData("{\"placeThreatOnMainScheme\":1}", "not a supported effect operation")]
    [InlineData("{\"removeCounters\":{\"card\":\"this\",\"counter\":\"\",\"count\":1}}", "nonempty counter")]
    [InlineData("{\"removeCounters\":{\"card\":\"this\",\"counter\":\"web\",\"count\":0}}", "positive integer")]
    [InlineData("{\"takeDamage\":{\"cards\":\"chosen\",\"amount\":1}}", "not a card supported by this cost")]
    [InlineData("{\"takeDamage\":{\"cards\":\"you\",\"amount\":1,\"ignorePrevention\":1}}", "unknown argument")]
    [InlineData("{\"spend\":{\"count\": 0, \"distinct\": 1}}", "positive integer")]
    [InlineData("{\"spend\":{\"count\": 5, \"distinct\": 1}}", "exceeds the resource types")]
    [InlineData("{\"spend\":\"Q\"}", "expected a resource type")]
    [InlineData("{\"spend\":{\"count\":\"anyNumber\"}}", "names one type with 'resource'")]
    [InlineData("{\"spend\":{\"count\":\"anyNumber\",\"resource\":\"energy\",\"distinct\":1}}", "a chosen number of resources is of one type")]
    [InlineData("{\"spend\":{\"count\":2,\"resource\":\"energy\"}}", "written as a list of that type")]
    [InlineData("{\"spend\":{\"count\":\"anyNumber\",\"resource\":\"gold\"}}", "expected a resource type")]
    [InlineData("{\"draw\":{\"player\":\"you\",\"count\":1}}", "'draw' cannot stand before the arrow")]
    [InlineData("{\"ready\":\"this\"}", "'ready' cannot stand before the arrow")]
    [InlineData("{\"exhaust\":\"theVillain\"}", "not a card supported by this cost")]
    [InlineData("{\"exhaust\":{\"select\":{\"title\":\"Helicarrier\"}}}", "not a card supported by this cost")]
    [InlineData("{\"exhaust\":{\"select\":{\"title\":\"Helicarrier\",\"controller\":\"you\",\"kind\":\"support\"}}}", "not a card supported by this cost")]
    [InlineData("{\"moveCard\":{\"card\":\"this\",\"to\":\"removedFromGame\"}}", "returns this card, or a titled card you control")]
    [InlineData("{\"moveCard\":{\"cards\":\"this\",\"to\":\"ownerHand\"}}", "returns this card, or a titled card you control")]
    [InlineData("{\"moveCard\":{\"card\":\"you\",\"to\":\"ownerHand\"}}", "returns this card, or a titled card you control")]
    [InlineData("{\"heal\":{\"card\":\"you\",\"amount\":0}}", "positive integer")]
    [InlineData("{\"dealDamage\":{\"cards\":\"this\",\"amount\":0}}", "positive integer")]
    [InlineData("{\"dealDamage\":{\"cards\":\"this\",\"amount\":1,\"ignoresTough\":1}}", "names a card and an amount only")]
    [InlineData("{\"placeThreat\":{\"scheme\":\"this\",\"amount\":1}}", "goes on 'theMainScheme'")]
    [InlineData("{\"placeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":0}}", "positive integer")]
    [InlineData("{\"discardTop\":{\"from\":\"yourDeck\",\"count\":1,\"player\":\"each\"}}", "from your deck or the encounter deck")]
    [InlineData("{\"discardTop\":{\"from\":\"yourDeck\",\"count\":0}}", "positive integer")]
    [InlineData("{\"discard\":{\"atRandom\":{\"player\":\"each\",\"count\":1}}}", "a fixed positive count from your hand")]
    public void InvalidCostsAreRejectedBeforePayment(string json, string expected)
    {
        var failure = Assert.Throws<AbilityException>(() => Lower(json));

        Assert.Contains("'01005' ability 0 at 'cost/", failure.Message, StringComparison.Ordinal);
        Assert.Contains(expected, failure.Message, StringComparison.Ordinal);
    }

    // One payment decision carries one list of chosen cards (rr:initiating-abilities.step.5),
    // so a second choice in one cost raises by name until the decision can answer each.
    [Fact]
    public void TwoChoicesInOneCostRaiseByName()
    {
        var failure = Assert.Throws<Marvel.Rules.Play.RulesNotImplementedException>(() => Lower(
            """{"and":[{"chooseCard":{"from":{"select":{"kind":"ally","controller":"you"}},"effect":{"exhaust":"chosen"}}},{"chooseCard":{"from":{"select":{"in":"yourHand"}},"effect":{"discard":"chosen"}}}]}"""));

        Assert.Contains("two choices in one cost", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACombinedCostCannotHideAnInvalidLaterComponent()
    {
        var failure = Assert.Throws<AbilityException>(() => Lower(
            """{"and":[{"exhaust":"this"},{"chooseCard":{"from":{"select":{"in":"yourHand"}},"count":"one","effect":{"discard":"chosen"}}}]}"""));

        Assert.Contains("cost/and/1/chooseCard/count", failure.Message, StringComparison.Ordinal);
    }

    private static AbilityEffect Part(string json) => Assert.Single(Lower(json));

    private static AbilityCostEffect.ChooseCards Choice(string json) => Assert.IsType<AbilityCostEffect.ChooseCards>(Part(json));

    private static System.Collections.Immutable.ImmutableArray<AbilityEffect> Lower(string json)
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

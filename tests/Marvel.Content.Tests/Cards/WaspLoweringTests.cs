using Marvel.Cards.Dsl;
using Xunit;

namespace Marvel.Content.Tests.Cards;

// Malformed shapes of the vocabulary the Wasp pack added are refused before gameplay.
public sealed class WaspLoweringTests
{
    [Theory]
    [InlineData("""{SEL,"as":"hit","effect":{"dealDamage":{"cards":{"bound":"hit"},"total":0}}}""", "positive integer")]
    [InlineData("""{SEL,"count":2,"as":"hit","effect":{"dealDamage":{"cards":{"bound":"hit"},"total":4}}}""", "cannot also count its targets")]
    [InlineData("""{SEL,"as":"hit","effect":{"dealDamage":{"cards":{"bound":"hit"},"total":4,"amount":2}}}""", "an amount for each card or a total to divide, not both")]
    [InlineData("""{SEL,"as":"hit","effect":{"dealDamage":{"cards":{"bound":"hit"},"amount":1}}}""", "states how many it chooses with 'count', or divides a 'total'")]
    [InlineData("""{SEL,"as":"hit","effect":{"seq":[{"dealDamage":{"cards":{"bound":"hit"},"total":4}},{"draw":{"player":"you","count":1}}]}}""", "has one effect")]
    [InlineData("""{SEL,"effect":{"dealDamage":{"cards":"chosen","amount":1}}}""", "names its targets with 'as'")]
    [InlineData("""{"target":"chosen","effect":{"dealDamage":{"cards":"chosen","total":4}}}""", "a total is divided by the one instruction of a power aimed at a selection")]
    public void ADividedAttackRefusesAnyOtherShape(string attack, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Book(Action($$"""{"attack":{{attack.Replace("SEL", Selection)}}}""")));
        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    private const string Selection = "\"target\":{ \"select\": { \"kind\": [\"villain\", \"minion\"] } }";

    [Fact]
    public void ADividedAttackHoldsItsTotalAndItsInstructionCountsOneForEachPoint()
    {
        var program = AbilityLowering.Book(Action("""{"attack":{"target":{ "select": { "kind": ["villain", "minion"] } },"as":"hit","effect":{"dealDamage":{"cards":{"bound":"hit"},"total":4}}}}"""));
        var power = Assert.IsType<AbilityEffect.Power>(Assert.Single(program.On("13006")).Effect);
        Assert.True(power.Distributed);
        Assert.Equal("hit", power.Name);
        Assert.Equal(new AbilityNumber.Constant(4), power.TargetCount);
        var damage = Assert.IsType<AbilityEffect.AttackDamage>(power.Effect);
        Assert.True(damage.Distributed);
        Assert.Equal(new AbilityNumber.Constant(1), damage.Amount);
        Assert.Equal(new AbilityCardSelection.Named("hit") { Several = true }, damage.Cards);
    }

    [Theory]
    [InlineData("""{"card":{"inForm":{"player":"you","form":"hero"}},"statuses":[]}""", "nonempty list")]
    [InlineData("""{"card":{"inForm":{"player":"you","form":"hero"}},"statuses":["stunned","stunned"]}""", "distinct")]
    [InlineData("""{"card":{"inForm":{"player":"you","form":"hero"}},"statuses":["dazed"]}""", "not a status kind")]
    [InlineData("""{"card":{"inForm":{"player":"you","form":"hero"}},"statuses":["stunned"],"kind":"x"}""", "kind")]
    public void AStatusFilterRefusesAnyOtherShape(string from, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Book(Action(
            """{"chooseCard":{"from":{"statusCardsOn":""" + from + """},"effect":{"discard":"chosen"}}}""")));
        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AStatusFilterLowersItsKinds()
    {
        var program = AbilityLowering.Book(Action(
            """{"chooseCard":{"from":{"statusCardsOn":{"card":{"inForm":{"player":"you","form":"hero"}},"statuses":["stunned","confused"]}},"effect":{"discard":"chosen"}}}"""));
        var choose = Assert.IsType<AbilityEffect.ChooseCard>(Assert.Single(program.On("13006")).Effect);
        var from = Assert.IsType<AbilityCardSelection.StatusCardsOn>(choose.From);
        Assert.Equal(["stunned", "confused"], from.Statuses);
    }

    [Theory]
    [InlineData("""{"card":"this","resource":"mental"}""", "only energy")]
    [InlineData("""{"card":"you","resource":"energy"}""", "this")]
    public void ATypedOverpaymentAdmitsOnlyThisCardsEnergy(string excess, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Book(Action(
            """{"placeCounters":{"card":"this","counter":"pym","count":{"entryResourceExcess":""" + excess + """}}}""")));
        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ADiscardShuffleRefusesAnUnknownResource()
    {
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Book(Action(
            """{"chooseDiscardToShuffle":{"max":2,"min":0,"differentTitles":"false","resource":"Q"}}""")));
        Assert.Contains("resource", failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"exhaustAnyNumber":{}}""", "from")]
    [InlineData("""{"exhaustAnyNumber":{"from":{"select":{"kind":["hero","alterEgo","ally"],"controller":"you"} },"max":2}}""", "max")]
    public void AnAnyNumberExhaustionRefusesAnyOtherShape(string effect, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Book(Action(effect)));
        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    internal static AbilityBook Action(string effect) => AbilityCatalog.Parse($$"""
        {"cards":[{"card":"13006","abilities":[{
          "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this","form":"hero"},
          "labels":["attack"],
          "effect":{{effect}}}]}]}
        """);
}

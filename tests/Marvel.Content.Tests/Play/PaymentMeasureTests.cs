using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>What a measure over a payment reads, and what it refuses because the engine does not keep it.</summary>
public sealed class PaymentMeasureTests
{
    private const string Energy = "01088", Genius = "01089";

    [Theory]
    [InlineData("", new[] { Energy, Energy, Energy }, 3)]
    [InlineData(",\"resource\":\"energy\"", new[] { Energy, Energy, Energy }, 3)]
    [InlineData(",\"resource\":\"mental\"", new[] { Energy, Energy, Energy }, 0)]
    [InlineData(",\"resource\":\"mental\"", new[] { Genius, Genius }, 1)]
    [InlineData(",\"resource\":\"physical\"", new[] { Genius, Genius }, 0)]
    [InlineData(",\"resource\":\"energy\"", new[] { Energy, Energy }, 1)]
    [Rule("rr:cost.4.1")]
    public void OverpaidCountsTheResourcesGeneratedBeyondTheCostByType(string resource, string[] faces, long expected)
    {
        // "considered to have been overpaid for that cost and were not paid for that cost": the
        // three resources that pay the ally's cost of 3 are not counted. Each card generates two.
        var (world, runner, ally) = Played(Overpaid(resource), faces);
        Respond(world, runner, ally);

        Assert.Equal(expected, ally.Tokens.GetValueOrDefault("c_excess"));
    }

    [Theory]
    [InlineData("energy", true)]
    [InlineData("mental", false)]
    [Rule("rr:cost.3.1")]
    public void AnEntryResponseReadsWhatWasPaidForTheCardThatEntered(string resource, bool marked)
    {
        // "Resources generated to pay for an ability on a card are considered to have been paid
        // for that card": the response has no cost of its own and reads the card's price.
        var (world, runner, ally) = Played("""
            {"if":{"test":{"atLeast":{"value":{"measure":{"of":"paid","resource":"RESOURCE"}},"count":1}},
              "then":{"placeCounters":{"card":"this","counter":"excess","count":1}}}}
            """.Replace("RESOURCE", resource, StringComparison.Ordinal), [Energy, Energy]);
        Respond(world, runner, ally);

        Assert.Equal(marked ? 1 : 0, ally.Tokens.GetValueOrDefault("c_excess"));
    }

    [Theory]
    // A type that was paid is a yes-or-no question: an undeclared wild is declared by a search
    // that compares only whether a type was paid (rr:wild-resource.1). The limit is ours.
    [InlineData("""{"placeCounters":{"card":"this","counter":"excess","count":{"measure":{"of":"paid","resource":"energy"}}}}""", null, "read only as atLeast with count 1")]
    [InlineData("""{"if":{"test":{"atLeast":{"value":{"measure":{"of":"paid","resource":"energy"}},"count":2}},"then":{"draw":{"player":"you","count":1}}}}""", null, "read only as atLeast with count 1")]
    // The number paid is kept only where the payer chose it.
    [InlineData("""{"placeCounters":{"card":"this","counter":"excess","count":{"measure":{"of":"paid"}}}}""", null, "kept only for a cost of a chosen number")]
    [InlineData("""{"placeCounters":{"card":"this","counter":"excess","count":{"measure":{"of":"paid"}}}}""", """{"spend":"energy"}""", "kept only for a cost of a chosen number")]
    // Generated resources are kept only for a card entering play.
    [InlineData("""{"placeCounters":{"card":"this","counter":"excess","count":{"measure":{"of":"overpaid"}}}}""", null, "'overpaid' is read when this card enters play")]
    // A payment holds resources, not cards.
    [InlineData("""{"placeCounters":{"card":"this","counter":"excess","count":{"measure":{"of":"paid","total":"cost"}}}}""", """{"spend":{"count":"anyNumber","resource":"energy"}}""", "total")]
    [InlineData("""{"discard":"paid"}""", null, "paid")]
    [InlineData("""{"discard":"overpaid"}""", null, "overpaid")]
    public void AnActionRefusesAPaymentMeasureTheEngineDoesNotKeep(string effect, string? cost, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => Parse("WhenActionTriggered", "Action", effect, cost));

        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OneAbilityReadsTheOverpaidResourcesOfOneType()
    {
        // One overpaid wild would count toward each type asked for. The refusal is ours.
        var failure = Assert.Throws<AbilityException>(() => Parse("WhenCardEntersPlay", "Response",
            """{"placeCounters":{"card":"this","counter":"excess","count":{"add":[{"measure":{"of":"overpaid","resource":"energy"}},{"measure":{"of":"overpaid","resource":"mental"}}]}}}""", null));

        Assert.Contains("overpaid resources of one type", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    [Rule("rr:cost.9")]
    public void TheNumberPaidForAChosenNumberCostIsThatNumber()
    {
        // "the value of X is chosen by the payer": the row reads it back as the number paid.
        var program = Parse("WhenActionTriggered", "Action",
            """{"placeCounters":{"card":"this","counter":"excess","count":{"measure":{"of":"paid"}}}}""",
            """{"spend":{"count":"anyNumber","resource":"energy"}}""");
        var ability = Assert.Single(program.Abilities);

        Assert.Equal(new AbilityCostEffect.SpendChosen('Y'), Assert.Single(ability.Cost));
        Assert.Equal(new AbilityNumber.Result("energy"), Assert.IsType<AbilityCounterEffect.PlaceCounters>(ability.Effect).Count);
    }

    [Fact]
    public void ATypeThatWasPaidLowersToAComparisonWithOne()
    {
        var program = Parse("WhenActionTriggered", "Action",
            """{"if":{"test":{"atLeast":{"value":{"measure":{"of":"paid","resource":"wild"}},"count":1}},"then":{"draw":{"player":"you","count":1}}}}""", null);
        var test = Assert.IsType<AbilityEffect.Conditional>(Assert.Single(program.Abilities).Effect).Test;

        Assert.Equal(new AbilityCondition.AtLeast(
            new AbilityNumber.Payment(AbilityPaymentPart.Paid, Resources.Wild), new AbilityNumber.Constant(1)), test);
        Assert.Equal(Resources.Wild, AbilityPaidResourceQuery.Type(test));
        Assert.Null(AbilityPaidResourceQuery.Type(new AbilityCondition.AtLeast(
            new AbilityNumber.Payment(AbilityPaymentPart.Overpaid, Resources.Wild), new AbilityNumber.Constant(1))));
    }

    // A response that would do nothing is not offered.
    private static void Respond(World world, AbilityRunner runner, Card ally)
    {
        if (Sequence.Work(world, world.Facts, runner, []) is not { } prompt) return;
        var offer = Assert.Single(prompt.Affordances, item => item.AnchorId == ally.ObjectId);
        Sequence.Answer(world, world.Facts, runner, prompt, Decision.Take(offer.Id), []);
        Sequence.Finish(world, world.Facts, runner, []);
    }

    private static string Overpaid(string resource) =>
        """{"placeCounters":{"card":"this","counter":"excess","count":{"measure":{"of":"overpaid"RESOURCE}}}}"""
            .Replace("RESOURCE", resource, StringComparison.Ordinal);

    private static AbilityProgram Parse(string trigger, string timing, string effect, string? cost) =>
        AbilityLowering.Book(AbilityCatalog.Parse("{\"cards\":[{\"card\":\"06012\",\"abilities\":[{\"trigger\":{\"event\":\"" + trigger
            + "\",\"timing\":\"" + timing + "\",\"subject\":\"this\"}," + (cost is null ? "" : "\"cost\":" + cost + ",")
            + "\"effect\":" + effect + "}]}]}"));

    private static (World World, AbilityRunner Runner, Card Ally) Played(string effect, string[] faces)
    {
        var runner = new AbilityRunner(Parse("WhenCardEntersPlay", "Response", effect, null));
        var world = ThorActualFixture.Board("06001a");
        world.Abilities = runner;
        var seat = world.Seats[0];
        var ally = world.CreateCard("06012", seat.Hand);
        var paying = faces.Select(face => world.CreateCard(face, seat.Hand).ObjectId).ToArray();
        CardPlay.Play(world, world.Facts, runner, seat, ally, paying, []);
        return (world, runner, ally);
    }
}

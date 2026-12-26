using Marvel.Rules.Play;
using Marvel.Rules.State;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>Synthetic effects exercise numeric receipts using canonical printed cards.</summary>
public sealed class DiscardedPrintedNumberTests
{
    [Theory]
    [InlineData("""{"measure":{"of":"discarded"}}""", "yourDeck", "01088,01088,01089", 3)]
    [InlineData("""{"measure":{"of":"discarded"}}""", "yourDeck", "", 0)]
    [InlineData("""{"measure":{"of":"discarded","field":"printedResources"}}""", "yourDeck", "01088,01088,01089,01090,01055", 9)]
    [InlineData("""{"distinctPrintedResourceTypesDiscarded":"game"}""", "yourDeck", "01088,01088,01089,01090,01055", 4)]
    [InlineData("""{"distinctPrintedResourceTypesDiscarded":"game"}""", "yourDeck", "01088,01088", 1)]
    [InlineData("""{"boostIconsDiscarded":"game"}""", "encounterDeck", "01100,01101,01121", 3)]
    [InlineData("""{"measure":{"of":"discarded","field":"printedResources"}}""", "yourDeck", "", 0)]
    [InlineData("""{"distinctPrintedResourceTypesDiscarded":"game"}""", "yourDeck", "", 0)]
    [InlineData("""{"boostIconsDiscarded":"game"}""", "encounterDeck", "", 0)]
    public void CountsPrintedIconsWithoutConditionalMultipliersOrBoostStars(string expression, string area, string faces, int expected)
    {
        string[] discarded = faces.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var runner = Runner("01006", "Action", $$$$"""
            {"seq":[
              {"discardTop":{"from":"{{{{area}}}}","count":{{{{discarded.Length}}}}}},
              {"placeCounters":{"card":"this","counter":"observed","count":{"add":[1,{{{{expression}}}}]}}}
            ]}
            """, cost: """{"exhaust":"this"}""");
        var (_, world) = Playing(_ => { }, abilities: runner);
        var source = InPlay(world, "01006");
        var deck = area == "yourDeck" ? world.Seats[0].Deck : world.AreaOf(DeckType.EncounterDeck);
        foreach (string face in discarded) world.CreateCard(face, deck);
        string before = world.Digest().Canonical();
        var action = Assert.Single(runner.Actions(world, 0), option => option.Card == source.ObjectId);
        Assert.Equal(before, world.Digest().Canonical());
        runner.ExecuteAction(world, new PlayerAction(action, [], []));
        Assert.Equal(expected + 1, source.Tokens["c_observed"]);
        Assert.False(source.Ready);
    }
}

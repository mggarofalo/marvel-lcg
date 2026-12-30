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
    [InlineData("""{"measure":{"of":"discarded","total":"printedResources"}}""", "yourDeck", "01088,01088,01089,01090,01055", 9)]
    [InlineData("""{"measure":{"of":"discarded","count":"printedResources"}}""", "yourDeck", "01088,01088,01089,01090,01055", 4)]
    [InlineData("""{"measure":{"of":"discarded","count":"printedResources"}}""", "yourDeck", "01088,01088", 1)]
    [InlineData("""{"measure":{"of":"discarded","total":"boostIcons"}}""", "encounterDeck", "01100,01101,01121", 3)]
    [InlineData("""{"measure":{"of":"discarded","total":"printedResources"}}""", "yourDeck", "", 0)]
    [InlineData("""{"measure":{"of":"discarded","count":"printedResources"}}""", "yourDeck", "", 0)]
    [InlineData("""{"measure":{"of":"discarded","total":"boostIcons"}}""", "encounterDeck", "", 0)]
    // 01121 prints a boost star and no boost icon; 01100 and 01101 print icons only.
    [InlineData("""{"measure":{"of":"discarded","total":"star"}}""", "encounterDeck", "01100,01101,01121", 1)]
    // Wild (01055) is its own resource, so it does not match energy.
    [InlineData("""{"measure":{"of":"discarded","total":"printedResources","resource":"energy"}}""", "yourDeck", "01088,01088,01089,01055", 4)]
    [InlineData("""{"measure":{"of":"discarded","total":"traits","trait":"AVENGER"}}""", "yourDeck", "01002,01020,01020", 2)]
    [InlineData("""{"measure":{"of":"discarded","count":"type"}}""", "yourDeck", "01002,01088,01089", 2)]
    [InlineData("""{"measure":{"of":"discarded","total":"cost"}}""", "yourDeck", "01002,01020", 5)]
    public void MeasuresReadPrintedFactsOfTheDiscardedCards(string expression, string area, string faces, int expected)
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

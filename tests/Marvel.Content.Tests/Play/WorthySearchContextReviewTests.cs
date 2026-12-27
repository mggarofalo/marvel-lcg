using System.Text.Json;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class WorthySearchContextReviewTests
{
    [Theory]
    [InlineData("\"in\":[\"yourDeck\",\"yourDiscardPile\"]", "\"title\":\"Mjolnir\",\"kind\":\"upgrade\"", "Search your deck and discard pile for an upgrade titled Mjolnir and add it to your hand")]
    [InlineData("\"in\":[\"yourDiscardPile\",\"yourDeck\"]", "\"title\":\"Mjolnir\"", "Search your discard pile and deck for a card titled Mjolnir and add it to your hand")]
    [InlineData("\"in\":\"yourDeck\",\"top\":3", "\"kind\":\"upgrade\"", "Search the top 3 cards of your deck for an upgrade and add it to your hand")]
    [InlineData("\"in\":\"yourDeck\",\"top\":3", "\"kind\":\"upgrade\",\"trait\":\"ASGARD\"", "Search the top 3 cards of your deck for an ASGARD upgrade and add it to your hand")]
    [InlineData("\"in\":\"yourDeck\",\"top\":3", "\"kind\":\"upgrade\",\"notTrait\":\"ASGARD\"", "Search the top 3 cards of your deck for a non-ASGARD upgrade and add it to your hand")]
    public void SyntheticSearchDescriptionPreservesExtentAndCriteria(string searched, string criteria, string expected)
    {
        // Synthetic description contract; these searches do not admit new product content. The wording is ours.
        Assert.Equal(expected, DescribeSynthetic(searched, criteria).DisplayLabel);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ActualWorthyQueriesPreserveRandomAndPendingExecutionAgainstControl(bool matching)
    {
        var probed = ThorActualFixture.Board("06001b");
        var control = ThorActualFixture.Board("06001b");
        if (matching)
        {
            foreach (var board in new[] { probed, control })
            {
                board.CreateCard("06009", board.Seats[0].Deck);
                board.CreateCard("06009", board.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0));
            }
        }
        var runner = AuthoredCards.Runner();
        string before = Snapshot(probed);
        for (int index = 0; index < 3; index++)
        {
            var action = Assert.Single(runner.Actions(probed, 0), option => option.Card == probed.Seats[0].IdentityCard.ObjectId);
            Assert.Contains("deck and discard pile", runner.Describe(probed, action).DisplayLabel);
        }
        Assert.Equal(before, Snapshot(probed));
        foreach (var world in new[] { probed, control })
        {
            var action = Assert.Single(runner.Actions(world, 0), option => option.Card == world.Seats[0].IdentityCard.ObjectId);
            runner.ExecuteAction(world, new PlayerAction(action, [], []));
        }
        Assert.Equal(Snapshot(control), Snapshot(probed));
        if (matching)
        {
            var pending = Assert.Single(probed.Agenda.Outstanding);
            before = Snapshot(probed);
            for (int index = 0; index < 3; index++)
                Assert.Equal("Odinson: choose an upgrade titled Mjolnir to add to your hand", runner.Choosing(probed, pending)!.DisplayQuestion);
            Assert.Equal(before, Snapshot(probed));
            foreach (var world in new[] { probed, control })
            {
                var step = Assert.Single(world.Agenda.Outstanding);
                var prompt = Sequence.Work(world, world.Facts, runner, [])!;
                Sequence.Answer(world, world.Facts, runner, prompt, Decision.Take(prompt.Affordances[0].Id), []);
            }
        }
        Sequence.Finish(probed, probed.Facts, runner, []);
        Sequence.Finish(control, control.Facts, runner, []);
        Assert.Equal(Snapshot(control), Snapshot(probed));
    }

    private static Affordance DescribeSynthetic(string searched, string criteria)
    {
        string effect = "{\"search\":{" + searched + ",\"for\":{" + criteria
            + "},\"then\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"yourHand\"}}}}";
        var runner = Runner("06001b", "Action", effect);
        var world = ThorActualFixture.Board("06001b");
        var action = Assert.Single(runner.Actions(world, 0), option => option.Card == world.Seats[0].IdentityCard.ObjectId);
        return runner.Describe(world, action);
    }

    private static string Snapshot(World world) => JsonSerializer.Serialize(new
    {
        Digest = world.Digest().Canonical(),
        Random = world.Random.Generator.GetState(), world.Random.Generator.WordsConsumed,
        world.Agenda.Stage,
        Frames = world.Agenda.Outstanding.Select(step => new { step.What, step.Index, step.Subject }),
    });
}

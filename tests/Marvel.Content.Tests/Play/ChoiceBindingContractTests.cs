using Marvel.Content.Tests.Cards;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>The scope and lifetime of the <c>chosen</c> binding, as docs/card-dsl.md states it.</summary>
public sealed class ChoiceBindingContractTests
{
    [Rule("rr:choose-game-element.1")]
    [Fact]
    public void ALaterChoiceReplacesTheEarlierOneForTheRestOfTheResolution()
    {
        // rr:choose-game-element.1: "The player resolving the ability that uses the
        // word 'choose' is the player who makes the choice specified by the card."
        // Each answer binds chosen; the binding outlives the choice's own body, and
        // the next choice in the same resolution replaces it, so the closing exhaust
        // names the support, not the ally chosen first.
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "seq": [
              { "chooseCard": { "from": { "select": { "kind": "ally" } }, "effect": { "seq": [] } } },
              { "chooseCard": { "from": { "select": { "kind": "support" } }, "effect": { "seq": [] } } },
              { "exhaust": "chosen" }
            ] }
            """);
        Card? source = null, ally = null, support = null;
        var (_, world) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            ally = board.CreateCard("01059", board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
            board.CreateCard("01067", board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
            support = board.CreateCard("01092", board.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0));
        }, hero: true, abilities: runner);
        var action = Assert.Single(runner.Actions(world, 0), ability => ability.Card == source!.ObjectId);
        var resolution = runner.ExecuteAction(world, new PlayerAction(action, [], []));
        var events = new List<GameEvent>();

        var first = Assert.IsType<Prompt>(Sequence.Work(world, CardCatalogData, runner, events));
        Sequence.Answer(world, CardCatalogData, runner, first, Decision.Take(ally!.ObjectId), events);
        var second = Assert.IsType<Prompt>(Sequence.Work(world, CardCatalogData, runner, events));
        Sequence.Answer(world, CardCatalogData, runner, second, Decision.Take(support!.ObjectId), events);
        Sequence.Finish(world, CardCatalogData, runner, events);

        Assert.True(resolution.IsComplete);
        Assert.False(support.Ready);
        Assert.True(ally.Ready);
    }
}

using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class ExhaustionReceiptMembershipReviewTests
{
    [Fact]
    [Rule("rr:initiating-abilities.step.1")]
    public void ReceiptSearchFindsAUsefulPhysicalSubsetAndRejectsTheOtherSubset()
    {
        // Step 1 requires that "the effect of that ability can change the game state."
        // Synthetic support: the paid ally cannot be the recipient of its healing.
        var runner = Runner("01006", "Action", """
            {"heal":{"card":{"last":{"select":{"kind":["hero","alterEgo","ally"],"controller":"you","except":"exhausted"}}},"amount":1}}
            """, cost: """
            {"chooseCard":{"from":{"select":{"kind":"ally","controller":"you"}},"effect":{"exhaust":"chosen"}}}
            """);
        Card? source = null;
        Card? hurt = null;
        Card? healthy = null;
        var (game, world) = Playing(board =>
        {
            source = InPlay(board, "01006");
            hurt = board.CreateCard("01002", board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
            hurt.TakeDamage(1);
            healthy = board.CreateCard("01020", board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        }, abilities: runner);
        var offer = Assert.Single(game.Pending!.Affordances, action => action.AnchorId == source!.ObjectId);
        string before = world.Digest().Canonical();
        // The cost is offered only with a card under which the effect is admitted (rr:cost.6),
        // and an answer naming the other is refused before anything is paid.
        Assert.Equal([healthy!.ObjectId], offer.Targets!.Legal);
        Assert.Throws<ArgumentException>(() => game.Resolve(new Decision(offer.Id, [hurt!.ObjectId])));
        Assert.Equal(before, world.Digest().Canonical());
        game.Resolve(new Decision(offer.Id, [healthy!.ObjectId]));
        Assert.Equal(0, hurt!.Damage);
        Assert.True(hurt.Ready);
        Assert.False(healthy.Ready);
    }
}

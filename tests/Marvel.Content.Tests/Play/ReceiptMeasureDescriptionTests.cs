using Marvel.Rules.Play;
using Marvel.Rules.State;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>The shipped measure faces explain the number their printed text defines.</summary>
public sealed class ReceiptMeasureDescriptionTests
{
    [Fact]
    public void StrengthInNumbersSaysWhatEachExhaustedCardDraws()
    {
        // 03017: "Exhaust any number of allies you control → draw 1 card for each ally exhausted this way."
        Card? source = null;
        var (game, _) = CaptainAmericaFixture.PlayingCaptain(board =>
        {
            source = board.CreateCard("03017", board.Seats[0].Hand);
            board.CreateCard("03012", board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        });
        var action = Assert.Single(game.Pending!.Affordances, offer => offer.AnchorId == source!.ObjectId);
        Assert.Equal("Exhaust one or more allies you control", action.CostDescription);
        Assert.Equal("Draw 1 card for each card exhausted this way.", action.Description);
    }

    [Fact]
    public void ShieldTossSaysTheDiscardsCountItsEnemies()
    {
        // 03006: "Discard X cards from your hand, then return Captain America's Shield from play to your hand → deal 4 damage to X enemies."
        Card? toss = null;
        var (game, _) = CaptainAmericaFixture.PlayingCaptain(board =>
        {
            var seat = board.Seats[0];
            toss = board.CreateCard("03006", seat.Hand);
            board.CreateCard("03009", board.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), seat.IdentityCard.ObjectId, 0));
            board.CreateCard("03003", seat.Hand);
        });
        var play = Assert.Single(game.Pending!.Affordances, offer => offer.AnchorId == toss!.ObjectId && offer.PlaysCard);
        Assert.Equal("Discard one or more cards from your hand; Return Captain America's Shield to its owner's hand",
            play.CostDescription);
        Assert.Equal("Attack: 4 damage, one enemy for each card discarded this way", play.CommitLabel);
    }

    [Fact]
    public void HawkeyeSaysThePrintedResourcesSetItsDamage()
    {
        // 04011: "Exhaust this ally and discard 1 card from your hand → deal X damage to an enemy, where X is the number of printed resources on that card."
        Card? hawkeye = null;
        var (game, _) = CaptainAmericaFixture.PlayingCaptain(board =>
        {
            hawkeye = board.CreateCard("04011", board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
            board.CreateCard("01088", board.Seats[0].Hand);
        });
        var use = Assert.Single(game.Pending!.Affordances, offer => offer.AnchorId == hawkeye!.ObjectId && offer.Label == "Hawkeye");
        Assert.Equal("Exhaust Hawkeye; Discard 1 card from your hand", use.CostDescription);
        Assert.Equal("Choose an enemy in play: deal damage equal to the printed resources on the cards discarded this way "
            + "to the chosen enemy. Modifiers, prevention and later effects can change the result.", use.Description);
    }
}

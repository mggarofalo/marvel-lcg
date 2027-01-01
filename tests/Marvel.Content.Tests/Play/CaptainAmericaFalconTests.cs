using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class CaptainAmericaFalconTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [Rule("rr:look-looked-at.1.1")]
    [Rule("rr:for-each.1.1")]
    [Rule("rr:for-each.2")]
    public void EntryInspectsWithoutMovingCardsAndRemovesEveryThreatFromOneScheme(int treacheries, bool chooseSide)
    {
        // rr:look-looked-at.1.1: looked-at cards are returned "in the same order".
        // rr:for-each.1.1: "an effect that reads 'For each treachery looked at this way,
        // remove 1 threat from a scheme' removes threat from a single scheme."
        // rr:for-each.2: a "for each" effect without a "choose" instruction that removes
        // threat "is considered a single instance of ... threat removed".
        // ruling:0870bc11f295fbb0: "Falcon: Sam Wilson removes X threat from just one scheme".
        var scene = FalconPlayed(treacheries);
        var (game, main, side) = (scene.Game, scene.Main, scene.Side);
        var chosen = chooseSide ? side : main;
        long mainBefore = Threat(main), sideBefore = Threat(side);
        long removed = Math.Min(treacheries, Threat(chosen));

        game.Resolve(Decision.Take(Assert.Single(game.Pending!.Affordances,
            offer => offer.AnchorId == scene.Falcon.ObjectId).Id));
        Assert.Equal(PublicDecisionKind.CardLook, game.Pending!.PublicKind);
        Assert.Equal(scene.Order.AsEnumerable().Reverse().Take(3), game.Pending.ContextCardIds);
        var looked = game.Resolve(Decision.Take(Assert.Single(game.Pending.Affordances).Id));
        Assert.Empty(ThreatChanges(looked));
        Assert.Equal(mainBefore, Threat(main));
        if (treacheries > 0)
        {
            // One choice of one scheme, whatever the count; the count is the amount.
            var change = Assert.Single(ThreatChanges(game.Resolve(Decision.Take(Assert.Single(
                game.Pending!.Affordances, offer => offer.AnchorId == chosen.ObjectId).Id))));
            Assert.Equal((chosen.ObjectId, removed), (change.Card, change.From!.Value - change.To!.Value));
        }
        Assert.Equal(mainBefore - (chooseSide ? 0 : removed), Threat(main));
        Assert.Equal(sideBefore - (chooseSide ? removed : 0), Threat(side));
        scene.AssertDeckUntouchedAndTurnContinues();
    }

    [Fact]
    [Rule("rr:ability.11")]
    public void DecliningTheEntryResponseLooksAtNothingAndRemovesNothing()
    {
        // rr:ability.11: responses without "Forced" are optional.
        var scene = FalconPlayed(treacheries: 2);
        long mainBefore = Threat(scene.Main), sideBefore = Threat(scene.Side);
        Assert.Empty(ThreatChanges(scene.Game.Resolve(Decision.Decline)));
        Assert.Equal((mainBefore, sideBefore), (Threat(scene.Main), Threat(scene.Side)));
        scene.AssertDeckUntouchedAndTurnContinues();
    }

    private static long Threat(Card scheme) => scheme.Tokens.GetValueOrDefault("k_threat");

    private static IEnumerable<FieldSet> ThreatChanges(Resolution resolution) =>
        resolution.Events.OfType<FieldSet>().Where(change => change.Field == "k_threat");

    // Falcon paid for and in play, its entry response offered; the top three encounter cards
    // hold the stated number of treacheries, the main scheme 5 more threat and a side scheme 2.
    private static Scene FalconPlayed(int treacheries)
    {
        Card? falcon = null;
        Card? side = null;
        int[] payment = [];
        var (game, world) = CaptainAmericaFixture.PlayingCaptain(board =>
        {
            falcon = board.CreateCard("03011", board.Seats[0].Hand);
            payment = [board.CreateCard("03022", board.Seats[0].Hand).ObjectId,
                board.CreateCard("03023", board.Seats[0].Hand).ObjectId];
            board.TheCardIn(DeckType.MainSchemesArea)!.PlaceTokens("k_threat", 5);
            side = board.CreateCard("01107", board.AreaOf(DeckType.SideSchemesArea));
            side.PlaceTokens("k_threat", 2);
            var deck = board.AreaOf(DeckType.EncounterDeck);
            for (int index = 0; index < 3; index++)
                board.CreateCard(index < treacheries ? "01104" : "01121", deck);
        });
        int[] order = [.. world.AreaOf(DeckType.EncounterDeck).Cards.Select(card => card.ObjectId)];
        var play = Assert.Single(game.Pending!.Affordances, offer => offer.AnchorId == falcon!.ObjectId && offer.PlaysCard);
        game.Resolve(new Decision(play.Id, [world.Seats[0].IdentityCard.ObjectId], payment,
            Allocations: ResourcePayment.Allocate(play.CostOptions[0], payment)));
        return new(game, world, falcon!, world.TheCardIn(DeckType.MainSchemesArea)!, side!, order);
    }

    private sealed record Scene(Game Game, World World, Card Falcon, Card Main, Card Side, int[] Order)
    {
        internal void AssertDeckUntouchedAndTurnContinues()
        {
            var deck = World.AreaOf(DeckType.EncounterDeck);
            Assert.Equal(Order, deck.Cards.Select(card => card.ObjectId));
            Assert.All(deck.Cards, card => Assert.False(card.FaceUp));
            Assert.Equal(Question.TurnOption, Game.Pending!.Asking);
        }
    }
}

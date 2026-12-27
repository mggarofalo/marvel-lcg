using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>An upgrade printed "Play under any player's control": the row names the identities, and card play owns the maximum.</summary>
public sealed class PlayUnderAnyPlayersControlTests
{
    [Fact]
    [Rule("rr:max-maximum.3")]
    public void TheRowNamesEveryIdentityInPlayerOrderAndCardPlayKeepsThoseUnderTheMaximum()
    {
        // rr:max-maximum.3: "“Max 1 per player” is player specific, and restricts the number of
        // copies of that card that each player may control in play at a given time."
        var runner = AuthoredCards.Runner();
        var (_, world) = Playing(_ => { }, heroes: ["spider_man", "captain_marvel"], abilities: runner);
        int[] identities = [world.Seats[0].IdentityCard.ObjectId, world.Seats[1].IdentityCard.ObjectId];
        var training = world.CreateCard("01057", world.Seats[0].Hand);

        Assert.Equal(identities, runner.AttachmentTargets(world, training));
        Assert.Equal(identities, CardPlay.LegalAttachmentTargets(world, world.Facts, world.Seats[0], training, runner));

        world.CreateCard("01057", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(1), identities[1], cardOwner: 1));

        // The row still names both; the rule leaves out the player who controls a copy.
        Assert.Equal(identities, runner.AttachmentTargets(world, training));
        Assert.Equal([identities[0]], CardPlay.LegalAttachmentTargets(world, world.Facts, world.Seats[0], training, runner));
    }

    [Fact]
    [Rule("rr:max-maximum.3")]
    public void ACardThatPrintsOnlyTheMaximumIsPlayedUnderItsPlayersOwnControl()
    {
        // 16024 Deft Focus prints "Max 1 per player." and no "Play under any player's control",
        // so it names no host: rr:upgrade attaches it to the identity of the player who plays it.
        var runner = AuthoredCards.Runner();
        var (_, world) = Playing(_ => { }, heroes: ["spider_man", "captain_marvel"], abilities: runner);
        var focus = world.CreateCard("16024", world.Seats[0].Hand);

        Assert.Null(runner.AttachmentTargets(world, focus));
        Assert.Null(CardPlay.LegalAttachmentTargets(world, world.Facts, world.Seats[0], focus, runner));
        Assert.True(CardPlay.WithinPerPlayerLimit(world, world.Facts, world.Seats[0], focus, [], runner));

        world.CreateCard("16024", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(1), world.Seats[1].IdentityCard.ObjectId, cardOwner: 1));
        Assert.True(CardPlay.WithinPerPlayerLimit(world, world.Facts, world.Seats[0], focus, [], runner));

        world.CreateCard("16024", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), world.Seats[0].IdentityCard.ObjectId, cardOwner: 0));
        Assert.False(CardPlay.WithinPerPlayerLimit(world, world.Facts, world.Seats[0], focus, [], runner));
    }

    [Theory]
    [InlineData("01057")]
    [InlineData("09010")]
    public void ACardPlayedUnderAPlayersControlIsShownControlledNotAttached(string face)
    {
        // Neither card prints "Attach to": 01057 and 09010 both print "Play under any player's control."
        var runner = AuthoredCards.Runner();
        var (_, world) = Playing(_ => { }, heroes: ["spider_man", "captain_marvel"], abilities: runner);
        var card = world.CreateCard(face, world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(1), world.Seats[1].IdentityCard.ObjectId, cardOwner: 0));

        var relation = PersistentCardFacts.Describe(world, card)!.Relation;

        Assert.Equal("Controlled", relation.Kind);
        Assert.Null(relation.HostId);
        Assert.Equal(1, relation.Controller);
    }
}

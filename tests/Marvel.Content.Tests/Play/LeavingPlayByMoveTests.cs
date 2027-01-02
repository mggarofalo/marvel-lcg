using Marvel.Rules;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;
using static Marvel.Content.Tests.Play.WouldBeDiscardedBoard;

namespace Marvel.Content.Tests.Play;

/// <summary>
/// What leaving play brings when a card effect shuffles a card in play into a deck
/// or returns it to a hand. Arc Reactor (01035) has its action replaced by the
/// instruction under test; Time Portal (11033) uses its shipped row.
/// </summary>
public sealed class LeavingPlayByMoveTests : CoreCardTestBase
{
    private const string TimePortal = "11033";
    private static readonly string ShuffleAlly = Action(
        """{"moveCard":{"cards":{"titled":"Mockingbird"},"to":"ownerDeck","position":"shuffled"}}""");
    private static readonly string ReturnAlly = Action("""{"moveCard":{"cards":{"titled":"Mockingbird"},"to":"ownerHand"}}""");

    [Fact]
    [Rule("rr:leaves-play.2")]
    public void ACardShuffledOutOfPlayHasItsAttachmentsDiscarded()
    {
        // rr:leaves-play.2: "When a non-villain card leaves play: Discard each card
        // attached to or tucked under that card."
        var (world, runner) = Board(new() { [ArcReactor] = ShuffleAlly });
        var ally = Ally(world, 1);
        var attachment = Attach(world, ally);

        var events = new List<GameEvent>();
        Assert.Null(Start(world, runner, events));

        Assert.Equal(DeckType.PlayerDeck, ally.Area.Type);
        Assert.True(DeckTypes.IsDiscardPile(attachment.Area.Type));
        Assert.Contains(events, item => item is CardsMoved { Verb: "Discard" } moved && Moves(moved, attachment));
    }

    [Fact]
    [Rule("rr:leaves-play.2")]
    public void ADefeatedSchemeThatShufflesItselfAwayHasItsAttachmentsDiscarded()
    {
        // 11033 Time Portal: "When this scheme is defeated, shuffle it into the
        // encounter deck instead of discarding it." It leaves play all the same.
        var (world, runner) = Board([]);
        var scheme = world.CreateCard(TimePortal, world.AreaOf(DeckType.SideSchemesArea));
        var attachment = Attach(world, scheme);

        var events = new List<GameEvent>();
        Defeat.Scheme(world, world.Facts, scheme, "test", events,
            recordOn: new Marvel.Rules.Timing.Occurrence(1, "WhenActionTriggered"));
        Assert.Null(Sequence.Work(world, world.Facts, runner, events));

        Assert.Equal(DeckType.EncounterDeck, scheme.Area.Type);
        Assert.True(DeckTypes.IsDiscardPile(attachment.Area.Type));
    }

    [Fact]
    [Rule("rr:acceleration-token.3")]
    public void ACardReturnedToAHandFromPlayLosesItsAccelerationToken()
    {
        // rr:acceleration-token.3 removes the token when its host leaves play.
        var (world, runner) = Board(new() { [ArcReactor] = ReturnAlly });
        var ally = Ally(world, 1);
        ally.PlaceTokens(EncounterDeck.AccelerationToken, 1);

        var events = new List<GameEvent>();
        Assert.Null(Start(world, runner, events));

        Assert.Equal(DeckType.HandsArea, ally.Area.Type);
        Assert.Equal(0, ally.Tokens.GetValueOrDefault(EncounterDeck.AccelerationToken));
    }

    [Fact]
    [Rule("rr:leaves-play.1")]
    public void ACardReturnedToAHandFromPlayLosesTheLastingEffectsOnIt()
    {
        // rr:leaves-play.1: a card that leaves play "becomes a new copy of that card"
        // with "no memory of its previous state", so what was granted to the copy in
        // play does not wait for the card to come back.
        var (world, runner) = Board(new() { [ArcReactor] = Action(
            """{"seq":[{"grantUntil":{"card":{"titled":"Mockingbird"},"keyword":"retaliate","amount":1,"until":"EndOfPhase"}},"""
            + """{"moveCard":{"cards":{"titled":"Mockingbird"},"to":"ownerHand"}}]}""") });
        var ally = Ally(world, 1);

        Assert.Null(Start(world, runner, []));

        Assert.Equal(DeckType.HandsArea, ally.Area.Type);
        Assert.DoesNotContain(world.Effects.Registered, effect => effect.Affects == ally.ObjectId);
    }

    [Theory]
    [InlineData("09013", DeckType.AlliesArea, DeckType.PlayerDeck)]
    [InlineData("13028", DeckType.EngagedEnemiesArea, DeckType.EncounterDeck)]
    [Rule("rr:leaves-play.2")]
    public void ADefeatedCharacterThatShufflesItselfAwayHasItsAttachmentsDiscarded(string face, DeckType from, DeckType into)
    {
        // 09013 Clea and 13028 Beetle shuffle themselves into a deck when defeated.
        var (world, runner) = Board(new() { [ArcReactor] = Action(
            """{"dealDamage":{"cards":{"select":{"kind":["ally","minion"]}},"amount":20}}""") });
        var character = world.CreateCard(face, world.AreaOf(from, PlayArea.Of(1), cardOwner: from == DeckType.AlliesArea ? 1 : -1));
        var attachment = Attach(world, character);

        var events = new List<GameEvent>();
        // Each asks its controller before it shuffles itself away; take what is offered.
        for (var prompt = Start(world, runner, events); prompt is not null;
             prompt = Answer(world, runner, prompt, new Decision(prompt.Affordances[0].Id, []), events)) { }

        Assert.Equal(into, character.Area.Type);
        Assert.True(DeckTypes.IsDiscardPile(attachment.Area.Type));
    }

    private static Card Attach(World world, Card host) =>
        world.CreateCard(Second, world.AreaOf(DeckType.UpgradesArea, host.Area.PlayArea, host.ObjectId, host.Area.CardOwner));
}

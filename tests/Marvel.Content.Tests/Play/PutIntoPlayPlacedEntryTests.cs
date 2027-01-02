using Marvel.Cards.Run;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

// Synthetic rows on printed cards; these do not change what any card does. The source is an
// Action on 01006 that puts into play the card it finds in the resolver's discard pile.
public sealed class PutIntoPlayPlacedEntryTests
{
    private const string TeamTraining = """{"card":"04016","attachTo":{"query":"identitiesWithinPerPlayerLimit"},"abilities":[]}""";
    private const string SpiderTracer = """{"card":"01007","attachTo":{"select":{"kind":"minion"}},"abilities":[]}""";
    private const string WebbedUp = """{"card":"01009","attachTo":{"select":{"kind":["villain","minion"]}},"abilities":[]}""";

    [Fact]
    [Rule("rr:ownership-and-control.2")]
    [Rule("rr:support.1")]
    public void ASupportEntersItsOwnersSupportsArea()
    {
        // rr:ownership-and-control.2: "Cards enter play under their owner's control."
        // rr:support.1: "Support cards enter play in the back row of a player's play area."
        var (f, source) = Board("Avengers Mansion", player: null, resolver: 1);
        var support = Discarded(f, "01091", owner: 1);

        var events = Use(f, source, resolver: 1);

        Assert.Equal(DeckType.SupportsArea, support.Area.Type);
        Assert.Equal(1, support.Area.PlayArea.Player);
        Assert.DoesNotContain(events, e => e is ControlChanged);
    }

    [Fact]
    [Rule("rr:ownership-and-control.2")]
    public void ACardAnotherPlayerPutsIntoPlayStillEntersUnderItsOwnersControl()
    {
        // rr:ownership-and-control.2: "Cards enter play under their owner's control." The
        // second player puts the first player's card into play, and the effect names nobody.
        var (f, _) = Board("Avengers Mansion", player: null, resolver: 1);
        var support = Discarded(f, "01091", owner: 0);

        Assert.True(PlacedCardEntry.Put(f.World, support, entrySeat: 1, stated: null, "test", []));

        Assert.Equal(DeckType.SupportsArea, support.Area.Type);
        Assert.Equal(0, support.Area.PlayArea.Player);
    }

    [Fact]
    [Rule("rr:play-put-into-play.5")]
    public void ASupportEntersUnderThePlayerTheRowNames()
    {
        // rr:play-put-into-play.5: "Unless otherwise stated by the 'put into play' effect".
        // The row states the first player, while the second player resolves it and owns the card.
        var (f, source) = Board("Avengers Mansion", player: "firstPlayer", resolver: 1);
        var support = Discarded(f, "01091", owner: 1);

        var events = Use(f, source, resolver: 1);

        Assert.Equal(DeckType.SupportsArea, support.Area.Type);
        Assert.Equal(0, support.Area.PlayArea.Player);
        Assert.Equal(1, support.Owner);
        var change = Assert.Single(events.OfType<ControlChanged>());
        Assert.Equal((support.ObjectId, 1, 0), (change.Card, change.From, change.To));
    }

    [Fact]
    [Rule("rr:upgrade.2")]
    [Rule("rr:enters-play")]
    public void AnUpgradeThatNamesNoHostIsAttachedToItsControllersIdentityWithWhatItEntersPlayWith()
    {
        // rr:upgrade.2: "Most upgrade cards enter play near a player's identity card".
        // Web-Shooter: "Uses (3 web counters)", placed as it enters play however it got there.
        var (f, source) = Board("Web-Shooter", player: null, resolver: 0);
        var upgrade = Discarded(f, "01008", owner: 0);

        var events = Use(f, source, resolver: 0);

        Assert.Equal(DeckType.UpgradesArea, upgrade.Area.Type);
        Assert.Equal(f.World.Seats[0].IdentityCard.ObjectId, upgrade.Area.Host);
        Assert.Contains(events, e => e is CardAttached attached && attached.Card == upgrade.ObjectId);
        Assert.Contains(events, e => e is CardsMoved { Verb: "Put_Into_Play" });
    }

    [Theory]
    [Rule("rr:play-put-into-play.5")]
    [InlineData(0)]
    [InlineData(1)]
    public void ThePlayerPuttingACardPlayedUnderAnyPlayersControlIntoPlayChoosesWhoControlsIt(int chosen)
    {
        // ruling:bd57adbe1f58a44a: "you'd put the card found by Build Support into play in a
        // play area/state matching the rules of the card, which in the case of Boot Camp can
        // include under the control of another player."
        var (f, source) = Board("Team Training", player: null, resolver: 0, TeamTraining);
        var support = Discarded(f, "04016", owner: 0);
        Prompt? asked = null;

        Use(f, source, resolver: 0, prompt =>
        {
            asked = prompt;
            return new Decision(f.World.Seats[chosen].IdentityCard.ObjectId, []);
        });

        Assert.NotNull(asked);
        Assert.Equal(PlacedEntryOperation.Step, asked.Trigger);
        Assert.Equal(0, asked.Player);
        Assert.False(asked.Cancellable);
        Assert.Equal(2, asked.Affordances.Count);
        Assert.Equal(DeckType.SupportsArea, support.Area.Type);
        Assert.Equal(chosen, support.Area.PlayArea.Player);
    }

    [Fact]
    [Rule("rr:play-put-into-play.5")]
    public void APlaceThatWasNotOfferedIsRefused()
    {
        var (f, source) = Board("Team Training", player: null, resolver: 0, TeamTraining);
        Discarded(f, "04016", owner: 0);

        Assert.Throws<ArgumentException>(() => Use(f, source, resolver: 0,
            _ => new Decision(f.Villain.ObjectId, [])));
    }

    [Fact]
    [Rule("rr:max-maximum.3")]
    public void APlayerWhoControlsACopyOfAMaxOnePerPlayerCardIsNoPlaceForAnother()
    {
        // rr:max-maximum.3: "'Max 1 per player' is player specific, and restricts the number of
        // copies of that card that each player may control in play at a given time." One place
        // is left, so nobody is asked.
        var (f, source) = Board("Team Training", player: null, resolver: 0, TeamTraining);
        f.World.CreateCard("04016", f.World.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0));
        var support = Discarded(f, "04016", owner: 0);

        Use(f, source, resolver: 0);

        Assert.Equal(DeckType.SupportsArea, support.Area.Type);
        Assert.Equal(1, support.Area.PlayArea.Player);
    }

    [Fact]
    [Rule("rr:max-maximum.3.1")]
    public void WithACopyUnderEveryPlayersControlTheCardCannotBePutIntoPlay()
    {
        // rr:max-maximum.3.1: "A player cannot take control of another copy of a 'Max 1 per
        // player' card they already control."
        var (f, source) = Board("Team Training", player: null, resolver: 0, TeamTraining);
        f.World.CreateCard("04016", f.World.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0));
        f.World.CreateCard("04016", f.World.AreaOf(DeckType.SupportsArea, PlayArea.Of(1), cardOwner: 1));
        var support = Discarded(f, "04016", owner: 0);

        Assert.DoesNotContain(f.Runner.Actions(f.World, 0), action => action.Card == source.ObjectId);
        Assert.False(PlacedCardEntry.Put(f.World, support, 0, null, "test", []));
        Assert.Equal(DeckType.DiscardPile, support.Area.Type);
    }

    [Fact]
    [Rule("rr:max-maximum.3")]
    public void AMaxOnePerPlayerCardThatPrintsNoPlacementStaysWhenItsOwnerControlsACopy()
    {
        // Avengers Mansion: "Max 1 per player." Putting into play bypasses restrictions on
        // playing; rr:max-maximum.3 restricts what a player "may control in play".
        var (f, source) = Board("Avengers Mansion", player: null, resolver: 0);
        f.World.CreateCard("01091", f.World.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0));
        var support = Discarded(f, "01091", owner: 0);

        Assert.DoesNotContain(f.Runner.Actions(f.World, 0), action => action.Card == source.ObjectId);
        Assert.False(PlacedCardEntry.Put(f.World, support, 0, null, "test", []));
        Assert.Equal(DeckType.DiscardPile, support.Area.Type);
    }

    [Fact]
    [Rule("rr:max-maximum.4")]
    public void ACardThatAlreadyHasACopyAttachedIsNoPlaceForAMaxOnePerElementUpgrade()
    {
        // rr:max-maximum.4: "'Max 1 per [game element]' restricts the number of copies of that
        // card that can be attached to each indicated game element." Webbed Up is "Max 1 per enemy".
        var (f, _) = Board("Webbed Up", player: null, resolver: 0, hero: true, WebbedUp);
        f.World.CreateCard("01009", f.World.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), f.Villain.ObjectId, cardOwner: 0));
        var upgrade = Discarded(f, "01009", owner: 0);

        Assert.False(PlacedCardEntry.CanPut(f.World, upgrade, 0, null));
    }

    [Fact]
    [Rule("rr:play-put-into-play.5")]
    public void APlayerTheRowNamesControlsACardPlayedUnderAnyPlayersControlAndNobodyIsAsked()
    {
        // rr:play-put-into-play.5: "Unless otherwise stated by the 'put into play' effect".
        // That a named player leaves no choice of controller is ours.
        var (f, source) = Board("Team Training", player: "firstPlayer", resolver: 1, TeamTraining);
        var support = Discarded(f, "04016", owner: 1);

        Use(f, source, resolver: 1);

        Assert.Equal(DeckType.SupportsArea, support.Area.Type);
        Assert.Equal(0, support.Area.PlayArea.Player);
    }

    [Fact]
    [Rule("rr:attach-to")]
    public void AnUpgradeWithSeveralCardsToAttachToAsksThePlayerPuttingItIntoPlay()
    {
        // rr:attach-to: "it must be attached to ... the specified game element as it enters play."
        var (f, source) = Board("Spider-Tracer", player: null, resolver: 1, SpiderTracer);
        var first = f.World.CreateCard("01103", f.World.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var second = f.World.CreateCard("01103", f.World.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(1)));
        var upgrade = Discarded(f, "01007", owner: 1);
        Prompt? asked = null;

        Use(f, source, resolver: 1, prompt =>
        {
            asked = prompt;
            return new Decision(second.ObjectId, []);
        });

        Assert.Equal(1, asked!.Player);
        Assert.Equal([first.ObjectId, second.ObjectId], asked.Affordances.Select(offer => offer.Id).Order());
        Assert.Equal(DeckType.UpgradesArea, upgrade.Area.Type);
        Assert.Equal(second.ObjectId, upgrade.Area.Host);
    }

    [Fact]
    [Rule("rr:attach-to.3")]
    public void AnUpgradeWithNothingToAttachToStaysWhereItIs()
    {
        // rr:attach-to.3: a card that cannot be attached "remains in its prior state or game area".
        var (f, source) = Board("Spider-Tracer", player: null, resolver: 0, SpiderTracer);
        var upgrade = Discarded(f, "01007", owner: 0);

        Assert.DoesNotContain(f.Runner.Actions(f.World, 0), action => action.Card == source.ObjectId);
        Assert.False(PlacedCardEntry.Put(f.World, upgrade, 0, null, "test", []));
        Assert.Equal(DeckType.DiscardPile, upgrade.Area.Type);
    }

    [Theory]
    [Rule("rr:play-put-into-play.1")]
    [InlineData(false)]
    [InlineData(true)]
    public void AFormOnlyCardIsPutIntoPlayOnlyByAPlayerInThatForm(bool hero)
    {
        // rr:play-put-into-play.1: "Cards with the text '[type] form only' can only be played or
        // put into play by a player whose identity is in the specified form." Webbed Up is
        // "Hero form only".
        var (f, source) = Board("Webbed Up", player: null, resolver: 0, hero, WebbedUp);
        var upgrade = Discarded(f, "01009", owner: 0);

        Assert.Equal(hero, PlacedCardEntry.CanPut(f.World, upgrade, 0, null));
        Assert.Equal(hero, f.Runner.Actions(f.World, 0).Any(action => action.Card == source.ObjectId));
    }

    [Fact]
    [Rule("rr:unique-icon.4.1")]
    public void AUniqueCardThatMatchesOneInPlayStaysWhereItIs()
    {
        // rr:unique-icon.4.1: "A player card, it cannot be played or put into play. Any effect
        // that attempts to do so has no effect." The source is the Aunt May in play.
        var (f, source) = Board("Aunt May", player: null, resolver: 0);
        var copy = Discarded(f, "01006", owner: 0);

        Assert.DoesNotContain(f.Runner.Actions(f.World, 0), action => action.Card == source.ObjectId);
        Assert.False(PlacedCardEntry.Put(f.World, copy, 0, null, "test", []));
        Assert.Equal(DeckType.DiscardPile, copy.Area.Type);
    }

    [Fact]
    [Rule("rr:play-put-into-play.3")]
    [Rule("rr:enters-play")]
    public void TheCardEntersPlayAndIsNotPlayed()
    {
        // rr:play-put-into-play.3: "A card that is put into play is not considered to have been
        // played." Its "after this enters play" ability is met and its "after this is played"
        // ability is not.
        const string responses = """
            {"card":"01091","abilities":[
              {"trigger":{"event":"WhenCardEntersPlay","timing":"ForcedResponse","subject":"this"},"effect":{"giveStatus":{"card":"theVillain","status":"confused"}}},
              {"trigger":{"event":"WhenCardPlayed","timing":"ForcedResponse","subject":"this"},"effect":{"giveStatus":{"card":"theVillain","status":"stunned"}}}]}
            """;
        var (f, source) = Board("Avengers Mansion", player: null, resolver: 0, responses);
        Discarded(f, "01091", owner: 0);

        Use(f, source, resolver: 0);

        Assert.Equal(1, Statuses.Count(f.World, f.Villain, "confused"));
        Assert.Equal(0, Statuses.Count(f.World, f.Villain, "stunned"));
    }

    [Fact]
    [Rule("rr:restricted")]
    public void AThirdRestrictedCardUnderAPlayersControlAsksThatPlayerWhoeverOwnsIt()
    {
        // rr:restricted: "if a player ever controls more than two restricted cards in play, they
        // must immediately choose and discard from play restricted cards they control until they
        // have only two in play." The third is owned by the second player and controlled by the first.
        var (f, source) = Board("Jarnbjorn", player: "firstPlayer", resolver: 1);
        int identity = f.World.Seats[0].IdentityCard.ObjectId;
        List<Card> held = [Held(f, "04002", identity), Held(f, "06009", identity)];
        var third = Discarded(f, "06019", owner: 1);
        Prompt? asked = null;

        Use(f, source, resolver: 1, prompt =>
        {
            asked = prompt;
            return new Decision(held[0].ObjectId, []);
        });

        Assert.Equal(Steps.ChooseRestrictedCard, asked!.Trigger);
        Assert.Equal(0, asked.Player);
        Assert.Equal(held.Append(third).Select(card => card.ObjectId).Order(),
            asked.Affordances.Select(offer => offer.Id).Order());
        Assert.False(DeckTypes.IsInPlay(held[0].Area.Type));
        Assert.Equal(0, third.Area.PlayArea.Player);
    }

    private static Card Held(AbsorbingManFixture f, string face, int identity) =>
        f.World.CreateCard(face, f.World.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), identity, cardOwner: 0));

    private static Card Discarded(AbsorbingManFixture f, string face, int owner) =>
        f.World.CreateCard(face, f.World.AreaOf(DeckType.DiscardPile, PlayArea.Of(owner), cardOwner: owner));

    private static (AbsorbingManFixture Fixture, Card Source) Board(string title, string? player, int resolver, params string[] rows) =>
        Board(title, player, resolver, hero: false, rows);

    private static (AbsorbingManFixture Fixture, Card Source) Board(string title, string? player, int resolver, bool hero,
        params string[] rows)
    {
        string named = player is null ? string.Empty : $",\"player\":\"{player}\"";
        string source = """{"card":"01006","abilities":[{"trigger":{"timing":"Action","event":"WhenActionTriggered","subject":"this"},"effect":"""
            + "{\"putIntoPlay\":{\"card\":{\"select\":{\"in\":\"yourDiscardPile\",\"title\":\"" + title + "\"}}" + named + "}}}]}";
        var f = AbsorbingManFixture.Create(hero, players: 2, [source, .. rows]);
        return (f, f.World.CreateCard("01006", f.World.AreaOf(DeckType.SupportsArea, PlayArea.Of(resolver), cardOwner: resolver)));
    }

    private static List<GameEvent> Use(AbsorbingManFixture f, Card source, int resolver, Func<Prompt, Decision>? answer = null)
    {
        var events = f.Runner.ExecuteAction(f.World, new PlayerAction(
            Assert.Single(f.Runner.Actions(f.World, resolver), action => action.Card == source.ObjectId), [], [])).Events.ToList();
        events.AddRange(f.Finish(answer));
        return events;
    }
}

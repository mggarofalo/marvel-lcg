using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>Synthetic rows isolate what one printed limit counts and how long its count is kept.</summary>
public sealed class SharedAbilityLimitTests
{
    private const string Source = "01007";
    private const string AlterEgo = "01001b";

    [Rule("rr:limit")]
    [Fact]
    public void RowsOfAFaceWrittenWithOneNameCountOneLimit()
    {
        // "Each copy of an ability with such a limit may be used X times per the specified
        // period, per instance of that ability." Two rows written with one name are one
        // printed ability with two triggering conditions; that reading of the name is ours.
        var runner = Runner(Source, Row("\"name\":\"Twice Told\",\"limitPerPhase\":1,", 1),
            Row("\"name\":\"Twice Told\",\"limitPerPhase\":1,", 2));
        Card? source = null;
        var (_, world) = Playing(board => source = InPlay(board, Source), abilities: runner);
        var offered = runner.Actions(world, 0).Where(item => item.Card == source!.ObjectId).ToList();
        Assert.Equal(2, offered.Count);

        runner.ExecuteAction(world, new PlayerAction(offered[1], [], []));

        Assert.DoesNotContain(runner.Actions(world, 0), item => item.Card == source!.ObjectId);
        PhaseEnd.EndPlayerPhase(world, []);
        Assert.Equal(2, runner.Actions(world, 0).Count(item => item.Card == source!.ObjectId));
    }

    [Rule("rr:limit")]
    [Theory]
    [InlineData("", "")]
    [InlineData("\"name\":\"First\",", "\"name\":\"Second\",")]
    [InlineData("\"name\":\"First\",", "")]
    public void RowsThatDoNotShareAWrittenNameCountTheirOwnLimits(string first, string second)
    {
        // A row that writes no name takes the card's, and two such rows are still two printed
        // abilities: each "may be used X times per the specified period".
        var runner = Runner(Source, Row(first + "\"limitPerPhase\":1,", 1), Row(second + "\"limitPerPhase\":1,", 2));
        Card? source = null;
        var (_, world) = Playing(board => source = InPlay(board, Source), abilities: runner);
        var offered = runner.Actions(world, 0).Where(item => item.Card == source!.ObjectId).ToList();

        runner.ExecuteAction(world, new PlayerAction(offered[0], [], []));

        var left = Assert.Single(runner.Actions(world, 0), item => item.Card == source!.ObjectId);
        Assert.Equal(offered[1], left);
    }

    [Rule("rr:limit")]
    [Fact]
    public void RowsWithOneNameOnDifferentCopiesCountTheirOwnLimits()
    {
        // "per instance of that ability": the shared name joins rows of one copy, not copies.
        var runner = Runner(Source, Row("\"name\":\"Twice Told\",\"limitPerPhase\":1,", 1),
            Row("\"name\":\"Twice Told\",\"limitPerPhase\":1,", 2));
        Card? first = null;
        Card? second = null;
        var (_, world) = Playing(board =>
        {
            first = InPlay(board, Source);
            second = InPlay(board, Source);
        }, abilities: runner);

        runner.ExecuteAction(world, new PlayerAction(
            runner.Actions(world, 0).First(item => item.Card == first!.ObjectId), [], []));

        Assert.DoesNotContain(runner.Actions(world, 0), item => item.Card == first!.ObjectId);
        Assert.Equal(2, runner.Actions(world, 0).Count(item => item.Card == second!.ObjectId));
    }

    [Theory]
    [InlineData("\"name\":\"Twice Told\",\"limitPerPhase\":1,", "\"name\":\"Twice Told\",")]
    [InlineData("\"name\":\"Twice Told\",", "\"name\":\"Twice Told\",\"limitPerRound\":1,")]
    [InlineData("\"name\":\"Twice Told\",\"limitPerPhase\":1,", "\"name\":\"Twice Told\",\"limitPerRound\":1,")]
    [InlineData("\"name\":\"Twice Told\",\"limitPerPhase\":1,", "\"name\":\"Twice Told\",\"limitPerPhase\":2,")]
    public void SameNamedRowsOfAFaceNeedOneSharedLimit(string first, string second)
    {
        // One printed ability has one printed limit, so a limit on some of its rows, or two
        // different limits, would count part of an ability. The refusal is ours.
        var book = AbilityCatalog.Parse(Book(Source, Row(first, 1), Row(second, 2)));
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Book(book));
        Assert.Contains("'Twice Told' on '01007' are one printed ability and need one shared limit",
            failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SameNamedRowsWithNoLimitShareNothingAndLoad()
    {
        var program = AbilityLowering.Book(AbilityCatalog.Parse(
            Book(Source, Row("\"name\":\"Twice Told\",", 1), Row("\"name\":\"Twice Told\",", 2))));
        Assert.All(program.On(Source), ability => Assert.Null(ability.LimitGroup));
    }

    [Theory]
    [InlineData("\"limitGroup\":\"speed\",\"limitPerPhase\":1,")]
    [InlineData("\"maxPerGame\":1,")]
    public void TheDeletedSpellingsAreRefused(string fields)
    {
        // Neither is a word: a shared limit is the ability's name, and no card prints a
        // maximum per game.
        Assert.Throws<AbilityException>(() => AbilityCatalog.Parse(Book(Source, Row(fields, 1))));
    }

    [Rule("rr:limit")]
    [Fact]
    public void ALimitOnAnIdentitySurvivesAFlipAwayAndBack()
    {
        // ruling:e015aa6cd98e8ef2: "an identity card never 'leaves play'; when it flips, any limits applied to its
        // abilities remain in effect."
        var runner = Runner(AlterEgo, Row("\"limitPerRound\":1,", 1));
        var (_, world) = Playing(_ => { }, abilities: runner);
        var identity = world.Seats[0].IdentityCard;
        runner.ExecuteAction(world, new PlayerAction(
            Assert.Single(runner.Actions(world, 0), item => item.Card == identity.ObjectId), [], []));

        Forms.Change(world.Seats[0], world.Facts);
        Forms.Change(world.Seats[0], world.Facts);

        Assert.Equal(AlterEgo, identity.FaceId);
        Assert.DoesNotContain(runner.Actions(world, 0), item => item.Card == identity.ObjectId);
        world.Effects.Expire(TimingPoints.EndOfRound);
        Assert.Contains(runner.Actions(world, 0), item => item.Card == identity.ObjectId);
    }

    [Rule("rr:leaves-play.1")]
    [Fact]
    public void ALimitDoesNotFollowACardThatLeavesPlayAndReturns()
    {
        // rr:leaves-play.1: a card that leaves play "is considered to be a new copy of the
        // card". ruling:e015aa6cd98e8ef2: "Limits are card-specific, and do not apply to 'new copies' of a
        // card, which is what a card becomes when it leaves and re-enters play."
        var runner = Runner(Source, Row("\"limitPerRound\":1,", 1));
        Card? source = null;
        var (_, world) = Playing(board => source = InPlay(board, Source), abilities: runner);
        runner.ExecuteAction(world, new PlayerAction(
            Assert.Single(runner.Actions(world, 0), item => item.Card == source!.ObjectId), [], []));
        Assert.DoesNotContain(runner.Actions(world, 0), item => item.Card == source!.ObjectId);

        Discard.Card(world, source!, "leaves play", []);
        World.MoveToTop(source!, world.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0));

        Assert.Contains(runner.Actions(world, 0), item => item.Card == source!.ObjectId);
    }

    [Rule("rr:limit.1")]
    [Fact]
    public void ACanceledUseStillCountsTowardALimit()
    {
        // "If an effect with a limit is canceled, the card is still considered to have been
        // played or the ability initiated, and it counts toward the limit." The stun cancels
        // the attack-labelled ability after it is initiated.
        var runner = ActionAbilitySupportFixtures.Runner("01017", "Action",
            """{ "attack": { "target": "theVillain", "effect": { "dealDamage": { "cards": "theVillain", "amount": 1 } } } }""",
            limit: 1, labels: "[ \"attack\" ]");
        Card? source = null;
        var (_, world) = Playing(board =>
        {
            source = board.CreateCard("01017", board.AreaOf(
                DeckType.UpgradesArea, PlayArea.Of(0), board.Seats[0].IdentityCard.ObjectId, cardOwner: 0));
            Statuses.Give(board, board.Seats[0].IdentityCard, Statuses.Stunned);
        }, hero: true, abilities: runner);

        runner.ExecuteAction(world, new PlayerAction(
            Assert.Single(runner.Actions(world, 0), pending => pending.Card == source!.ObjectId), [], []));

        Assert.Equal(0, world.TheCardIn(DeckType.VillainArea)!.Damage);
        Assert.DoesNotContain(runner.Actions(world, 0), pending => pending.Card == source!.ObjectId);
    }

    private static AbilityRunner Runner(string card, params string[] rows) => new(AbilityCatalog.Parse(Book(card, rows)));

    private static string Book(string card, params string[] rows) =>
        $$"""{"cards":[{"card":"{{card}}","abilities":[{{string.Join(",", rows)}}]}]}""";

    private static string Row(string fields, int draws) => $$$$"""
        {"trigger":{"event":"WhenActionTriggered","timing":"Action"},
         {{{{fields}}}}"effect":{"draw":{"player":"you","count":{{{{draws}}}}}}}
        """;
}

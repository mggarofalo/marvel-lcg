using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Soundness;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.Timing;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>A counter removal counted by an amount, and the number removed this way.</summary>
public sealed class RemovedCounterTallyTests : CoreCardTestBase
{
    private const string Each = """{"countersOn":{"card":"this","counter":"test"}}""";
    private const string Removed = """{"measure":{"of":"removed"}}""";
    private const string MarkRemoved = """{"placeCounters":{"card":"you","counter":"mark","count":{"measure":{"of":"removed"}}}}""";

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [Rule("rr:cost-arrow-icon")]
    public void ACostOfEachRemovesEveryCounterAndTheEffectReadsThatNumber(int held)
    {
        // "remove each": the whole count is owed before the arrow, and it is what the card holds.
        var board = Board(Cost(Each), MarkRemoved, held);

        Execute(board);

        Assert.Equal(0, board.Source.Tokens.GetValueOrDefault("c_test"));
        Assert.Equal(held, board.World.Seats[0].IdentityCard.Tokens.GetValueOrDefault("c_mark"));
    }

    [Fact]
    [Rule("rr:cost.9")]
    public void ACostOfEachOnACardHoldingNoneCannotBePaid()
    {
        // rr:cost.9 holds a chosen number to at least one; holding "each" to it is the engine's choice.
        var board = Board(Cost(Each), """{"draw":{"player":"you","count":1}}""", held: 0);

        Assert.DoesNotContain(board.Runner.Actions(board.World, 0), action => action.Card == board.Source.ObjectId);
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(3, 3)]
    [Rule("rr:cost-arrow-icon")]
    public void AWrittenCounterCostIsOwedInFullAndIsTheNumberRemoved(int held, int asked)
    {
        var board = Board(Cost(asked.ToString(System.Globalization.CultureInfo.InvariantCulture)), MarkRemoved, held);

        Execute(board);

        Assert.Equal(held - asked, board.Source.Tokens.GetValueOrDefault("c_test"));
        Assert.Equal(asked, board.World.Seats[0].IdentityCard.Tokens.GetValueOrDefault("c_mark"));
    }

    [Fact]
    [Rule("rr:cost-arrow-icon")]
    public void AWrittenCounterCostTheCardCannotCoverIsNotOffered()
    {
        var board = Board(Cost("3"), MarkRemoved, held: 2);

        Assert.DoesNotContain(board.Runner.Actions(board.World, 0), action => action.Card == board.Source.ObjectId);
    }

    [Theory]
    [InlineData(2, 3, 2)]
    [InlineData(5, 3, 3)]
    [InlineData(1, 3, 1)]
    [Rule("rr:and.1")]
    public void AnEffectRemovesWhatTheCardHoldsUpToItsCountAndThatIsTheNumberRemoved(int held, int asked, int left)
    {
        // "Resolve as much of each effect as possible". Ruling a1a372ea9b59ba4e: Groot with 3
        // counters against 5 damage removes 3.
        var board = Board("", Seq(Remove(asked.ToString(System.Globalization.CultureInfo.InvariantCulture)), MarkRemoved), held);

        Execute(board);

        Assert.Equal(held - left, board.Source.Tokens.GetValueOrDefault("c_test"));
        Assert.Equal(left, board.World.Seats[0].IdentityCard.Tokens.GetValueOrDefault("c_mark"));
    }

    [Fact]
    [Rule("rr:non-numerical-variable")]
    public void TheNumberRemovedGrowsWithEachRemovalOfTheAbility()
    {
        // A cost of 1, then effects asking for 2 and for 5 on a card left holding 1 after the first.
        var board = Board(Cost("1"), Seq(Remove("2"), Remove("5"), MarkRemoved), held: 4);

        Execute(board);

        Assert.Equal(0, board.Source.Tokens.GetValueOrDefault("c_test"));
        Assert.Equal(4, board.World.Seats[0].IdentityCard.Tokens.GetValueOrDefault("c_mark"));
    }

    [Fact]
    [Rule("rr:all-purpose-counter")]
    public void RemovingEveryCounterByEffectTakesTheNumberHeldWhenItResolves()
    {
        // Two are placed first, so "all" is read when the removal resolves and not when the ability is offered.
        var board = Board("", Seq("""{"placeCounters":{"card":"this","counter":"test","count":2}}""", Remove(Each), MarkRemoved), held: 1);

        Execute(board);

        Assert.Equal(0, board.Source.Tokens.GetValueOrDefault("c_test"));
        Assert.Equal(3, board.World.Seats[0].IdentityCard.Tokens.GetValueOrDefault("c_mark"));
    }

    [Theory]
    [InlineData(2, 2, 2)]
    [InlineData(2, 3, 0)]
    [InlineData(0, 1, 0)]
    [Rule("rr:then")]
    public void TextAfterThenReadsTheNumberRemovedOnlyWhenTheRemovalResolvedInFull(int held, int asked, int marked)
    {
        // "the text preceding the word "then" must be fully true or resolved before the remainder
        // of the effect described after the word "then" can be resolved."
        string removal = Remove(asked.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var board = Board("", Seq("""{"draw":{"player":"you","count":1}}""",
            "{\"then\":{\"effect\":" + removal + ",\"then\":" + MarkRemoved + "}}"), held);

        Execute(board);

        Assert.Equal(marked, board.World.Seats[0].IdentityCard.Tokens.GetValueOrDefault("c_mark"));
    }

    [Theory]
    [InlineData("Response")]
    [InlineData("Interrupt")]
    [Rule("rr:cost.6")]
    public void AResponseWhoseCostRemovesEachCounterIsAdmittedAndReadsTheNumberWhenItResolves(string timing)
    {
        // The effect is admitted again before the cost is paid, on the board as it is, so that
        // admission reads the number the cost will have removed.
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[{"card":"01066","abilities":[{
              "trigger":{"event":"WhenActionTriggered","timing":"TIMING"},
              "cost":{"removeCounters":{"card":"this","counter":"test","count":{"countersOn":{"card":"this","counter":"test"}}}},
              "effect":{"placeCounters":{"card":"you","counter":"mark","count":{"measure":{"of":"removed"}}}}}]}]}
            """.Replace("TIMING", timing, StringComparison.Ordinal)));
        var world = Hero("01001a");
        world.Abilities = runner;
        var source = world.CreateCard("01066", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        source.PlaceTokens("c_test", 3);

        runner.ResolveWindow(world, new Occurrence(0, ["WhenActionTriggered"], Player: 0),
            new PendingAbility(source.ObjectId, timing == "Response" ? AbilityType.Response : AbilityType.Interrupt, 0),
            new Decision(source.ObjectId, [], []));

        Assert.Equal(0, source.Tokens.GetValueOrDefault("c_test"));
        Assert.Equal(3, world.Seats[0].IdentityCard.Tokens.GetValueOrDefault("c_mark"));
    }

    [Fact]
    public void MovingACounterIsNotRemovingOne()
    {
        var failure = Assert.Throws<AbilityException>(() => new AbilityRunner(Parse("", Seq(
            """{"moveCounters":{"from":"this","to":"you","counter":"test","count":1}}""", MarkRemoved))));

        Assert.Contains("no removeCounters stands in its cost or its effect", failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"placeCounters":{"card":"you","counter":"mark","count":{"measure":{"of":"removed"}}}}""", "", "no removeCounters stands")]
    [InlineData("""{"seq":[{"removeCounters":{"card":"this","counter":"test","count":1}},{"removeCounters":{"card":"this","counter":"other","count":1}},{"placeCounters":{"card":"you","counter":"mark","count":{"measure":{"of":"removed"}}}}]}""", "", "more than one name")]
    [InlineData("""{"placeCounters":{"card":"you","counter":"mark","count":{"measure":{"of":"removed","total":"damage"}}}}""", """{"removeCounters":{"card":"this","counter":"test","count":1}}""", "total")]
    [InlineData("""{"placeCounters":{"card":"you","counter":"mark","count":{"measure":{"of":"removed","printed":true}}}}""", """{"removeCounters":{"card":"this","counter":"test","count":1}}""", "has a True where a value was")]
    [InlineData("""{"exhaust":"removed"}""", """{"removeCounters":{"card":"this","counter":"test","count":1}}""", "removed")]
    [InlineData("""{"draw":{"player":"you","count":1}}""", """{"removeCounters":{"card":"this","counter":"test","count":{"measure":{"of":"removed"}}}}""", "a written number of counters, or every one")]
    [InlineData("""{"draw":{"player":"you","count":1}}""", """{"removeCounters":{"card":"this","counter":"test","count":{"countersOn":{"card":"you","counter":"test"}}}}""", "a written number of counters, or every one")]
    [InlineData("""{"draw":{"player":"you","count":1}}""", """{"removeCounters":{"card":"this","counter":"test","count":{"countersOn":{"card":"this","counter":"other"}}}}""", "a written number of counters, or every one")]
    [InlineData("""{"draw":{"player":"you","count":1}}""", """{"removeCounters":{"card":"this","counter":"test","count":0}}""", "positive integer")]
    [InlineData("""{"removeCounters":{"card":"this","counter":"test","count":-1}}""", "", "positive integer")]
    public void TheLoaderRefusesAReadOrACountItCannotKeep(string effect, string cost, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => new AbilityRunner(Parse(cost.Length == 0 ? "" : "\"cost\":" + cost + ",", effect)));

        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheEngineSaysWhatIsRemovedAndWhatIsRead()
    {
        var self = new AbilityCardSelection.Bound(AbilityCardBinding.This);
        var each = new AbilityCounterEffect.RemoveCounters(self, "energy", new AbilityNumber.Counters(self, "energy"));
        var three = new AbilityCounterEffect.RemoveCounters(self, "energy", new AbilityNumber.Constant(3));

        Assert.True(each.Every);
        Assert.False(three.Every);
        Assert.False(new AbilityCounterEffect.RemoveCounters(self, "energy", new AbilityNumber.Counters(self, "web")).Every);
        Assert.Equal("remove each energy counter from this card", AbilityTokenPhrases.RemoveCounters(each));
        Assert.Equal("remove 3 energy counters from this card", AbilityTokenPhrases.RemoveCounters(three));
        Assert.Equal("the number removed this way", AbilityValuePhrase.Amount(new AbilityNumber.Tallied(AbilityTally.Removed)));
    }

    [Fact]
    [Rule("rr:then")]
    public void TheRemovalFamilyIsSoundAndACounterCostWithNoCounterIsNeverOffered()
    {
        var cells = SoundnessRemovals.Programs().SelectMany(SoundnessProbe.Run).ToList();

        Assert.All(cells.Where(cell => cell.Program.Name != SoundnessRemovals.ThenAfterPlacement), cell => Assert.Empty(cell.Failures));
        Assert.All(cells.Where(cell => cell.Program.Cost is not null), cell => Assert.Equal(SoundnessOutcome.NotOffered, cell.Outcome));
        // An amount that comes to nothing removes nothing, so a program that only removes it is not offered.
        Assert.All(cells.Where(cell => cell.Program.Cost is null), cell => Assert.Equal(SoundnessOutcome.Ran, cell.Outcome));
    }

    private static string Cost(string count) => "\"cost\":" + Remove(count) + ",";

    private static string Remove(string count) => """{"removeCounters":{"card":"this","counter":"test","count":COUNT}}"""
        .Replace("COUNT", count, StringComparison.Ordinal);

    private static string Seq(params string[] steps) => "{\"seq\":[" + string.Join(",", steps) + "]}";

    private static AbilityBook Parse(string cost, string effect) => AbilityCatalog.Parse("""
        {"cards":[{"card":"01066","abilities":[{
          "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
          COST"effect":EFFECT}]}]}
        """.Replace("COST", cost, StringComparison.Ordinal).Replace("EFFECT", effect, StringComparison.Ordinal));

    private static (World World, AbilityRunner Runner, Card Source) Board(string cost, string effect, int held)
    {
        var runner = new AbilityRunner(Parse(cost, effect));
        var world = Hero("01001a");
        world.Abilities = runner;
        var source = world.CreateCard("01066", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        if (held > 0) source.PlaceTokens("c_test", held);
        world.CreateCard("01088", world.Seats[0].Deck);
        return (world, runner, source);
    }

    private static void Execute((World World, AbilityRunner Runner, Card Source) board)
    {
        var action = Assert.Single(board.Runner.Actions(board.World, 0), option => option.Card == board.Source.ObjectId);
        board.Runner.ExecuteAction(board.World, new PlayerAction(action, [], []));
    }
}

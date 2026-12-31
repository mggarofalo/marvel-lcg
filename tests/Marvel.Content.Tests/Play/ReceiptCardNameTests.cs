using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Prompts;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>
/// Holds the reserved words <c>discarded</c> and <c>exhausted</c> to the cards the resolving
/// ability acted on, in a measure and in a card position.
/// </summary>
public sealed class ReceiptCardNameTests
{
    private const string AllyCost = """
        {"chooseCard":{"from":{"select":{"kind":"ally","controller":"you"}},"count":"anyNumber","effect":{"exhaust":"chosen"}}}
        """;

    [Fact]
    [Rule("rr:non-numerical-variable")]
    public void AMeasureCountsTheCardsAnEffectExhausted()
    {
        // rr:non-numerical-variable: "a card ability assigning a value to ‘X’". The ability
        // exhausts by effect, and only a card it turned from ready to exhausted is one it
        // exhausted this way. That an effect joins the cost's receipt is ours.
        var runner = Runner("01006", "Action", """
            {"seq":[{"exhaust":{"select":{"kind":"ally","controller":"you"}}},
              {"dealDamage":{"cards":"theVillain","amount":{"measure":{"of":"exhausted"}}}}]}
            """);
        var (game, world, source, allies) = Board(runner, 3);
        allies[0].Exhaust();

        game.Resolve(Decision.Take(Offer(game, source).Id));

        Assert.All(allies, ally => Assert.False(ally.Ready));
        Assert.Equal(2, world.TheCardIn(DeckType.VillainArea)!.Damage);
    }

    [Fact]
    [Rule("rr:non-numerical-variable")]
    public void ACardPositionReadsTheCardsExhaustedThisWay()
    {
        // The receipt names the cards this ability exhausted, not every exhausted card: the
        // ally that was exhausted before the ability resolved stays exhausted.
        var runner = Runner("01006", "Action", """
            {"seq":[{"exhaust":{"select":{"kind":"ally","controller":"you"}}},{"ready":"exhausted"}]}
            """);
        var (game, _, source, allies) = Board(runner, 3);
        allies[0].Exhaust();

        game.Resolve(Decision.Take(Offer(game, source).Id));

        Assert.False(allies[0].Ready);
        Assert.True(allies[1].Ready);
        Assert.True(allies[2].Ready);
    }

    [Fact]
    [Rule("rr:non-numerical-variable")]
    public void ASelectionLeavesOutTheCardsExhaustedThisWay()
    {
        // "except": "exhausted" leaves out each card this ability exhausted, so the ally that
        // was already exhausted, which the ability did not exhaust, is the only one selected.
        var runner = Runner("01006", "Action", """
            {"seq":[{"exhaust":{"select":{"kind":"ally","controller":"you"}}},
              {"dealDamage":{"cards":{"select":{"kind":"ally","controller":"you","except":"exhausted"}},"amount":1}}]}
            """);
        var (game, _, source, allies) = Board(runner, 3);
        allies[0].Exhaust();

        game.Resolve(Decision.Take(Offer(game, source).Id));

        Assert.Equal(new long[] { 1, 0, 0 }, allies.Select(ally => ally.Damage));
    }

    [Fact]
    public void ExceptTakesNoSelectionOfItsOwn()
    {
        // The words except accepts are ours: a card binding, a bound name or a receipt.
        var book = AbilityCatalog.Parse("""
            {"cards":[{"card":"synthetic","abilities":[{
              "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
              "effect":{"ready":{"select":{"kind":"ally","except":{"select":{"kind":"ally"}}}}}
            }]}]}
            """);

        var refused = Assert.Throws<AbilityException>(() => AbilityLowering.Book(book));
        Assert.Contains("expected a card binding, a bound name or a receipt", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    [Rule("rr:leaves-play.1")]
    public void AnExhaustedCardThatLeftPlayIsCountedAndNoLongerNamed()
    {
        // rr:leaves-play.1: a card that leaves play and returns is "a new copy of the card", so
        // a card position does not follow the exhausted ally to the discard pile. The measure
        // still counts it: how many cards were exhausted this way does not change.
        var runner = Runner("01006", "Action", """
            {"seq":[{"discard":{"last":{"select":{"kind":"ally","controller":"you"}}}},
              {"placeCounters":{"card":"you","counter":"named","count":{"count":"exhausted"}}},
              {"placeCounters":{"card":"you","counter":"measured","count":{"measure":{"of":"exhausted"}}}}]}
            """, cost: AllyCost);
        var (game, world, source, allies) = Board(runner, 2);

        game.Resolve(new Decision(Offer(game, source).Id, [.. allies.Select(ally => ally.ObjectId)]));

        Assert.Equal(DeckType.DiscardPile, allies[1].Area.Type);
        Assert.Equal(1, world.Seats[0].IdentityCard.Tokens["c_named"]);
        Assert.Equal(2, world.Seats[0].IdentityCard.Tokens["c_measured"]);
    }

    [Fact]
    [Rule("rr:non-numerical-variable")]
    public void ACardDiscardedFromPlayIsACardDiscardedThisWay()
    {
        // The discarded card lies outside play, where no rule makes it a new copy, so the
        // receipt still names it there. That one discarded card is a receipt of one is ours.
        var runner = Runner("01006", "Action", """
            {"seq":[{"discard":{"last":{"select":{"kind":"ally","controller":"you"}}}},
              {"placeCounters":{"card":"you","counter":"named","count":{"count":"discarded"}}},
              {"placeCounters":{"card":"you","counter":"measured","count":{"measure":{"of":"discarded"}}}}]}
            """);
        var (game, world, source, allies) = Board(runner, 2);

        game.Resolve(Decision.Take(Offer(game, source).Id));

        Assert.Equal(DeckType.DiscardPile, allies[1].Area.Type);
        Assert.Equal(1, world.Seats[0].IdentityCard.Tokens["c_named"]);
        Assert.Equal(1, world.Seats[0].IdentityCard.Tokens["c_measured"]);
    }

    [Theory]
    [InlineData("discarded", AbilityReceipt.Discarded)]
    [InlineData("exhausted", AbilityReceipt.Exhausted)]
    public void AReceiptWordLowersToItsReceiptInACardPosition(string word, AbilityReceipt receipt)
    {
        var program = AbilityLowering.Book(AbilityCatalog.Parse("""
            {"cards":[{"card":"01006","abilities":[{"trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
              "effect":{"placeCounters":{"card":"you","counter":"named","count":{"count":"WORD"}}}}]}]}
            """.Replace("WORD", word, StringComparison.Ordinal)));
        var counters = Assert.IsType<AbilityCounterEffect.PlaceCounters>(Assert.Single(program.Abilities).Effect);
        Assert.Equal(new AbilityNumber.Count(new AbilityCardSelection.Receipt(receipt)), counters.Count);
    }

    [Theory]
    [InlineData("discarded")]
    [InlineData("exhausted")]
    public void AReceiptIsNotAResolutionResult(string word)
    {
        // A count of receipt cards is a measure; the result bag holds no second copy of it.
        var error = Assert.Throws<AbilityException>(() => AbilityLowering.Book(AbilityCatalog.Parse("""
            {"cards":[{"card":"01006","abilities":[{"trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
              "effect":{"placeCounters":{"card":"you","counter":"named","count":{"result":"WORD"}}}}]}]}
            """.Replace("WORD", word, StringComparison.Ordinal))));
        Assert.Contains($"'{word}' is not an authored resolution result", error.Message, StringComparison.Ordinal);
    }

    private static Affordance Offer(Game game, Card source) =>
        Assert.Single(game.Pending!.Affordances, offer => offer.AnchorId == source.ObjectId);

    private static (Game Game, World World, Card Source, Card[] Allies) Board(AbilityRunner runner, int allies)
    {
        Card? source = null;
        Card[] held = [];
        var (game, world) = Playing(board =>
        {
            source = InPlay(board, "01006");
            held = [.. Enumerable.Range(0, allies).Select(_ =>
                board.CreateCard("01002", board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0)))];
        }, abilities: runner);
        return (game, world, source!, held);
    }
}

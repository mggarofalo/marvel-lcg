using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Rules.Tests.Play;

/// <summary>The three ways card data writes the count of a Uses keyword.</summary>
public sealed class UsesKeywordCountTests : KeywordTestBase
{
    [Rule("rr:uses-x-type")]
    [Rule("rr:per-player-icon")]
    [Theory]
    [InlineData("3,web", 3, 0)]
    [InlineData("2*,ammo", 0, 2)]
    [InlineData("1+1*,fury", 1, 1)]
    [InlineData("12+3*,fury", 12, 3)]
    public void TheCountIsAFixedNumberANumberPerPlayerOrBoth(string uses, int fixedCount, int perPlayer)
    {
        // "place X all-purpose counters from the token pool on the card. The word following
        // the value establishes and identifies the type". The per-player icon "next to a
        // value multiplies that value by the number of players who started the scenario";
        // card data writes the icon as '*'.
        var printed = new Printed().With("gadget", ("Uses", uses));

        var pool = Reveal.Uses(printed.Attributes("gadget"));

        Assert.Equal(new CardCounterPool(uses.Split(',')[1], fixedCount, perPlayer, Uses: true), pool);
        Assert.All(Enumerable.Range(1, 4), players =>
            Assert.Equal(fixedCount + (perPlayer * players), pool!.StartingFor(players)));
    }

    [Rule("rr:uses-x-type")]
    [Rule("rr:per-player-icon")]
    [Theory]
    [InlineData("3,web", 1, 3)]
    [InlineData("2*,ammo", 1, 2)]
    [InlineData("2*,ammo", 3, 6)]
    [InlineData("1+1*,fury", 1, 2)]
    [InlineData("1+1*,fury", 4, 5)]
    public void ACardEntersPlayWithItsUsesForTheNumberOfPlayers(string uses, int players, int placed)
    {
        var printed = new Printed().With("sideScheme", ("Uses", uses));
        var world = Board(printed, players);
        var card = world.CreateCard("sideScheme", world.AreaOf(DeckType.RevealingArea));

        Reveal.Resolve(world, printed, card, 0, []);

        Assert.Equal(placed, card.Tokens["c_" + uses.Split(',')[1]]);
    }

    [Rule("rr:uses-x-type")]
    [Fact]
    public void ACardWithoutTheKeywordHasNoPool()
    {
        var printed = new Printed().With("gadget", ("Cost", "1"));
        Assert.Null(Reveal.Uses(printed.Attributes("gadget")));
    }

    [Rule("rr:uses-x-type")]
    [Theory]
    [InlineData("3")]
    [InlineData("x,web")]
    [InlineData("*,web")]
    [InlineData("-1,web")]
    [InlineData("1+1,web")]
    [InlineData("1*+1,web")]
    [InlineData("1*+1*,web")]
    [InlineData("1+1*+1*,web")]
    [InlineData("+1*,web")]
    [InlineData("3,web,extra")]
    public void AnyOtherSpellingOfTheCountSaysSo(string uses)
    {
        // An unimplemented spelling raises rather than guesses a count.
        var printed = new Printed().With("gadget", ("Uses", uses));
        var thrown = Assert.Throws<RulesNotImplementedException>(() => Reveal.Uses(printed.Attributes("gadget")));
        Assert.Contains("not a count and a type", thrown.Message, StringComparison.Ordinal);
    }
}

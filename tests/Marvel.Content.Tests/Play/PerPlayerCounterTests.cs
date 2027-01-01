using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Setup;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class PerPlayerCounterTests
{
    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 4)]
    [InlineData(4, 8)]
    [Rule("rr:per-player-icon")]
    [Rule("rr:uses-x-type")]
    public void AUsesCardEntersWithItsPrintedPerPlayerCountForTheOriginalPlayers(int players, long expected)
    {
        // "The value associated with this icon is multiplied by the number of players who started the scenario."
        // 04064: "Uses (2 [per-player] ammo counters)." The row writes nothing: the pool is the card's fact.
        var events = Enter("04064", """{"cards":[{"card":"04064","abilities":[]}]}""", players, out var gun);
        Assert.Equal(expected, gun.Tokens["c_ammo"]);
        Assert.Contains(events.OfType<FieldSet>(), change => change.Card == gun.ObjectId && change.Field == "c_ammo" && change.To == expected);
    }

    [Theory]
    [InlineData(1, "2", 2)]
    [InlineData(4, "2", 2)]
    [InlineData(1, """{"perPlayer":2}""", 2)]
    [InlineData(3, """{"perPlayer":2}""", 6)]
    [InlineData(4, """{"perPlayer":2}""", 8)]
    [Rule("rr:per-player-icon")]
    [Rule("rr:all-purpose-counter")]
    public void AnEntersPlayWithPoolPlacesItsCountOrItsCountForEachPlayer(int players, string count, long expected)
    {
        // "Card abilities can create and define a number of different counter types".
        // 01098 prints no Uses keyword, so the row's field is its only pool.
        var events = Enter("01098", """{"cards":[{"card":"01098","startingCounters":{"counter":"test","count":COUNT},"abilities":[]}]}"""
            .Replace("COUNT", count, StringComparison.Ordinal), players, out var card);
        Assert.Equal(expected, card.Tokens["c_test"]);
        Assert.Contains(events.OfType<FieldSet>(), change => change.Card == card.ObjectId && change.Field == "c_test" && change.To == expected);
    }

    [Fact]
    [Rule("rr:uses-x-type")]
    public void ARowThatWritesAPoolOnACardThatPrintsUsesRaises()
    {
        // The lowering holds no card facts, so the contradiction is met when the pool is read.
        var failure = Assert.Throws<RulesNotImplementedException>(() => Enter(
            "04064", """{"cards":[{"card":"04064","startingCounters":{"counter":"ammo","count":2},"abilities":[]}]}""", 1, out _));
        Assert.Contains("delete the row field", failure.Message, StringComparison.Ordinal);
    }

    private static List<GameEvent> Enter(string face, string book, int players, out Card entered)
    {
        var cards = CardCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));
        var world = new World(cards, players);
        var runner = new AbilityRunner(AbilityCatalog.Parse(book));
        world.Abilities = runner;
        var villain = world.CreateCard("04058", world.AreaOf(DeckType.VillainArea));
        entered = world.CreateCard(face, world.AreaOf(DeckType.UpgradesArea, PlayArea.Villains, villain.ObjectId));
        var events = new List<GameEvent>();
        Reveal.EnterPlay(world, cards, entered, events, abilities: runner);
        return events;
    }
}


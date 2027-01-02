using System.Text.Json.Nodes;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>
/// A two-player board whose book has some rows replaced, for synthetic contracts of
/// the would-be-discarded window. Media Coverage (02049), All Tied Up (02048) and a
/// player card (01092) stand for cards that interrupt a discard from play, and Arc
/// Reactor (01035) for the card whose action gives the instruction under test. No
/// printed card is claimed and no played scenario.
/// </summary>
internal static class WouldBeDiscardedBoard
{
    internal const string First = "02049";
    internal const string Second = "02048";
    // A player card, so its optional interrupt is its controller's alone.
    internal const string Owned = "01092";
    internal const string ArcReactor = "01035";
    internal const string Mockingbird = "01083";
    internal const string Minion = "01101";

    internal const string Remove = """{"moveCard":{"card":"trigger.subject","to":"removedFromGame"}}""";
    internal const string ToHand = """{"moveCard":{"card":"trigger.subject","to":"ownerHand"}}""";

    internal static string Watcher(string timing, string effect, string? subject = null) => $$"""
        [{"trigger":{"event":"WhenCardWouldBeDiscardedFromPlay","timing":"{{timing}}","would":true{{(subject is null ? "" : $",\"subject\":{subject}")}}},
          "effect":{{effect}}}]
        """;

    /// <summary>An Action on the card that carries it, with the given cost and effect.</summary>
    internal static string Action(string effect, string? cost = null) => $$"""
        [{"trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
          {{(cost is null ? "" : $"\"cost\":{cost},")}}"effect":{{effect}}}]
        """;

    internal static (World World, AbilityRunner Runner) Board(Dictionary<string, string> rows)
    {
        var book = JsonNode.Parse(File.ReadAllText(RepositoryPaths.Dataset("abilities", "abilities.json")))!;
        foreach (var (face, abilities) in rows)
            book["cards"]!.AsArray().Single(card => (string?)card!["card"] == face)!["abilities"] = JsonNode.Parse(abilities);
        var runner = new AbilityRunner(AbilityCatalog.Parse(book.ToJsonString()));
        var (world, _) = KangTemporalFixture.Board(players: 2, encounter: 2);
        world.Abilities = runner;
        return (world, runner);
    }

    internal static Card Ally(World world, int player) =>
        world.CreateCard(Mockingbird, world.AreaOf(DeckType.AlliesArea, PlayArea.Of(player), cardOwner: player));

    internal static Card InPlay(World world, string face, int player) =>
        world.CreateCard(face, world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(player), cardOwner: player));

    internal static bool Moves(CardsMoved moved, Card card) => moved.Cards.Any(landing => landing.Card == card.ObjectId);

    /// <summary>Player 1 uses the action of a card of theirs in play; returns the first prompt, if any.</summary>
    internal static Prompt? Use(World world, AbilityRunner runner, Card card, List<GameEvent> events)
    {
        var action = Assert.Single(runner.Actions(world, 1), ability => ability.Card == card.ObjectId);
        ActivityBatches.Append(events, runner.ExecuteAction(world, new PlayerAction(action, [], [])).Events);
        return Work(world, runner, events);
    }

    /// <summary>Player 1 uses the replaced Arc Reactor action; returns the first prompt, if any.</summary>
    internal static Prompt? Start(World world, AbilityRunner runner, List<GameEvent> events) =>
        Use(world, runner, InPlay(world, ArcReactor, 1), events);

    internal static Prompt? Answer(World world, AbilityRunner runner, Prompt prompt, Decision decision, List<GameEvent> events)
    {
        Sequence.Answer(world, world.Facts, runner, prompt, decision, events);
        return Work(world, runner, events);
    }

    private static Prompt? Work(World world, AbilityRunner runner, List<GameEvent> events)
    {
        var work = new List<GameEvent>();
        var prompt = Sequence.Work(world, world.Facts, runner, work);
        ActivityBatches.Append(events, work);
        return prompt;
    }

    /// <summary>The cards that left play, in the order they left.</summary>
    internal static int[] Departures(IEnumerable<GameEvent> events, params Card[] cards) =>
        [.. events.OfType<CardsMoved>().SelectMany(moved => moved.Cards.Select(landing => landing.Card))
            .Where(id => cards.Any(card => card.ObjectId == id))];
}

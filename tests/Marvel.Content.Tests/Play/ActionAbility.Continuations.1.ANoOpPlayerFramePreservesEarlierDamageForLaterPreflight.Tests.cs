using Marvel.Cards.Dsl;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;
public sealed class ActionAbilityContinuationsANoOpPlayerFramePreservesEarlierDamageForLaterPreflightTests
{
    [Fact]
    public void ANoOpPlayerFramePreservesEarlierDamageForLaterPreflight()
    {
        // The engine checks every frame before an action cost is paid. An
        // alter-ego player's empty branch must preserve the hero's preceding
        // lethal damage and the resulting change of first player.
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "eachPlayer": { "effect": { "if": {
              "test": { "inForm": { "player": "firstPlayer", "form": "alter-ego" } },
              "then": { "if": {
                "test": { "inForm": { "player": "you", "form": "hero" } },
                "then": { "dealDamage": { "cards": { "titled": "Peter Parker" }, "amount": 1 } }
              } },
              "else": { "attack": {
                "target": "theVillain",
                "effect": { "enemyAttacks": { "enemies": "theVillain" } }
              } }
            } } } }
            """, cost: """{ "exhaust": "this" }""");
        World? world = null;
        Card? source = null;
        var refused = Assert.Throws<RulesNotImplementedException>(() => Playing(board =>
        {
            world = board;
            source = InPlay(board, AuthoredCards.AuntMay);
            board.Seats[0].IdentityCard.TakeDamage(9);
            board.Seats[1].IdentityCard.TurnTo("01010a");
        }, heroes: ["spider_man", "captain_marvel", "she_hulk"], abilities: runner));
        Assert.Contains("suspends inside a labelled power", refused.Message, StringComparison.Ordinal);
        Assert.True(source!.Ready);
        Assert.Equal(9, world!.Seats[0].IdentityCard.Damage);
        Assert.Equal(0, world.FirstPlayer);
    }

    [Rule("rr:guard.1")]
    [Fact]
    public void TraceLocalEngagementOverridesTheCardsFrozenBoardArea()
    {
        // A minion is engaged with one player. After the hero frame moves
        // Hydra Mercenary from player zero to player one, the unchanged board
        // area must not also leave it engaged with player zero in the trace.
        // Their later frame damages Rhino, finds no minion engaged with them to
        // take that damage, moves it to their identity, eliminates them, and
        // exposes the third player's unsupported branch before any real
        // mutation occurs.
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "eachPlayer": { "effect": { "if": {
              "test": { "inForm": {
                "player": "firstPlayer", "form": "alter-ego"
              } },
              "then": { "if": {
                "test": { "inForm": { "player": "you", "form": "hero" } },
                "then": { "seq": [
                  { "discard": { "titled": "Hydra Mercenary" } },
                  { "putIntoPlay": {
                    "card": { "titled": "Hydra Mercenary" },
                    "where": "engagedWithYou"
                  } }
                ] },
                "else": { "seq": [
                  { "dealDamage": { "cards": "theVillain", "amount": 1 } },
                { "moveDamage": { "from": "theVillain", "to": { "select": { "kind": "minion", "engagedWith": "you" } }, "amount": 1 } },
                  { "moveDamage": {
                    "from": "theVillain",
                    "to": { "titled": "Peter Parker" }, "amount": 1
                  } }
                ] }
              } },
              "else": { "attack": {
                "target": "theVillain",
                "effect": { "enemyAttacks": { "enemies": "theVillain" } }
              } }
            } } } }
            """);
        World? world = null;
        Card? source = null;
        Card? mercenary = null;
        var thrown = Assert.Throws<RulesNotImplementedException>(() => Playing(board =>
        {
            world = board;
            source = InPlay(board, AuthoredCards.AuntMay);
            mercenary = board.CreateCard("01101", board.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
            board.Seats[0].IdentityCard.TakeDamage(9);
            board.Seats[1].IdentityCard.TurnTo("01010a");
        }, heroes: ["spider_man", "captain_marvel", "she_hulk"], abilities: runner));
        Assert.Contains("suspends inside a labelled power", thrown.Message, StringComparison.Ordinal);
        Assert.True(source!.Ready);
        Assert.Equal(PlayArea.Of(0), mercenary!.Area.PlayArea);
        Assert.Equal(9, world!.Seats[0].IdentityCard.Damage);
    }

}

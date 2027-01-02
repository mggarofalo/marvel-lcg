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
public sealed class ActionAbilityRepeatedEffectsGuaranteedBranchTests
{
    [Rule("rr:heal")]
    [Rule("rr:labeled-ability.4")]
    [Fact]
    public void GuaranteedBranchDoesNotKeepItsPreBranchDamageState()
    {
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "attack": {
              "target": "theVillain",
              "effect": { "seq": [
                { "if": {
                  "test": { "inForm": {
                    "player": "you", "form": "hero"
                  } },
                  "then": { "heal": {
                    "card": "theVillain", "amount": 1
                  } }
                } },
                { "moveDamage": {
                  "from": "theVillain", "to": "you", "amount": 1
                } },
                { "if": {
                  "test": { "inForm": {
                    "player": "firstPlayer", "form": "hero"
                  } },
                  "then": { "dealDamage": {
                    "cards": "theVillain", "amount": 1
                  } },
                  "else": { "activate": {
                    "enemy": "theVillain",
                    "kind": "attack"
                  } }
                } }
              ] }
            } }
            """);
        Card? source = null;
        var(game, _) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            board.Seats[0].IdentityCard.TakeDamage(9);
            board.TheCardIn(DeckType.VillainArea)!.TakeDamage(1);
        }, hero: true, heroes: ["spider_man", "captain_marvel"], abilities: runner);
        Assert.Contains(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
    }

    [Rule("rr:and")]
    [Rule("rr:heal")]
    [Rule("rr:labeled-ability.4")]
    [Fact]
    public void SingletonAndDoesNotKeepItsPreChildDamageState()
    {
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "attack": {
              "target": "theVillain",
              "effect": { "seq": [
                { "and": [
                  { "heal": {
                    "card": "theVillain", "amount": 1
                  } }
                ] },
                { "moveDamage": {
                  "from": "theVillain", "to": "you", "amount": 1
                } },
                { "if": {
                  "test": { "inForm": {
                    "player": "firstPlayer", "form": "hero"
                  } },
                  "then": { "dealDamage": {
                    "cards": "theVillain", "amount": 1
                  } },
                  "else": { "activate": {
                    "enemy": "theVillain",
                    "kind": "attack"
                  } }
                } }
              ] }
            } }
            """);
        Card? source = null;
        var(game, _) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            board.Seats[0].IdentityCard.TakeDamage(9);
            board.TheCardIn(DeckType.VillainArea)!.TakeDamage(1);
        }, hero: true, heroes: ["spider_man", "captain_marvel"], abilities: runner);
        Assert.Contains(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
    }

    [Rule("rr:otherwise")]
    [Rule("rr:labeled-ability.4")]
    [Fact]
    public void UncertainOtherwisePreservesThePathWithoutItsFallback()
    {
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "attack": {
              "target": "theVillain",
              "effect": { "seq": [
                { "draw": { "player": "you", "count": 1 } },
                { "otherwise": {
                  "effect": { "draw": { "player": "you", "count": 1 } },
                  "otherwise": { "heal": {
                    "card": "theVillain", "amount": 1
                  } }
                } },
                { "moveDamage": {
                  "from": "theVillain", "to": "you", "amount": 1
                } },
                { "if": {
                  "test": { "inForm": {
                    "player": "firstPlayer", "form": "hero"
                  } },
                  "then": { "dealDamage": {
                    "cards": "theVillain", "amount": 1
                  } },
                  "else": { "activate": {
                    "enemy": "theVillain",
                    "kind": "attack"
                  } }
                } }
              ] }
            } }
            """);
        World? world = null;
        Card? source = null;
        var refused = Assert.Throws<RulesNotImplementedException>(() => Playing(board =>
        {
            world = board;
            source = InPlay(board, AuthoredCards.AuntMay);
            board.Seats[0].IdentityCard.TakeDamage(9);
            board.TheCardIn(DeckType.VillainArea)!.TakeDamage(1);
        }, hero: true, heroes: ["spider_man", "captain_marvel"], abilities: runner));
        Assert.Contains("suspends inside a labelled power", refused.Message);
        Assert.Equal(9, world!.Seats[0].IdentityCard.Damage);
        Assert.Equal(1, world.TheCardIn(DeckType.VillainArea)!.Damage);
        Assert.True(source!.Ready);
    }

    [Rule("rr:exhausted")]
    [Rule("rr:otherwise")]
    [Rule("rr:labeled-ability.4")]
    [Fact]
    public void ExhaustedPredecessorMakesItsOtherwiseFallbackGuaranteed()
    {
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "attack": {
              "target": "theVillain",
              "effect": { "seq": [
                { "exhaust": "this" },
                { "otherwise": {
                  "effect": { "exhaust": "this" },
                  "otherwise": { "heal": {
                    "card": "theVillain", "amount": 1
                  } }
                } },
                { "moveDamage": {
                  "from": "theVillain", "to": "you", "amount": 1
                } },
                { "if": {
                  "test": { "inForm": {
                    "player": "firstPlayer", "form": "hero"
                  } },
                  "then": { "dealDamage": {
                    "cards": "theVillain", "amount": 1
                  } },
                  "else": { "activate": {
                    "enemy": "theVillain",
                    "kind": "attack"
                  } }
                } }
              ] }
            } }
            """);
        Card? source = null;
        var(game, _) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            board.Seats[0].IdentityCard.TakeDamage(9);
            board.TheCardIn(DeckType.VillainArea)!.TakeDamage(1);
        }, hero: true, heroes: ["spider_man", "captain_marvel"], abilities: runner);
        Assert.Contains(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
    }

    [Rule("rr:damage.step.1")]
    [Rule("rr:replacement-effect.1")]
    [Rule("rr:labeled-ability.4")]
    [Fact]
    public void ForcedReplacementCanLeaveALabelledPowerMoveSourceEmpty()
    {
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "attack": {
              "target": "theVillain",
              "effect": { "seq": [
                { "dealDamage": {
                  "cards": "theVillain", "amount": 1
                } },
                { "moveDamage": {
                  "from": "theVillain", "to": "you", "amount": 1
                } },
                { "if": {
                  "test": { "inForm": {
                    "player": "firstPlayer", "form": "hero"
                  } },
                  "then": { "dealDamage": {
                    "cards": "theVillain", "amount": 1
                  } },
                  "else": { "activate": {
                    "enemy": "theVillain",
                    "kind": "attack"
                  } }
                } }
              ] }
            } }
            """, includeAuthored: true);
        Card? source = null;
        var(game, _) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            var villain = board.TheCardIn(DeckType.VillainArea)!;
            board.CreateCard(AuthoredCards.ArmoredSuit, board.AreaOf(DeckType.UpgradesArea, villain.Area.PlayArea, villain.ObjectId));
            board.Seats[0].IdentityCard.TakeDamage(9);
        }, hero: true, heroes: ["spider_man", "captain_marvel"], abilities: runner);
        Assert.Contains(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
    }

    [Rule("rr:then")]
    [Rule("rr:labeled-ability.4")]
    [Fact]
    public void RemovedExhaustTargetCannotSatisfyThen()
    {
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "attack": {
              "target": { "titled": "Hydra Mercenary" },
              "effect": { "seq": [
                { "discard": { "titled": "Hydra Mercenary" } },
                { "then": {
                  "effect": { "exhaust": { "titled": "Hydra Mercenary" } },
                  "then": { "heal": {
                    "card": "theVillain", "amount": 1
                  } }
                } },
                { "moveDamage": {
                  "from": "theVillain", "to": "you", "amount": 1
                } },
                { "if": {
                  "test": { "inForm": {
                    "player": "firstPlayer", "form": "hero"
                  } },
                  "then": { "dealDamage": {
                    "cards": "theVillain", "amount": 1
                  } },
                  "else": { "activate": {
                    "enemy": "theVillain",
                    "kind": "attack"
                  } }
                } }
              ] }
            } }
            """);
        World? world = null;
        Card? source = null;
        var refused = Assert.Throws<RulesNotImplementedException>(() => Playing(board =>
        {
            world = board;
            source = InPlay(board, AuthoredCards.AuntMay);
            board.CreateCard("01101", board.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
            board.Seats[0].IdentityCard.TakeDamage(9);
            board.TheCardIn(DeckType.VillainArea)!.TakeDamage(1);
        }, hero: true, heroes: ["spider_man", "captain_marvel"], abilities: runner));
        Assert.Contains("suspends inside a labelled power", refused.Message);
        Assert.Equal(9, world!.Seats[0].IdentityCard.Damage);
        Assert.Equal(1, world.TheCardIn(DeckType.VillainArea)!.Damage);
        Assert.True(source!.Ready);
    }
}

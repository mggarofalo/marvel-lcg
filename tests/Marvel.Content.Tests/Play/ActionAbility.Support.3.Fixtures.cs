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
internal static class ActionAbilitySupportFixtures3
{
    internal static Marvel.Cards.Run.AbilityRunner EliminationEngagementCountVillainGrantRunner(bool repeated) => ConditionalVillainGrantRunner(repeated, """
        { "seq": [
          { "dealDamage": {
            "cards": { "titled": "Carol Danvers" }, "amount": 99
          } },
          { "dealDamage": {
            "cards": "theVillain", "amount": 100
          } },
          { "dealDamage": {
            "cards": "theVillain", "amount": 1
          } }
        ] }
        """, """
        { "atLeast": {
          "value": { "count": {"select": {"kind": "minion", "engagedWith": "you"}} },
          "count": 1
        } }
        """);
    internal static Marvel.Cards.Run.AbilityRunner EliminationHostedUpgradeCountVillainGrantRunner(bool repeated) => ConditionalVillainGrantRunner(repeated, """
        { "seq": [
          { "dealDamage": {
            "cards": { "titled": "Carol Danvers" }, "amount": 99
          } },
          { "dealDamage": {
            "cards": "theVillain", "amount": 100
          } },
          { "dealDamage": {
            "cards": "theVillain", "amount": 1
          } }
        ] }
        """, """
        { "atLeast": {
          "value": { "count": { "select": {"kind": "upgrade", "controller": "you"} } },
          "count": 1
        } }
        """);
    internal static Marvel.Cards.Run.AbilityRunner ControllerFormVillainGrantRunner() => ConditionalVillainGrantRunner(false, """
            { "seq": [
              { "dealDamage": {
                "cards": "theVillain", "amount": 100
              } },
              { "dealDamage": {
                "cards": "theVillain", "amount": 1
              } }
            ] }
            """, """
            { "inForm": { "player": "you", "form": "hero" } }
            """);
    internal static Marvel.Cards.Run.AbilityRunner RemovedIdentityHealthVillainGrantRunner() => ConditionalVillainGrantRunner(false, """
            { "seq": [
              { "dealDamage": {
                "cards": { "titled": "Spider-Man" }, "amount": 1
              } },
              { "dealDamage": {
                "cards": "theVillain", "amount": 100
              } },
              { "dealDamage": {
                "cards": "theVillain", "amount": 1
              } }
            ] }
            """, """
            { "atLeast": {
              "value": { "measure": {"of": { "titled": "Spider-Man" }, "total": "remainingHealth"} },
              "count": 1
            } }
            """);
    internal static Marvel.Cards.Run.AbilityRunner RelocatedUpgradeControllerVillainGrantRunner() => new(Marvel.Cards.Dsl.AbilityCatalog.Parse("""
            { "cards": [
              { "card": "01006", "abilities": [ {
                "trigger": {
                  "event": "WhenActionTriggered", "timing": "Action"
                },
                "cost": { "exhaust": "this" },
                "effect": { "attack": {
                  "target": "theVillain",
                  "effect": { "seq": [
                    { "dealDamage": {
                      "cards": { "titled": "Carol Danvers" }, "amount": 99
                    } },
                    { "dealDamage": {
                      "cards": "theVillain", "amount": 100
                    } },
                    { "dealDamage": {
                      "cards": "theVillain", "amount": 1
                    } }
                  ] }
                } }
              } ] },
              { "card": "01007", "abilities": [ {
                "trigger": { "timing": "Constant", "subject": "this" },
                "effect": { "if": {
                  "test": { "inForm": {
                    "player": "controller", "form": "hero"
                  } },
                  "then": { "grant": {
                    "card": "theVillain",
                    "keyword": "health", "amount": 10
                  } }
                } }
              } ] }
            ] }
            """));
    internal static Marvel.Cards.Run.AbilityRunner SameTitleNumericRebindingVillainGrantRunner() => ConditionalVillainGrantRunner(false, """
            { "seq": [
              { "discard": { "titled": "Shocker" } },
              { "dealDamage": {
                "cards": "theVillain", "amount": 100
              } },
              { "dealDamage": {
                "cards": "theVillain", "amount": 1
              } }
            ] }
            """, """
            { "atLeast": {
              "value": { "measure": {"of": { "titled": "Shocker" }, "total": "damage"} },
              "count": 1
            } }
            """);
    internal static Marvel.Cards.Run.AbilityRunner PermanentEliminationRunner() => new(Marvel.Cards.Dsl.AbilityCatalog.Parse("""
            { "cards": [
              { "card": "01006", "abilities": [ {
                "trigger": {
                  "event": "WhenActionTriggered", "timing": "Action"
                },
                "cost": { "exhaust": "this" },
                "effect": { "attack": {
                  "target": "theVillain",
                  "effect": { "seq": [
                    { "dealDamage": {
                      "cards": { "titled": "Spider-Man" }, "amount": 99
                    } },
                    { "draw": { "player": "you", "count": 1 } }
                  ] }
                } }
              } ] }
            ] }
            """));
    internal static Marvel.Cards.Run.AbilityRunner ReenteredNoToughVillainGrantRunner(bool repeated) => ConditionalVillainGrantRunner(repeated, """
        { "seq": [
          { "discard": { "titled": "Vulture" } },
          { "putIntoPlay": {
            "card": { "titled": "Vulture" },
            "where": "engagedWithYou"
          } },
          { "dealDamage": {
            "cards": "theVillain", "amount": 100
          } },
          { "dealDamage": {
            "cards": "theVillain", "amount": 1
          } }
        ] }
        """, """
        { "hasStatus": {
          "card": { "titled": "Vulture" }, "status": "tough"
        } }
        """);
    internal static Marvel.Cards.Run.AbilityRunner EnteredNoToughVillainGrantRunner(bool repeated) => ConditionalVillainGrantRunner(repeated, """
        { "seq": [
          { "putIntoPlay": {
            "card": { "select": {
              "in": [ "encounterDiscardPile" ],
              "title": "Hydra Mercenary"
            } },
            "where": "engagedWithYou"
          } },
          { "dealDamage": {
            "cards": "theVillain", "amount": 100
          } },
          { "dealDamage": {
            "cards": "theVillain", "amount": 1
          } }
        ] }
        """, """
        { "hasStatus": {
          "card": { "titled": "Hydra Mercenary" }, "status": "tough"
        } }
        """);
    internal static Marvel.Cards.Run.AbilityRunner HealthModifierVillainGrantRunner(bool repeated) => ConditionalVillainGrantRunner(repeated, """
        { "seq": [
          { "grantUntil": {
            "card": { "titled": "Spider-Man" },
            "keyword": "health", "amount": 1,
            "until": "EndOfRound"
          } },
          { "dealDamage": {
            "cards": "theVillain", "amount": 100
          } },
          { "dealDamage": {
            "cards": "theVillain", "amount": 1
          } }
        ] }
        """, """
        { "atLeast": {
          "value": { "measure": {"of": { "titled": "Spider-Man" }, "total": "remainingHealth"} },
          "count": 11
        } }
        """);
    internal static Marvel.Cards.Run.AbilityRunner DepartedAmountVillainGrantRunner(bool repeated) => ConditionalVillainGrantRunner(repeated, """
        { "seq": [
          { "discard": { "titled": "Vulture" } },
          { "dealDamage": {
            "cards": "theVillain", "amount": 100
          } },
          { "dealDamage": {
            "cards": "theVillain", "amount": 1
          } }
        ] }
        """, """
        { "not": { "atLeast": {
          "value": { "measure": {"of": { "titled": "Vulture" }, "total": "remainingHealth"} },
          "count": 1
        } } }
        """);
    internal static Marvel.Cards.Run.AbilityRunner ZeroHealthModifierVillainGrantRunner(bool repeated) => ConditionalVillainGrantRunner(repeated, """
        { "seq": [
          { "grantUntil": {
            "card": { "titled": "Spider-Man" },
            "keyword": "health", "amount": 0,
            "until": "EndOfRound"
          } },
          { "dealDamage": {
            "cards": "theVillain", "amount": 100
          } },
          { "dealDamage": {
            "cards": "theVillain", "amount": 1
          } }
        ] }
        """, """
        { "atLeast": {
          "value": { "measure": {"of": { "titled": "Spider-Man" }, "total": "remainingHealth"} },
          "count": 11
        } }
        """);
    internal static Marvel.Cards.Run.AbilityRunner UnrelatedModifiedVillainGrantRunner(bool repeated) => ConditionalVillainGrantRunner(repeated, """
        { "seq": [
          { "dealDamage": {
            "cards": "theVillain", "amount": 100
          } },
          { "dealDamage": {
            "cards": "theVillain", "amount": 1
          } }
        ] }
        """, """
        { "atLeast": {
          "value": { "measure": {"of": { "titled": "Spider-Man" }, "total": "attack"} },
          "count": 3
        } }
        """);
}

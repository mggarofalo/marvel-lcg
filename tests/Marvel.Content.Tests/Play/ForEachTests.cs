using Marvel.Rules.Setup;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>Count-based “for each” effects — <c>rr:for-each</c>.</summary>
public sealed class ForEachTests
{
    private const string Campaign = "rhino";
    private const string SourceFace = "01110";
    private const uint Seed = 12345;

    private static readonly SetupCatalog Setup =
        SetupCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json")));

    private static readonly CardCatalog Cards =
        CardCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    [Rule("rr:for-each.1")]
    [Rule("rr:for-each.2")]
    [Fact]
    public void DamageWithoutChooseIsOneCombinedInstanceAgainstOneTarget()
    {
        // “That effect applies to a single target” and is “a single instance
        // of damage dealt.” Three iterations of one damage therefore produce
        // one three-damage instance. Tough prevents all of that instance; a
        // resolver that looped would spend Tough and then deal two damage.
        var world = Deal();
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        Statuses.Give(world, villain, Statuses.Tough);
        var runner = Runner(
            """
            { "forEach": { "count": 3, "effect": {
              "dealDamage": { "cards": "theVillain", "amount": 1 }
            } } }
            """);

        Resolve(world, runner);

        Assert.Equal(0, villain.Damage);
        Assert.False(Statuses.Has(world, villain, Statuses.Tough));
    }

    [Rule("rr:for-each.1")]
    [Rule("rr:for-each.2")]
    [Fact]
    public void ThreatWithoutChooseIsOneCombinedRemoval()
    {
        // “A single instance of … threat removed”: the event stream must say
        // four became one once, not expose three one-point removals that
        // responses could observe separately.
        var world = Deal();
        var scheme = world.TheCardIn(DeckType.MainSchemesArea)!;
        scheme.PlaceTokens("k_threat", 4);
        var runner = Runner(
            """
            { "forEach": { "count": 3, "effect": {
              "removeThreat": {
                "scheme": "theMainScheme", "amount": 1 }
            } } }
            """);

        var events = Resolve(world, runner);

        Assert.Equal(1, scheme.Tokens.GetValueOrDefault("k_threat"));
        var removal = Assert.Single(events.OfType<FieldSet>(), change =>
            change.Card == scheme.ObjectId && change.Field == "k_threat");
        Assert.Equal(4, removal.From);
        Assert.Equal(1, removal.To);
    }

    [Rule("rr:for-each.1")]
    [Fact]
    public void UnsupportedTargetedShapeRaisesBeforeItCanRetarget()
    {
        // The one-target rule applies to the whole repeated effect, including
        // a target nested in a sequence. The executable binding that would
        // persist that target does not exist yet, so the engine refuses before
        // the first iteration rather than defeating the minion and silently
        // re-running the selector against the enemies that remain.
        var world = Deal();
        var guard = world.CreateCard(
            "01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var runner = Runner(
            """
            { "forEach": { "count": 2, "effect": { "seq": [
              { "dealDamage": {
                "cards": { "select": { "kind": ["villain", "minion"] } }, "amount": 3
              } }
            ] } } }
            """);

        var refused = Assert.Throws<RulesNotImplementedException>(() =>
            Resolve(world, runner));

        Assert.Contains("one target cannot be persisted", refused.Message);
        Assert.Equal(0, guard.Damage);
        Assert.Equal(DeckType.EngagedEnemiesArea, guard.Area.Type);
    }

    [Rule("rr:for-each.1")]
    [Fact]
    public void AddToHandWithoutChooseDoesNotRunAFreshTargetLookup()
    {
        // addToHand is target-bearing too. Until no-choice for-each carries a
        // persisted target binding, it must fail before moving even a stable
        // first target; omitting this leaf would let a dynamic selector move a
        // different card on the next iteration.
        var world = Deal();
        var runner = Runner(
            """{ "forEach": { "count": 2, "effect": { "moveCard": {"card": "this", "to": "yourHand"} } } }""");
        var source = world.CreateCard(SourceFace, world.AreaOf(DeckType.RevealingArea));

        var refused = Assert.Throws<RulesNotImplementedException>(() =>
            runner.ExecuteReveal(world, source, 0));

        Assert.Contains("one target cannot be persisted", refused.Message);
        Assert.Equal(DeckType.RevealingArea, source.Area.Type);
    }

    [Rule("rr:for-each.3")]
    [Rule("rr:for-each.3.1")]
    [Rule("rr:for-each.3.2")]
    [Fact]
    public void ChooseReevaluatesLegalTargetsAfterEverySeparateInstance()
    {
        // Each iteration is separate and “the game state updates after each
        // instance.” Guard initially leaves only the minion attackable. The
        // first three damage defeats it; only then may the next iteration
        // offer the villain. Reusing the first prompt or resolving both before
        // defeat would make the second answer illegal.
        var world = Deal();
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var guard = world.CreateCard(
            "01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var runner = Runner(
            """
            { "forEach": { "count": 2, "effect": {
              "chooseCard": {
                "from": { "select": { "kind": ["villain", "minion"] } },
                "effect": { "attack": { "target": "chosen", "effect": {
                  "dealAttackDamage": { "cards": "chosen", "amount": 3 }
                } } }
              }
            } } }
            """);
        var source = world.CreateCard(SourceFace, world.AreaOf(DeckType.RevealingArea));

        runner.ExecuteReveal(world, source, 0);
        var events = new List<GameEvent>();
        var firstPrompt = Sequence.Work(world, world.Facts, runner, events)!;
        Assert.Equal([guard.ObjectId], firstPrompt.Affordances.Select(each => each.Id));
        Sequence.Answer(world, world.Facts, runner, firstPrompt, Decision.Take(guard.ObjectId), events);
        var secondPrompt = Sequence.Work(world, world.Facts, runner, events)!;
        Assert.Equal(DeckType.EncounterDiscardPile, guard.Area.Type);
        Assert.Contains(events, gameEvent => gameEvent is CardsMoved);
        Assert.Equal([villain.ObjectId], secondPrompt.Affordances.Select(each => each.Id));
        Sequence.Answer(world, world.Facts, runner, secondPrompt, Decision.Take(villain.ObjectId), events);
        Sequence.Finish(world, world.Facts, runner, events);

        Assert.Equal(3, villain.Damage);
    }

    [Rule("rr:for-each.4")]
    [Fact]
    public void AModifierChangesEveryChosenInstance()
    {
        // “That modifier is applied to each instance.” The lasting effect is
        // the other ability's +1 ATK, read beside Rhino's printed two. Two choices
        // therefore deal three each. Applying the modifier once to the whole
        // repeated effect would deal only five.
        var world = Deal();
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var source = world.CreateCard(SourceFace, world.AreaOf(DeckType.RevealingArea));
        world.Effects.Register(new ContinuousEffect(
            EffectSource.LastingEffect,
            Kind: "attack",
            Amount: 1,
            Card: source.ObjectId,
            Affects: villain.ObjectId));
        var runner = Runner(
            """
            { "forEach": { "count": 2, "effect": {
              "chooseCard": {
                "from": { "select": { "kind": ["villain", "minion"] } },
                "effect": { "dealDamage": {
                  "cards": "chosen",
                  "amount": { "modified": { "card": "theVillain", "field": "attack" } }
                } }
              }
            } } }
            """);

        runner.ExecuteReveal(world, source, 0);
        var events = new List<GameEvent>();
        for (int instance = 0; instance < 2; instance++)
        {
            var prompt = Sequence.Work(world, world.Facts, runner, events)!;
            Sequence.Answer(world, world.Facts, runner, prompt, Decision.Take(villain.ObjectId), events);
        }
        Sequence.Finish(world, world.Facts, runner, events);

        Assert.Equal(6, villain.Damage);
    }

    private static AbilityRunner Runner(string effect) => new(AbilityCatalog.Parse(
        $$"""
        { "cards": [ { "card": "{{SourceFace}}", "abilities": [ {
          "trigger": { "event": "WhenCardRevealed", "timing": "WhenRevealed",
                       "subject": "this" },
          "effect": {{effect}}
        } ] } ] }
        """));

    private static IReadOnlyList<GameEvent> Resolve(World world, AbilityRunner runner)
    {
        var source = world.CreateCard(SourceFace, world.AreaOf(DeckType.RevealingArea));
        return runner.ExecuteReveal(world, source, 0).Events;
    }

    private static World Deal() => WorldSetup.DealWithoutCardAbilities(
        Cards,
        Blueprints.From(Dealer.DealOrder(Setup, Campaign, ["spider_man"]), Cards),
        [Setup.Hero("spider_man").Name],
        Seed);
}

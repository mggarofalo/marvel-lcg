using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>The activations an each-player effect's parts make, read by a later part and after the loop.</summary>
public sealed class EachPlayerActivationReceiptTests
{
    // "Each minion engaged with a player attacks that player. Each player who was not attacked
    // this way searches the encounter deck for a minion and puts it into play." Synthetic.
    private const string TwoLoops = """
        {"seq":[
          {"eachPlayer":{"effect":{"activate":{"enemy":{"select":{"kind":"minion","engagedWith":"you"}},"kind":"attack","target":"you","amount":AMOUNT}}}},
          {"eachPlayer":{"effect":{"if":{"test":{"not":{"atLeast":{"value":{"measure":{"of":"activated","target":"you"}},"count":1}}},
            "then":{"search":{"in":["encounterDeck"],"for":{"kind":"minion"},"then":{"putIntoPlay":{"card":"chosen"}}}}}}}}
        ]}
        """;

    private static readonly string[] Attackers = ["01101", "01102"];

    private static AbilityRunner Revealed(string card, string timing = "WhenRevealed", int amount = 0) => new(AbilityCatalog.Parse($$"""
        {"cards":[{"card":"{{card}}","abilities":[{
          "trigger":{"timing":"{{timing}}","event":"WhenCardRevealed","subject":"this"},
          "effect":{{TwoLoops.Replace("AMOUNT", amount.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)}}}]}]}
        """));

    [Theory]
    [InlineData(true, new int[0])]
    [InlineData(false, new[] { 0 })]
    [Rule("rr:activation.7")]
    [Rule("rr:each-player")]
    public void AnActivateResolvedOncePerPlayerLeavesEveryPlayersAttackInTheReceipt(bool bothEngaged, int[] searching)
    {
        // "An effect that initiates an enemy activation is considered resolved after that
        // activation has fully resolved." "Each player resolves that effect one at a time."
        // The receipt grows with each player's activations, so a later each-player reads who
        // was attacked "this way".
        var runner = Revealed("04147");
        var (_, world) = Playing(_ => { }, hero: true, heroes: ["spider_man", "captain_marvel"], abilities: runner);
        world.Seats[1].IdentityCard.TurnTo("01010a");
        if (bothEngaged) world.CreateCard("04145", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        world.CreateCard("04145", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(1)));
        var reserve = world.CreateCard("04145", world.AreaOf(DeckType.EncounterDeck));
        runner.ExecuteReveal(world, world.CreateCard("04147", world.AreaOf(DeckType.RevealingArea)), 0);
        var searches = new List<int>();

        var events = Finish(world, runner, prompt =>
        {
            searches.Add(prompt.Player);
            return Decision.Take(reserve.ObjectId);
        });

        Assert.Equal(bothEngaged ? 2 : 1, events.OfType<AttackCompleted>().Count());
        Assert.Equal(searching, searches);
    }

    [Fact]
    [Rule("rr:activation.7")]
    public void APartThatMakesNoActivationPassesTheEarlierAttacksOn()
    {
        // Three players, only the first engaged. The second player's part makes no activation
        // and never waits, and must still hand the first player's attack on: the second and
        // third players search, the first does not.
        var runner = Revealed("04147");
        var (_, world) = Playing(_ => { }, hero: true,
            heroes: ["spider_man", "captain_marvel", "she_hulk"], abilities: runner);
        world.CreateCard("04145", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var deck = world.AreaOf(DeckType.EncounterDeck);
        Card[] reserves = [world.CreateCard("04145", deck), world.CreateCard("04145", deck)];
        runner.ExecuteReveal(world, world.CreateCard("04147", world.AreaOf(DeckType.RevealingArea)), 0);
        var searches = new List<int>();

        var events = Finish(world, runner, prompt =>
        {
            searches.Add(prompt.Player);
            return Decision.Take(reserves[searches.Count - 1].ObjectId);
        });

        Assert.Single(events.OfType<AttackCompleted>());
        Assert.Equal([1, 2], searches);
    }

    [Fact]
    [Rule("rr:each-player")]
    public void WhatOnePartCountedStaysThatPlayersOwn()
    {
        // Synthetic: "Each player is attacked by each minion engaged with them, and places 1
        // threat on the main scheme if that attack damaged them." Only the first player is
        // engaged and takes damage. The second player's part starts from what the ability held
        // when the loop began: the damage the first part counted is not theirs, so one threat
        // is placed, not two. Only the activation receipt crosses parts, which is ours.
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[{"card":"04147","abilities":[{
              "trigger":{"timing":"WhenRevealed","event":"WhenCardRevealed","subject":"this"},
              "effect":{"eachPlayer":{"effect":{"seq":[
                {"if":{"test":{"exists":{"select":{"kind":"minion","engagedWith":"you"}}},
                  "then":{"activate":{"enemy":{"select":{"kind":"minion","engagedWith":"you"}},"kind":"attack","target":"you"}}}},
                {"if":{"test":{"atLeast":{"value":{"result":"activationDamagePlaced"},"count":1}},
                  "then":{"placeThreat":{"scheme":"theMainScheme","amount":1}}}}]}}}}]}]}
            """));
        var (_, world) = Playing(_ => { }, hero: true, heroes: ["spider_man", "captain_marvel"], abilities: runner);
        world.CreateCard("04145", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var main = world.AreaOf(DeckType.MainSchemesArea).Cards.Single();
        long before = main.Tokens.GetValueOrDefault("k_threat");
        runner.ExecuteReveal(world, world.CreateCard("04147", world.AreaOf(DeckType.RevealingArea)), 0);

        var events = Finish(world, runner, prompt => throw new InvalidOperationException(prompt.Description));

        Assert.Single(events.OfType<AttackCompleted>());
        Assert.True(world.Seats[0].IdentityCard.Damage > 0);
        Assert.Equal(before + 1, main.Tokens.GetValueOrDefault("k_threat"));
    }

    [Fact]
    [Rule("rr:each-player.1")]
    [Rule("rr:activation.5")]
    public void TheFirstPlayerOrdersThePlayersAndEachPlayerOrdersTheirOwnAttackers()
    {
        // rr:each-player.1: "the first player decides the order." rr:activation.5: "If
        // multiple enemies activate against you simultaneously, resolve ... minion activations
        // in the order of your choice." Each player's attackers finish before the next
        // player's part begins.
        var runner = Revealed("04147");
        var (_, world) = Playing(_ => { }, hero: true, heroes: ["spider_man", "captain_marvel"], abilities: runner);
        world.Seats[1].IdentityCard.TurnTo("01010a");
        Card[][] minions = [.. Enumerable.Range(0, 2).Select(player => Enumerable.Range(0, 2).Select(_ =>
            world.CreateCard("04145", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(player)))).ToArray())];
        runner.ExecuteReveal(world, world.CreateCard("04147", world.AreaOf(DeckType.RevealingArea)), 0);
        var events = new List<GameEvent>();
        var orders = new List<(int Player, string Rule, int Attacks)>();

        for (var prompt = Sequence.Work(world, world.Facts, runner, events); prompt is not null;
             prompt = Sequence.Work(world, world.Facts, runner, events))
        {
            var decision = Decision.Decline;
            if (prompt.Asking == Question.Order)
            {
                var offer = Assert.Single(prompt.Affordances);
                orders.Add((prompt.Player, offer.Targets!.Rule, events.OfType<AttackCompleted>().Count()));
                decision = new Decision(offer.Id, offer.Targets.Legal.Reverse().ToArray());
            }
            Sequence.Answer(world, world.Facts, runner, prompt, decision, events);
        }

        // The players are ordered second-then-first by the reversed answer; the search loop
        // orders them again and nobody searches.
        Assert.Equal(
            [(0, "rr:each-player.1", 0), (1, "rr:activation.5", 0), (0, "rr:activation.5", 2), (0, "rr:each-player.1", 4)],
            orders);
        Assert.Equal(
            [minions[1][1].ObjectId, minions[1][0].ObjectId, minions[0][1].ObjectId, minions[0][0].ObjectId],
            events.OfType<AttackCompleted>().Select(attack => attack.Enemy));
    }

    [Fact]
    [Rule("rr:player-elimination.5")]
    [Rule("rr:defend-defense.5")]
    public void ADefenderEliminatedAsTheLastPlayerStillLeavesTheSearchLoopToResolve()
    {
        // The second player defends the first player's attacker and is eliminated by it.
        // rr:defend-defense.5 makes them the attacked player; rr:player-elimination.5 says
        // "resolve the entire ability", so the first player, not attacked, still searches.
        // The attack has +5 ATK so that it defeats the defending hero.
        var runner = Revealed("04147", amount: 5);
        var (_, world) = Playing(_ => { }, hero: true, heroes: ["spider_man", "captain_marvel"], abilities: runner);
        var defender = world.Seats[1].IdentityCard;
        defender.TurnTo("01010a");
        defender.TakeDamage(world.Facts.PrintedValue(defender.FaceId, "HP", 2) - 1);
        world.CreateCard("04145", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var reserve = world.CreateCard("04145", world.AreaOf(DeckType.EncounterDeck));
        runner.ExecuteReveal(world, world.CreateCard("04147", world.AreaOf(DeckType.RevealingArea)), 0);
        var searches = new List<int>();

        Finish(world, runner, prompt =>
        {
            searches.Add(prompt.Player);
            return Decision.Take(reserve.ObjectId);
        }, prompt => prompt.Player == 1 && prompt.Affordances.Any(option => option.AnchorId == defender.ObjectId)
            ? Decision.Take(prompt.Affordances.Single(option => option.AnchorId == defender.ObjectId).Id)
            : Decision.Decline);

        Assert.True(world.Seats[1].Eliminated);
        Assert.Equal([0], searches);
        Assert.Equal(0, reserve.Area.PlayArea.Player);
    }

    [Fact]
    [Rule("rr:activation.8")]
    [Rule("rr:activation.8.1")]
    [Rule("rr:activation.5")]
    public void RevealedDuringAnotherActivationEachPartWaitsForTheOneBefore()
    {
        // rr:activation.8: "the newly initiated activation resolves after the current
        // activation has finished resolving"; .8.1: "If multiple activations are initiated
        // this way, the first player decides the order". The boost is turned up during the
        // villain's attack, so the first part's attackers are ordered by the first player.
        // The second part begins only when those attacks have finished, after the enclosing
        // attack has ended, so its own player orders them (rr:activation.5). The second player
        // is the first player here and is ordered first. Reading the later
        // part that way is ours: no rule speaks of an each-player effect that spans the end of
        // an activation. Nobody searches: every player was attacked this way.
        var (world, groups, boost) = WreckingEncounterCardFixture.Create("07024", 1, players: 2, boostFace: "07037");
        var runner = Revealed("07024", "Boost");
        world.Abilities = runner;
        world.FirstPlayer = 1;
        Card[][] minions = [.. Enumerable.Range(0, 2).Select(player => Attackers.Select(face =>
            world.CreateCard(face, world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(player)))).ToArray())];
        World.MoveToTop(boost, groups[1].Deck);
        world.Agenda.Add(new PhaseStep(new EnemyAttackOperation(), 1, 1, Subject: groups[1].Villain.ObjectId, Seat: 1));
        var events = new List<GameEvent>();
        var orders = new List<(int Player, string Rule, int MinionAttacks)>();
        int MinionAttacks() => events.OfType<AttackCompleted>().Count(attack => attack.Enemy != groups[1].Villain.ObjectId);

        for (var prompt = Sequence.Work(world, world.Facts, runner, events); prompt is not null;
             prompt = Sequence.Work(world, world.Facts, runner, events))
        {
            var decision = Decision.Decline;
            if (prompt.Asking == Question.Order)
            {
                var offer = Assert.Single(prompt.Affordances);
                orders.Add((prompt.Player, offer.Targets!.Rule, MinionAttacks()));
                // The players in the order offered, first player first; each batch of attackers reversed.
                decision = new Decision(offer.Id, offer.Targets.Rule == "rr:each-player.1"
                    ? offer.Targets.Legal.ToArray() : offer.Targets.Legal.Reverse().ToArray());
            }
            else Assert.NotEqual(Question.Element, prompt.Asking);
            Sequence.Answer(world, world.Facts, runner, prompt, decision, events);
        }

        Assert.Equal(
            [(1, "rr:each-player.1", 0), (1, "rr:activation.8.1", 0), (0, "rr:activation.5", 2), (1, "rr:each-player.1", 4)],
            orders);
        Assert.Equal(
            [minions[1][1].ObjectId, minions[1][0].ObjectId, minions[0][1].ObjectId, minions[0][0].ObjectId],
            events.OfType<AttackCompleted>().Where(attack => attack.Enemy != groups[1].Villain.ObjectId)
                .Select(attack => attack.Enemy));
    }

    private static List<GameEvent> Finish(World world, AbilityRunner runner, Func<Prompt, Decision> answer,
        Func<Prompt, Decision>? optional = null)
    {
        var events = new List<GameEvent>();
        var prompt = Sequence.Work(world, world.Facts, runner, events);
        for (int step = 0; prompt is not null; step++)
        {
            Assert.True(step < 60, prompt.Description);
            var decision = prompt.Cancellable ? optional?.Invoke(prompt) ?? Decision.Decline
                : prompt.Affordances is [{ Verb: "Order", Targets: { } targets } order] ? new Decision(order.Id, targets.Legal.ToArray())
                : answer(prompt);
            Sequence.Answer(world, world.Facts, runner, prompt, decision, events);
            prompt = Sequence.Work(world, world.Facts, runner, events);
        }
        return events;
    }
}

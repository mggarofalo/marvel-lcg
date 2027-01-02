using Marvel.Content.Tests.Cards;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class AttackLifecycleTests
{
    private const string ForThisAttack = """{ "grant": { "card": "you", "trait": "AERIAL", "during": "attack" } }""";
    private const string UntilEndOfTurn = """{ "grantUntil": { "card": "you", "trait": "AERIAL", "until": "EndOfTurn" } }""";

    [Rule("rr:lasting-effects.6")]
    [Theory]
    [InlineData(ForThisAttack, false)]
    [InlineData(UntilEndOfTurn, true)]
    public void AnEndOfAttackGrantIsNotOfferedAfterThePlayersAttackHasEnded(string grant, bool offered)
    {
        // rr:lasting-effects.6: "A lasting effect that expires at the end of a
        // specified time period can only be initiated during that time period."
        // A finished player attack leaves no attack period open; the turn's
        // period is open, so the same grant until the end of the turn is offered.
        var runner = Runner(AuthoredCards.AuntMay, "Action",
            grant);
        Card? source = null;
        var (game, world) = Playing(board => source = InPlay(board, AuthoredCards.AuntMay),
            hero: true, abilities: runner);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var attack = Assert.Single(game.Pending!.Affordances, offer =>
            offer.AnchorId == world.Seats[0].IdentityCard.ObjectId && offer.Verb == BasicPowers.AttackVerb);
        game.Resolve(new Decision(attack.Id, [villain.ObjectId]));
        Assert.True(villain.Damage > 0);
        Assert.NotNull(world.CharacterAttack);
        Assert.Null(ActiveAttack.From(world));

        Assert.Equal(offered, game.Pending!.Affordances.Any(offer => offer.AnchorId == source!.ObjectId));
        Assert.False(Traits.Has(world, world.Seats[0].IdentityCard, "AERIAL", world.Facts));
    }

    [Rule("rr:lasting-effects.6")]
    [Rule("rr:attack-player-ability-type.step.7")]
    [Theory]
    [InlineData(ForThisAttack, false)]
    [InlineData(UntilEndOfTurn, true)]
    public void AnEndOfAttackGrantIsNotOfferedInTheResponseToThatAttacksEnd(string grant, bool offered)
    {
        // The window after the attack ends belongs to that attack's
        // occurrence, but its period is over: "can only be initiated during
        // that time period". The turn's period is still open.
        var runner = Runner(AuthoredCards.AuntMay, "Response",
            grant,
            eventName: "WhenAttackEnds");
        Card? source = null;
        var (game, world) = Playing(board => source = InPlay(board, AuthoredCards.AuntMay),
            hero: true, abilities: runner);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var attack = Assert.Single(game.Pending!.Affordances, offer =>
            offer.AnchorId == world.Seats[0].IdentityCard.ObjectId && offer.Verb == BasicPowers.AttackVerb);
        game.Resolve(new Decision(attack.Id, [villain.ObjectId]));

        Assert.Equal(offered, game.Pending!.Affordances.Any(offer => offer.AnchorId == source!.ObjectId));
        Assert.False(Traits.Has(world, world.Seats[0].IdentityCard, "AERIAL", world.Facts));
    }

    [Rule("rr:activation.6")]
    [Rule("rr:attack-enemy-activation")]
    [Fact]
    public void ExtraTargetsOfADepartedAttackerDoNotJoinTheNextAttack()
    {
        // rr:activation.6: "if an activating minion leaves play, that minion's
        // activation ends immediately and no further steps of that activation
        // resolve." Whirlwind's forced interrupt adds the other heroes to his
        // own attack; when he leaves play in that window, they belong to no
        // later attack.
        var world = new World(Cards, players: 3);
        for (int player = 0; player < 3; player++)
        {
            var seat = world.CreateSeat($"p{player}");
            seat.IdentityCard = world.CreateCard("01001a", seat.Hero);
            world.CreateCard("01088", seat.Deck);
            world.CreateCard("01089", seat.Deck);
        }
        var villain = world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        var whirlwind = world.CreateCard(
            "01130", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        InPlay(world, AuthoredCards.AuntMay);
        var runner = Runner(AuthoredCards.AuntMay, "Interrupt",
            """{ "draw": { "player": "you", "count": 1 } }""",
            eventName: "WhenAttackInitiated", includeAuthored: true);
        world.Abilities = runner;
        world.Agenda.Add(new PhaseStep(new EnemyAttackOperation { DealBoostCards = false },
            Round: 1, Number: 2, Subject: whirlwind.ObjectId, Seat: 0));
        world.Agenda.Add(new PhaseStep(new EnemyAttackOperation { DealBoostCards = false },
            Round: 1, Number: 2, Subject: villain.ObjectId, Seat: 0));

        var events = new List<GameEvent>();
        int answers = 0;
        while (Sequence.Work(world, Cards, runner, events) is { } prompt)
        {
            Assert.True(++answers <= 20, prompt.Label);
            if (whirlwind.Area.Type == DeckType.EngagedEnemiesArea
                && prompt.Asking == Question.Opportunity)
                CardPlacement.Arrange(whirlwind, world.AreaOf(DeckType.EncounterDiscardPile));
            Sequence.Answer(world, Cards, runner, prompt,
                prompt.Cancellable ? Decision.Decline : Decision.Take(prompt.Affordances[0].Id), events);
        }

        Assert.Equal(DeckType.EncounterDiscardPile, whirlwind.Area.Type);
        Assert.True(world.Seats[0].IdentityCard.Damage > 0);
        Assert.Equal(0, world.Seats[1].IdentityCard.Damage);
        Assert.Equal(0, world.Seats[2].IdentityCard.Damage);
    }

    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));
}

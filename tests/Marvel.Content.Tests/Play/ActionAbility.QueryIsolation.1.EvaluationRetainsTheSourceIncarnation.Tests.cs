using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;
public sealed class ActionAbilityQueryIsolationEvaluationRetainsTheSourceIncarnationTests
{
    [Fact]
    [Rule("rr:search.3")]
    public void ATakeOfEachCardInADeckPublishesItsSearchAndShufflesTheDeck()
    {
        // A take of each card a selection finds in a deck exposes the search when it
        // resolves; previewing the same selection publishes nothing. rr:search.3: "If any
        // portion of a deck is searched, upon completion of that ... card ability, shuffle
        // that entire deck."
        const string moved = "cards", destination = "ownerHand";
        var runner = Runner(AuthoredCards.AuntMay, "Action", $$$$$$"""
            {"moveCard":{"{{{{{{moved}}}}}}":{"select":{"in":"yourDeck","title":"Genius"}},"to":"{{{{{{destination}}}}}}"}}
            """);
        Card? source = null;
        var(game, world) = Playing(board => source = InPlay(board, AuthoredCards.AuntMay), abilities: runner);
        var genius = Assert.Single(world.Cards, card => world.Facts.Title(card.FaceId) == "Genius");
        World.MoveToTop(genius, world.Seats[0].Deck);
        var action = Assert.Single(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
        string before = world.Digest().Canonical();
        Assert.Contains(runner.Actions(world, 0), option => option.Card == source!.ObjectId);
        Assert.Equal(before, world.Digest().Canonical());
        int hand = world.Seats[0].Hand.Cards.Count;
        long words = world.Random.Generator.WordsConsumed;
        var result = game.Resolve(Decision.Take(action.Id));
        Assert.Single(result.Information, signal => signal.Kind == InformationKind.Search);
        Assert.Equal(world.Seats[0].Hand, genius.Area);
        Assert.Equal(hand + 1, world.Seats[0].Hand.Cards.Count);
        Assert.True(world.Random.Generator.WordsConsumed > words);
        Assert.Equal(Question.TurnOption, game.Pending!.Asking);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EvaluationRetainsTheSourceIncarnationAcrossAChoice(bool choice)
    {
        // A query captures the source binding established by the live ability.
        // Reading again after it reenters play cannot bind a new incarnation.
        string before = choice ? """{"choose":{"options":[{"heal":{"card":"you","amount":1}},{"heal":{"card":"you","amount":2}}]}},""" : "";
        var runner = Runner(AuthoredCards.Shocker, "Action", $$$$$$"""
            {"seq":[{{{{{{before}}}}}}{"discard":"this"},
              {"putIntoPlay":{"card":"this","where":"engagedWithYou"}},
              {"if":{"test":{"exists":"this"},
                "then":{"placeCounters":{"card":"this","counter":"test","count":1}},
                "else":{"heal":{"card":"you","amount":1}}}}]}
            """);
        Card? source = null;
        var(game, world) = Playing(board =>
        {
            source = board.CreateCard(AuthoredCards.Shocker, board.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
            board.Seats[0].IdentityCard.TakeDamage(3);
        }, abilities: runner);
        var action = Assert.Single(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
        game.Resolve(Decision.Take(action.Id));
        if (choice)
        {
            Assert.Equal(Question.Option, game.Pending!.Asking);
            game.Resolve(Decision.Take(0));
        }

        Assert.Equal(DeckType.EngagedEnemiesArea, source!.Area.Type);
        Assert.DoesNotContain("c_test", source.Tokens.Keys);
        Assert.Equal(choice ? 1 : 2, world.Seats[0].IdentityCard.Damage);
        Assert.Equal(Question.TurnOption, game.Pending!.Asking);
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [InlineData("minionsEngagedWithYou")]
    [InlineData("sideSchemes")]
    [InlineData("schemes")]
    [InlineData("canThwart")]
    [InlineData("charactersYouControl")]
    [InlineData("alliesYouControl")]
    [InlineData("identitiesWithTechInDiscard")]
    [InlineData("dronesEngagedWithYou")]
    [InlineData("canMakeTheCall")]
    public void QueryingAnEmptyAreaDoesNotAllocateIt(string query)
    {
        // Evaluation is an engine-owned read boundary. Even empty areas and
        // their future ids must be unchanged by repeatedly asking for actions.
        string selector = query switch
        {
            "minionsEngagedWithYou" => """{"select":{"kind":"minion","engagedWith":"you"} }""",
            "sideSchemes" => """{"select":{"kind":"sideScheme"} }""",
            "schemes" => """{"select":{"kind":["mainScheme","sideScheme"]} }""",
            "charactersYouControl" => """{"select":{"kind":["hero","alterEgo","ally"],"controller":"you"} }""",
            "alliesYouControl" => """{"select":{"kind":"ally","controller":"you"} }""",
            "dronesEngagedWithYou" => """{"withTrait":{"cards":{"select": {"kind": "minion", "engagedWith": "you"}},"trait":"DRONE"}}""",
            "identitiesWithTechInDiscard" => """{"withMatchingPlayerArea":{"cards":{"select":{"kind":["hero","alterEgo"]} },"area":"discardPile","kind":"upgrade","trait":"TECH"}}""",
            _ => $$$$$$"""{"query":"{{{{{{query}}}}}}"}""",
        };
        string condition = query == "canMakeTheCall" ? """{"canMakeTheCall":"game"}"""
            : query == "canThwart" ? """{"canThwart":{"select":{"kind":["mainScheme","sideScheme"]} } }""" : $$$$$$"""{"exists":{{{{{{selector}}}}}}}""";
        var runner = Runner(AuthoredCards.AuntMay, "Action", $$$$$$"""
            {"if":{"test":{{{{{{condition}}}}}},
              "then":{"placeCounters":{"card":"this","counter":"test","count":1}},
              "else":{"placeCounters":{"card":"this","counter":"test","count":2}}}}
            """);
        var(world, source) = FixedCountBoard(runner, players: 2);
        var areas = world.Areas.ToArray();
        string digest = world.Digest().Canonical();
        Assert.Contains(runner.Actions(world, 0), action => action.Card == source.ObjectId);
        Assert.Contains(runner.Actions(world, 0), action => action.Card == source.ObjectId);
        Assert.Equal(areas, world.Areas);
        Assert.Equal(digest, world.Digest().Canonical());
        Assert.DoesNotContain("c_test", source.Tokens.Keys);
        Assert.Equal(0, world.Random.Generator.WordsConsumed);
        Assert.False(world.Agenda.IsBusy);
        var next = world.CreateArea(DeckType.EncounterDeck);
        Assert.Equal(areas.Length, next.Id);
    }
}

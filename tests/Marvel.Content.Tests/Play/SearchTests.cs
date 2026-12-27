using System.Text.Json;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Content.Tests.Soundness;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary><c>search</c>: the one reader of a deck that asks, and the shuffle that follows it.</summary>
public sealed class SearchTests : CoreCardTestBase
{
    private const string ToHand = "{\"moveCard\":{\"card\":\"chosen\",\"to\":\"yourHand\"}}";

    [Rule("rr:search.3")]
    [Fact]
    public void ASearchThatFindsNothingResolvesNoThenAndStillShufflesTheDeck()
    {
        // rr:search.3: "If any portion of a deck is searched, upon completion of that game step,
        // game function, or card ability, shuffle that entire deck."
        var (runner, world) = Dealt(Search("\"in\":\"yourDeck\",\"for\":{\"title\":\"Nobody\"}"));
        var deck = world.Seats[0].Deck;
        var before = deck.Cards.Select(card => card.ObjectId).ToList();
        int hand = world.Seats[0].Hand.Cards.Count;
        long words = world.Random.Generator.WordsConsumed;

        Assert.Null(Initiate(runner, world));

        Assert.Equal(hand, world.Seats[0].Hand.Cards.Count);
        Assert.Equal(before.Order(), deck.Cards.Select(card => card.ObjectId).Order());
        Assert.NotEqual(before, deck.Cards.Select(card => card.ObjectId));
        Assert.True(world.Random.Generator.WordsConsumed > words);
    }

    [Rule("rr:search")]
    [Fact]
    public void ASearchThatFindsOneCardTakesItWithoutAsking()
    {
        // rr:search: "If the player finds a card that satisfies the criteria of the search, the
        // player adds that card to the game area indicated by the instructions on the search effect."
        var only = Titled(copies => copies == 1);
        var (runner, world) = Dealt(Search("\"in\":\"yourDeck\",\"for\":{\"title\":" + Json(only.Title) + "}"));

        Assert.Null(Initiate(runner, world));

        Assert.Same(world.Seats[0].Hand, world.Cards[only.Cards[0]].Area);
    }

    [Rule("rr:search.1")]
    [Rule("rr:search.2")]
    [Fact]
    public void ASearchThatFindsSeveralAsksTheSearchingPlayerAndTheRestStayInTheDeck()
    {
        // rr:search.1: "If a player finds multiple cards that satisfy the criteria of a search, the
        // player chooses among those options." rr:search.2: "Cards being searched are not
        // considered to leave the searched area."
        var several = Titled(copies => copies > 1);
        var (runner, world) = Dealt(Search("\"in\":\"yourDeck\",\"for\":{\"title\":" + Json(several.Title) + "}"));
        long words = world.Random.Generator.WordsConsumed;

        var asked = Initiate(runner, world);

        Assert.NotNull(asked);
        Assert.Equal(0, asked.Player);
        Assert.Equal(Question.Element, asked.Asking);
        Assert.True(asked.ExposesConcealedCandidates);
        Assert.Equal(several.Cards.Order(), asked.Affordances.Select(affordance => affordance.AnchorId).Order());
        Assert.Equal(words, world.Random.Generator.WordsConsumed);
        int answer = several.Cards[^1];
        Sequence.Answer(world, world.Facts, runner, asked, Take(asked, answer), []);
        Assert.Null(Sequence.Work(world, world.Facts, runner, []));
        Assert.Same(world.Seats[0].Hand, world.Cards[answer].Area);
        Assert.All(several.Cards.Where(card => card != answer), card => Assert.Same(world.Seats[0].Deck, world.Cards[card].Area));
        Assert.True(world.Random.Generator.WordsConsumed > words);
    }

    [Rule("rr:search.3")]
    [Fact]
    public void ASearchOfTheTopCardsFindsOnlyAmongThemAndShufflesTheWholeDeck()
    {
        // rr:search.3: "If any portion of a deck is searched ... shuffle that entire deck."
        // ruling:b216c9af67e04d26 says the same of a search of a deck's top cards.
        var (drawer, drawn) = Dealt("{\"draw\":{\"player\":\"you\",\"count\":3}}");
        var held = drawn.Seats[0].Hand.Cards.Select(card => card.ObjectId).ToHashSet();
        Assert.Null(Initiate(drawer, drawn));
        var top = drawn.Seats[0].Hand.Cards.Select(card => card.ObjectId).Where(card => !held.Contains(card)).ToList();
        var (runner, world) = Dealt(Search("\"in\":\"yourDeck\",\"top\":3,\"for\":{}"));
        var deck = world.Seats[0].Deck;
        var beneath = deck.Cards.Select(card => card.ObjectId).Where(card => !top.Contains(card)).ToList();

        var asked = Initiate(runner, world);

        Assert.NotNull(asked);
        Assert.Equal(top.Order(), asked.Affordances.Select(affordance => affordance.AnchorId).Order());
        Sequence.Answer(world, world.Facts, runner, asked, Take(asked, top[0]), []);
        Assert.Null(Sequence.Work(world, world.Facts, runner, []));
        Assert.Same(world.Seats[0].Hand, world.Cards[top[0]].Area);
        Assert.NotEqual(beneath, deck.Cards.Select(card => card.ObjectId).Where(card => !top.Contains(card)));
    }

    [Rule("rr:search.1")]
    [Fact]
    public void TheQuestionHoldsNoCardSoAnAnswerTheSearchNoLongerFindsIsRefused()
    {
        // rr:search.1 lets the player choose "among those options", the cards the search finds.
        // What it finds is read again for the prompt and for the answer; that it is, is ours.
        var several = Titled(copies => copies > 2);
        var (runner, world) = Dealt(Search("\"in\":\"yourDeck\",\"for\":{\"title\":" + Json(several.Title) + "}"));
        var asked = Initiate(runner, world)!;
        int gone = several.Cards[0];
        World.MoveToTop(world.Cards[gone], world.AreaOf(DeckType.RemovedArea));
        int other = world.Seats[0].Deck.Cards.First(card => !several.Cards.Contains(card.ObjectId)).ObjectId;
        string digest = world.Digest().Canonical();

        var again = Sequence.Work(world, world.Facts, runner, []);

        Assert.NotNull(again);
        Assert.Equal(several.Cards.Skip(1).Order(), again.Affordances.Select(affordance => affordance.AnchorId).Order());
        Assert.Throws<ArgumentException>(() => Sequence.Answer(world, world.Facts, runner, asked, Take(asked, gone), []));
        // The resolver holds every answer to the question it describes now, whoever hands it one.
        foreach (int unfound in new[] { gone, other })
            Assert.Throws<ArgumentException>(() => runner.Chose(world, world.Agenda.Current!.Value, Decision.Take(unfound)));
        Assert.Equal(digest, world.Digest().Canonical());
    }

    [Rule("rr:search.3")]
    [Rule("rr:shuffle.2")]
    [Fact]
    public void ADeckSearchedTwiceIsShuffledOnceAfterEveryStepOfTheAbility()
    {
        // rr:shuffle.2: "Any time a deck is searched by a game step or card ability, that deck is
        // shuffled after the game step or card ability completes its resolution." The draw that
        // follows the searches is part of the ability, so it takes the card the deal left on top.
        var first = Titled(copies => copies == 1);
        var second = Titled(copies => copies == 1, except: first.Title);
        string searches = Search("\"in\":\"yourDeck\",\"for\":{\"title\":" + Json(first.Title) + "}") + ","
            + Search("\"in\":\"yourDeck\",\"for\":{\"title\":" + Json(second.Title) + "}");
        var (runner, world) = Dealt("{\"seq\":[" + searches + ",{\"draw\":{\"player\":\"you\",\"count\":1}}]}");
        var (_, twin) = Dealt("{\"draw\":{\"player\":\"you\",\"count\":1}}");
        var twinDeck = twin.Seats[0].Deck;
        World.MoveToTop(twin.Cards[first.Cards[0]], twin.Seats[0].Hand);
        World.MoveToTop(twin.Cards[second.Cards[0]], twin.Seats[0].Hand);
        int top = twinDeck.Cards[^1].ObjectId;
        World.MoveToTop(twin.Cards[top], twin.Seats[0].Hand);
        twin.Shuffle(twinDeck);

        Assert.Null(Initiate(runner, world));

        Assert.Same(world.Seats[0].Hand, world.Cards[top].Area);
        Assert.Equal(twinDeck.Cards.Select(card => card.ObjectId), world.Seats[0].Deck.Cards.Select(card => card.ObjectId));
        Assert.Equal(twin.Random.Generator.WordsConsumed, world.Random.Generator.WordsConsumed);
    }

    [Rule("rr:search.3")]
    [Fact]
    public void TheShuffleFollowsTheAbilitiesOfTheCardTheSearchReveals()
    {
        // rr:search.3 shuffles "upon completion of that ... card ability". The revealed card's
        // When Revealed resolves inside the ability that revealed it (rr:reveal.step.4), so it
        // meets the deck unshuffled; that the shuffle waits for it is ours.
        var world = Hero("01001a");
        var source = world.CreateCard("01190", world.AreaOf(DeckType.RevealingArea));
        var deck = world.AreaOf(DeckType.EncounterDeck);
        foreach (string face in new[] { "01121", "01098", "01121", "01098" }) world.CreateCard(face, deck);
        var found = world.CreateCard("01188", deck);
        foreach (string face in new[] { "01121", "01098", "01121" }) world.CreateCard(face, deck);
        var top = world.CreateCard("01098", deck);
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
        {"cards":[
          {"card":"01190","abilities":[{
            "trigger":{"event":"WhenCardRevealed","timing":"WhenRevealed","subject":"this"},
            "effect":{"search":{"in":"encounterDeck","for":{"title":"Caught Off Guard"},"then":{"reveal":"chosen"}}}
          }]},
          {"card":"01188","abilities":[{
            "trigger":{"event":"WhenCardRevealed","timing":"WhenRevealed","subject":"this"},
            "effect":{"moveCard":{"card":{"topOf":"encounterDeck"},"to":"removedFromGame"}}
          }]}
        ]}
        """));
        long words = world.Random.Generator.WordsConsumed;

        runner.ExecuteReveal(world, source, 0);

        Assert.Equal(DeckType.RevealingArea, found.Area.Type);
        Assert.Equal(words, world.Random.Generator.WordsConsumed);
        Sequence.Finish(world, world.Facts, runner, []);
        Assert.Equal(DeckType.RemovedArea, top.Area.Type);
        Assert.True(world.Random.Generator.WordsConsumed > words);
        Assert.Empty(world.Agenda.Outstanding);
    }

    [Fact]
    public void TheSameDealAndAnswerGiveTheSameDigestAndTheSameWordsDrawn()
    {
        var several = Titled(copies => copies > 1);
        string effect = Search("\"in\":\"yourDeck\",\"for\":{\"title\":" + Json(several.Title) + "}");
        var outcomes = new List<(string Digest, long Words)>();
        for (int run = 0; run < 2; run++)
        {
            var (runner, world) = Dealt(effect);
            var asked = Initiate(runner, world)!;
            Sequence.Answer(world, world.Facts, runner, asked, Take(asked, several.Cards[0]), []);
            Assert.Null(Sequence.Work(world, world.Facts, runner, []));
            outcomes.Add((world.Digest().Canonical(), world.Random.Generator.WordsConsumed));
        }

        Assert.Equal(outcomes[0], outcomes[1]);
    }

    [Fact]
    public void ASearchIsOfferedByWhetherItsAreasHoldACardAndNeverByWhatTheyHold()
    {
        // ruling:3bdad6b3608ce352: a search may be initiated with no card to find, while there is
        // a card to search. rr:initiating-abilities.step.2 refuses one with nothing to search.
        Assert.True(Offered(Search("\"in\":\"yourDeck\",\"for\":{\"title\":\"Nobody\"}"), "spent"));
        Assert.True(Offered(Search("\"in\":[\"yourDeck\",\"yourDiscardPile\"],\"for\":{\"title\":\"Nobody\"}"), "dealt"));
        Assert.False(Offered(Search("\"in\":\"yourDiscardPile\",\"for\":{}"), "dealt"));
        // The discard pile is empty until the step before the search fills it.
        Assert.True(Offered("{\"seq\":[{\"discard\":{\"topOf\":\"yourDeck\"}}," + Search("\"in\":\"yourDiscardPile\",\"for\":{}") + "]}", "dealt"));
    }

    [Rule("rr:search")]
    [Theory]
    [InlineData("{\"search\":{\"in\":\"yourDiscardPile\",\"top\":2,\"for\":{},\"then\":THEN}}", "top")]
    [InlineData("{\"search\":{\"in\":[\"yourDeck\",\"yourDiscardPile\"],\"top\":2,\"for\":{},\"then\":THEN}}", "top")]
    [InlineData("{\"search\":{\"in\":\"yourDeck\",\"top\":0,\"for\":{},\"then\":THEN}}", "top")]
    [InlineData("{\"search\":{\"in\":\"yourDeck\",\"for\":{\"in\":\"yourHand\"},\"then\":THEN}}", "for")]
    [InlineData("{\"search\":{\"in\":\"yourDeck\",\"for\":{\"controller\":\"you\"},\"then\":THEN}}", "for")]
    [InlineData("{\"search\":{\"in\":\"yourDeck\",\"for\":{},\"take\":\"each\",\"then\":THEN}}", "take")]
    [InlineData("{\"search\":{\"in\":\"yourDeck\",\"for\":{},\"rest\":\"discard\",\"then\":THEN}}", "rest")]
    [InlineData("{\"search\":{\"in\":\"yourDeck\",\"for\":{}}}", "then")]
    [InlineData("{\"search\":{\"in\":\"yourDeck\",\"for\":{},\"then\":{\"chooseCard\":{\"from\":{\"select\":{}},\"effect\":{\"exhaust\":\"chosen\"}}}}}", "choice")]
    [InlineData("{\"search\":{\"in\":\"yourDeck\",\"for\":{},\"then\":{\"seq\":[THEN,{\"search\":{\"in\":\"yourDiscardPile\",\"for\":{},\"then\":THEN}}]}}}", "search")]
    [InlineData("{\"seq\":[{\"search\":{\"in\":\"yourDeck\",\"for\":{},\"then\":THEN}},{\"shuffle\":\"yourDeck\"}]}", "rr:search.3")]
    [InlineData("{\"find\":{\"in\":\"yourDeck\",\"for\":{},\"then\":THEN}}", "find")]
    public void TheLoaderRefusesASearchItCannotResolve(string effect, string names)
    {
        var failure = Assert.Throws<AbilityException>(() => SoundnessBook.Program(effect.Replace("THEN", ToHand, StringComparison.Ordinal)));

        Assert.Contains(names, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACostIsNeverASearch()
    {
        // A cost is paid before the ability resolves, and a search is part of resolving it; the
        // cost words are their own list, and that search is not among them is ours.
        Assert.Throws<AbilityException>(() => AbilityLowering.Book(AbilityCatalog.Parse(
            "{\"cards\":[{\"card\":\"" + SoundnessBook.Mover + "\",\"abilities\":[{"
            + "\"trigger\":{\"event\":\"WhenActionTriggered\",\"timing\":\"Action\",\"subject\":\"this\"},"
            + "\"cost\":" + Search("\"in\":\"yourDeck\",\"for\":{}") + ","
            + "\"effect\":{\"draw\":{\"player\":\"you\",\"count\":1}}}]}]}")));
    }

    private static string Search(string body) => "{\"search\":{" + body + ",\"then\":" + ToHand + "}}";

    private static string Json(string text) => JsonSerializer.Serialize(text);

    private static Decision Take(Prompt asked, int card) =>
        Decision.Take(asked.Affordances.Single(affordance => affordance.AnchorId == card).Id);

    private static bool Offered(string effect, string scene)
    {
        var runner = new AbilityRunner(SoundnessBook.Program(effect));
        var dealt = SoundnessScenes.Deal(scene, runner);
        int mover = dealt.Find(new SceneCard(SoundnessBook.Mover)).ObjectId;
        return runner.Actions(dealt.World, 0).Any(item => item.Card == mover);
    }

    // Deals the scene with the effect as the mover's Action; every deal of the scene is the same.
    private static (AbilityRunner Runner, World World) Dealt(string effect)
    {
        var runner = new AbilityRunner(SoundnessBook.Program(effect));
        return (runner, SoundnessScenes.Deal("dealt", runner).World);
    }

    // Initiates the mover's Action and resolves it as far as its first question, if it asks one.
    private static Prompt? Initiate(AbilityRunner runner, World world)
    {
        var offer = Assert.Single(runner.Actions(world, 0), item => world.Cards[item.Card].FaceId == SoundnessBook.Mover);
        runner.ExecuteAction(world, new PlayerAction(offer, [], []));
        return Sequence.Work(world, world.Facts, runner, []);
    }

    // A title of the dealt deck by how many copies the deck holds, and those copies; every deal of the scene is the same.
    private static (string Title, List<int> Cards) Titled(Func<int, bool> copies, string? except = null)
    {
        var world = SoundnessScenes.Deal("dealt", new AbilityRunner(SoundnessBook.Program("{\"draw\":{\"player\":\"you\",\"count\":1}}"))).World;
        var group = world.Seats[0].Deck.Cards.GroupBy(card => world.Facts.Title(card.FaceId), StringComparer.Ordinal)
            .OrderBy(titled => titled.Key, StringComparer.Ordinal)
            .First(titled => copies(titled.Count()) && titled.Key != except);
        return (group.Key, [.. group.Select(card => card.ObjectId)]);
    }
}

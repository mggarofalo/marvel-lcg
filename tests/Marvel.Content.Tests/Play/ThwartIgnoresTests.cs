using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>A thwart whose own effect says what it ignores: judged, scheduled and resolved against one set.</summary>
/// <remarks>
/// Synthetic rows on Helicarrier (01092) and Avengers Mansion (01091), so each shape is held
/// apart from the two shipped cards that use it (04008 Cable Arrow, 15012 Crisis Averted).
/// 01108 is a side scheme with a crisis icon; 16119 is a minion with patrol.
/// </remarks>
public sealed class ThwartIgnoresTests : TargetReferenceTestBase
{
    private const string Source = "01092";
    private const string Other = "01091";
    private const string CrisisScheme = "01108";
    private const string PatrolMinion = "16119";

    private static string Ignoring(string names) => names.Length == 0 ? ""
        : "{\"grant\":{\"ignores\":[" + string.Join(",", names.Split('+').Select(name => $"\"{name}\"")) + "],\"during\":\"thwart\"}},";

    private static string Thwart(string leading, string body = "{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}}") =>
        "{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"seq\":[" + leading + body
        + ",{\"placeCounters\":{\"card\":\"this\",\"counter\":\"done\",\"count\":1}}]}}}";

    private static AbilityRunner Book(params string[] rows) =>
        new(AbilityCatalog.Parse("{\"cards\":[" + string.Join(",", rows) + "]}"));

    private static string Action(string card, string effect, string? cost = null) =>
        "{\"card\":\"" + card + "\",\"abilities\":[{\"trigger\":{\"event\":\"WhenActionTriggered\",\"timing\":\"Action\",\"subject\":\"this\"},"
        + (cost is null ? "" : "\"cost\":" + cost + ",") + "\"effect\":" + effect + "}]}";

    private static (Game Game, World World, Card Source, Card Main) Table(AbilityRunner runner, bool crisis, bool patrol, Action<World>? more = null)
    {
        Card? source = null;
        var (game, world) = Playing(board =>
        {
            source = InPlay(board, Source, DeckType.SupportsArea);
            board.TheCardIn(DeckType.MainSchemesArea)!.PlaceTokens("k_threat", 3);
            if (crisis) board.CreateCard(CrisisScheme, board.AreaOf(DeckType.SideSchemesArea)).PlaceTokens("k_threat", 1);
            if (patrol) board.CreateCard(PatrolMinion, board.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
            more?.Invoke(board);
        }, runner);
        return (game, world, source!, world.TheCardIn(DeckType.MainSchemesArea)!);
    }

    private static bool Offered(Game game, Card card) =>
        game.Pending!.Affordances.Any(option => option.Verb == Game.ActionVerb && option.AnchorId == card.ObjectId);

    [Rule("rr:ignore")]
    [Rule("rr:crisis-icon.1")]
    [Rule("rr:patrol.1")]
    [Rule("rr:initiating-abilities.step.2")]
    [Theory]
    [InlineData("", false, false, true)]
    [InlineData("", true, false, false)]
    [InlineData("", false, true, false)]
    [InlineData("crisis", true, false, true)]
    [InlineData("crisis", false, true, false)]
    [InlineData("crisis", true, true, false)]
    [InlineData("patrol", false, true, true)]
    [InlineData("patrol", true, false, false)]
    [InlineData("patrol", true, true, false)]
    [InlineData("crisis+patrol", true, true, true)]
    [InlineData("crisis+patrol", false, false, true)]
    public void AThwartIsOfferedAndRemovesThreatExactlyWhenItIgnoresEverythingBindingItsTarget(
        string ignores, bool crisis, bool patrol, bool legal)
    {
        // rr:ignore: "An ability that ignores some ability, icon, or cost treats that ability,
        // icon, or cost as not being in effect or present while that ability is resolving."
        // rr:initiating-abilities.step.2: "If the card or ability does not have at least one
        // valid target, it cannot be played or initiated."
        var (game, _, source, main) = Table(Book(Action(Source, Thwart(Ignoring(ignores)))), crisis, patrol);
        Assert.Equal(legal, Offered(game, source));
        if (!legal) return;
        ResolveAction(game, source);
        Assert.Equal(2, main.Tokens.GetValueOrDefault("k_threat"));
        Assert.Equal(1, source.Tokens.GetValueOrDefault("c_done"));
    }

    [Rule("rr:ignore")]
    [Rule("rr:crisis-icon.1")]
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AConditionalIgnoreHoldsExactlyWhenItsTestDoes(bool holds)
    {
        // "If <condition>, this thwart ignores the crisis icon": without the condition the
        // crisis icon binds the thwart's only target, so the ability cannot be initiated.
        string test = holds ? "{\"exists\":{\"select\":{\"kind\":\"villain\"}}}" : "{\"exists\":{\"select\":{\"kind\":\"minion\"}}}";
        string leading = "{\"if\":{\"test\":" + test + ",\"then\":" + Ignoring("crisis").TrimEnd(',') + "}},";
        var (game, _, source, main) = Table(Book(Action(Source, Thwart(leading))), crisis: true, patrol: false);
        Assert.Equal(holds, Offered(game, source));
        if (!holds) return;
        ResolveAction(game, source);
        Assert.Equal(2, main.Tokens.GetValueOrDefault("k_threat"));
    }

    [Rule("rr:ignore")]
    [Rule("rr:you-your")]
    [Theory]
    [InlineData("Spider-Man", true)]
    [InlineData("Angel", false)]
    public void IfYouAreANamedHeroReadsTheHeroTheResolvingPlayerControls(string title, bool holds)
    {
        // rr:you-your: "if the word 'you' can be resolved as referring to the player's identity,
        // it must be resolved as such." So "If you are <hero>" is the existence of a hero with
        // that title that the resolving player controls. Spider-Man is the player's identity
        // here, so his name holds and another hero's does not.
        string test = "{\"exists\":{\"select\":{\"kind\":\"hero\",\"title\":\"" + title + "\",\"controller\":\"you\"}}}";
        string leading = "{\"if\":{\"test\":" + test + ",\"then\":" + Ignoring("crisis+patrol").TrimEnd(',') + "}},";
        var (game, world, source, main) = Table(Book(Action(Source, Thwart(leading))), crisis: true, patrol: true,
            board => board.Seats[0].IdentityCard.TurnTo("01001a"));
        Assert.Equal("Spider-Man", world.Facts.Title(world.Seats[0].IdentityCard.FaceId));
        Assert.Equal(holds, Offered(game, source));
        if (!holds) return;
        ResolveAction(game, source);
        Assert.Equal(2, main.Tokens.GetValueOrDefault("k_threat"));
    }

    [Rule("rr:ignore")]
    [Rule("rr:thwart.2")]
    [Rule("rr:crisis-icon.1")]
    [Fact]
    public void EveryRemovalTheThwartsEffectMakesIgnoresWhatTheThwartIgnores()
    {
        // The labelled ability is the thwart, so "while that ability is resolving" covers each
        // of its removals and not only the first.
        string twice = "{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}},{\"removeThreat\":{\"scheme\":\"chosen\",\"amount\":1}}";
        var (game, _, source, main) = Table(Book(Action(Source, Thwart(Ignoring("crisis"), twice))), crisis: true, patrol: false);
        ResolveAction(game, source);
        Assert.Equal(1, main.Tokens.GetValueOrDefault("k_threat"));
    }

    [Rule("rr:ignore")]
    [Rule("rr:crisis-icon.1")]
    [Rule("rr:patrol.1")]
    [Fact]
    public void WhatAThwartIgnoresEndsWithThatThwart()
    {
        // "...while that ability is resolving": the same player's next thwart is bound again.
        var runner = Book(Action(Source, Thwart(Ignoring("crisis+patrol"))), Action(Other, Thwart("")));
        Card? plain = null;
        var (game, world, source, main) = Table(runner, crisis: true, patrol: true,
            board => plain = InPlay(board, Other, DeckType.SupportsArea));
        Assert.False(Offered(game, plain!));
        ResolveAction(game, source);
        Assert.Equal(2, main.Tokens.GetValueOrDefault("k_threat"));
        Assert.False(Offered(game, plain!));
        Assert.DoesNotContain(BasicPowers.Thwartable(world, world.Facts, 0), scheme => scheme.ObjectId == main.ObjectId);
        Assert.DoesNotContain(world.Effects.Registered, effect => effect.Activity is not null);
    }

    [Rule("rr:ignore")]
    [Rule("rr:crisis-icon.1")]
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnotherAbilityInTheThwartsWindowIgnoresNothing(bool crisis)
    {
        // Only "that ability" ignores. A Response to the thwart is another ability: under a crisis
        // icon its own thwart of the main scheme has no valid target, though the thwart it
        // answers ignored the icon. Without the icon the same Response is offered, so the window
        // is one it can act in.
        string response = "{\"card\":\"" + Other + "\",\"abilities\":[{\"trigger\":{\"event\":\"WhenThwartEnds\",\"timing\":\"Response\"},"
            + "\"effect\":" + Thwart("") + "}]}";
        var runner = Book(Action(Source, Thwart(Ignoring("crisis"))), response);
        Card? responder = null;
        var (game, _, source, main) = Table(runner, crisis, patrol: false,
            board => responder = InPlay(board, Other, DeckType.SupportsArea));
        ResolveAction(game, source);
        bool offered = game.Pending!.Affordances.Any(option => option.AnchorId == responder!.ObjectId);
        Assert.Equal(!crisis, offered);
        Assert.Equal(1, source.Tokens.GetValueOrDefault("c_done"));
        Assert.Equal(2, main.Tokens.GetValueOrDefault("k_threat"));
    }

    [Rule("rr:target.3.3")]
    [Rule("rr:initiating-abilities.step.2")]
    [Rule("rr:crisis-icon.1")]
    [Fact]
    public void AThwartWhoseConditionPaymentMadeFalseIsStillMadeAndIgnoresNothing()
    {
        // rr:target.3.3: "The cost of an ability or game function is not considered when
        // determining if that ability or game function can affect a target." The target is
        // judged while the source is in play and the thwart ignores the icon. Paying discards the
        // source, so the thwart scheduled afterwards ignores nothing: it is made, and the crisis
        // icon stops its removal.
        string leading = "{\"if\":{\"test\":{\"exists\":{\"select\":{\"title\":\"Helicarrier\"}}},\"then\":" + Ignoring("crisis").TrimEnd(',') + "}},";
        string effect = "{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"seq\":[" + leading
            + "{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}},{\"draw\":{\"player\":\"you\",\"count\":1}}]}}}";
        var (game, world, source, main) = Table(Book(Action(Source, effect, cost: "{\"discard\":\"this\"}")), crisis: true, patrol: false);
        int held = world.Seats[0].Hand.Cards.Count;
        ResolveAction(game, source);
        Assert.Equal(DeckType.DiscardPile, source.Area.Type);
        Assert.Equal(3, main.Tokens.GetValueOrDefault("k_threat"));
        Assert.Equal(held + 1, world.Seats[0].Hand.Cards.Count);
    }

    [Rule("rr:ignore")]
    [Rule("rr:crisis-icon.1")]
    [Fact]
    public void WhatTheThwartHoldsIsNotReadAgainWhileItResolves()
    {
        // The test holds when the thwart is scheduled, and the thwart's own effect then makes it
        // false before removing threat. The thwart ignores what it held when it was scheduled;
        // reading the test once is our choice.
        string leading = "{\"if\":{\"test\":{\"exists\":{\"select\":{\"title\":\"Helicarrier\"}}},\"then\":" + Ignoring("crisis").TrimEnd(',') + "}},";
        string effect = "{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"seq\":[" + leading
            + "{\"discard\":\"this\"},{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}}]}}}";
        var (game, _, source, main) = Table(Book(Action(Source, effect)), crisis: true, patrol: false);
        ResolveAction(game, source);
        Assert.Equal(DeckType.DiscardPile, source.Area.Type);
        Assert.Equal(2, main.Tokens.GetValueOrDefault("k_threat"));
    }

    [Rule("rr:ignore")]
    [Fact]
    public void TheOfferSaysWhatTheThwartIgnores()
    {
        // The wording is ours: the player is told what the thwart ignores, and under what test.
        var program = AbilityLowering.Book(AbilityCatalog.Parse("{\"cards\":[" + Action(Source, Thwart(Ignoring("crisis+patrol"))) + ","
            + Action(Other, Thwart("{\"if\":{\"test\":{\"atLeast\":{\"value\":{\"measure\":{\"of\":\"paid\",\"resource\":\"mental\"}},\"count\":1}},\"then\":" + Ignoring("crisis").TrimEnd(',') + "}},")) + "]}"));
        string bare = AbilityFramePhrases.Power((AbilityEffect.Power)program.Abilities.Single(ability => ability.Card == Source).Effect);
        string conditional = AbilityFramePhrases.Power((AbilityEffect.Power)program.Abilities.Single(ability => ability.Card == Other).Effect);
        Assert.Contains(", ignoring crisis and patrol", bare, StringComparison.Ordinal);
        Assert.Contains(", ignoring crisis if ", conditional, StringComparison.Ordinal);
    }
}

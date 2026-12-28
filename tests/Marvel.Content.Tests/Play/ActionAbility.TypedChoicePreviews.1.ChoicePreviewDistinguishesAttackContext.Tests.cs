using Marvel.Cards.Dsl;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Xunit;

namespace Marvel.Content.Tests.Play;
public sealed class ActionAbilityTypedChoicePreviewsChoicePreviewDistinguishesAttackContextTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ChoicePreviewDistinguishesAttackContextFromOrdinaryDamage(bool attack)
    {
        const string damage = """{"dealDamage":{"cards":"chosen","amount":2}}""";
        string effect = attack ? $$$$$$"""{"attack":{"target":"chosen","effect":{{{{{{damage}}}}}}}}""" : damage;
        var runner = Runner(AuthoredCards.AuntMay, "Action", $$$$$$"""
            {"chooseCard":{"from":"theVillain","effect":{{{{{{effect}}}}}}}}
            """);
        Card? source = null;
        var(_, world) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            Statuses.Give(board, board.Seats[0].IdentityCard, Statuses.Stunned);
        }, hero: true, abilities: runner);
        var prompt = Assert.IsType<Prompt>(runner.PreviewChoice(world, source!, 0, 0, null, false));
        var choice = Assert.Single(prompt.Affordances);
        Assert.Equal(attack, choice.Description!.Contains("Stunned cancels this attack; no damage will be dealt", StringComparison.Ordinal));
        Assert.Equal(!attack, choice.Description.Contains("HP", StringComparison.Ordinal));
        Assert.True(Statuses.Has(world, world.Seats[0].IdentityCard, Statuses.Stunned));
        Assert.Equal(0, world.TheCardIn(DeckType.VillainArea)!.Damage);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ChoicePreviewKeepsItsCompiledOverkillGrant(bool overkill)
    {
        // The engine's preview and execution share the compiled keyword,
        // independently of subsequent changes to the supplied syntax map.
        static string Attack(bool gains) => "{\"target\":\"chosen\",\"effect\":{\"seq\":["
            + (gains ? "{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}}," : string.Empty)
            + "{\"dealDamage\":{\"cards\":\"chosen\",\"amount\":5}}]}}";
        var(runner, fields) = MutableNumericRunner("attack", Attack(overkill), false, "minionsEngagedWithYou");
        Card? source = null;
        Card? minion = null;
        var(game, world) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            minion = board.CreateCard(AuthoredCards.Shocker, board.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        }, hero: true, abilities: runner);
        var action = Assert.Single(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
        long excess = 5 - Damage.Health(world, world.Facts, minion!);
        Assert.True(excess > 0);
        fields["effect"] = MutableNumericRunner("attack", Attack(!overkill), false, "minionsEngagedWithYou").Fields["effect"];
        game.Resolve(Decision.Take(action.Id));
        var choice = Assert.Single(game.Pending!.Affordances);
        Assert.Equal(minion!.ObjectId, choice.Id);
        Assert.Equal(overkill, choice.Description!.Contains($"Overkill carries {excess} excess damage", StringComparison.Ordinal));
        game.Resolve(Decision.Take(choice.Id));
        Assert.Equal(DeckType.EncounterDiscardPile, minion.Area.Type);
        Assert.Equal(overkill ? excess : 0, world.TheCardIn(DeckType.VillainArea)!.Damage);
        Assert.Equal(Question.TurnOption, game.Pending!.Asking);
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [InlineData("leading")]
    [InlineData("later")]
    [InlineData("empty-leading")]
    [InlineData("then")]
    [InlineData("else")]
    public void ChoicePreviewDescribesOnlyTheCurrentlyKnowableDamage(string structure)
    {
        // Preview scope is an engine choice. It follows the active branch,
        // but does not predict damage after an earlier state-changing effect.
        const string damage = """{"dealDamage":{"cards":"chosen","amount":2}}""";
        const string draw = """{"draw":{"player":"you","count":1}}""";
        const string test = """{"inForm":{"player":"you","form":"hero"}}""";
        string effect = structure switch
        {
            "leading" => $$$$$$"""{"seq":[{{{{{{damage}}}}}},{{{{{{draw}}}}}}]}""",
            "later" => $$$$$$"""{"seq":[{{{{{{draw}}}}}},{{{{{{damage}}}}}}]}""",
            "empty-leading" => $$$$$$"""{"seq":[{"seq":[]},{{{{{{damage}}}}}}]}""",
            "then" => $$$$$$"""{"if":{"test":{{{{{{test}}}}}},"then":{{{{{{damage}}}}}},"else":{{{{{{draw}}}}}}}}""",
            "else" => $$$$$$"""{"if":{"test":{"not":{{{{{{test}}}}}}},"then":{{{{{{draw}}}}}},"else":{{{{{{damage}}}}}}}}""",
            _ => $$$$$$"""{"if":{"test":{"not":{{{{{{test}}}}}}},"then":{{{{{{damage}}}}}}}}""",
        };
        var runner = Runner(AuthoredCards.AuntMay, "Action", $$$$$$"""
            {"chooseCard":{"from":"theVillain","effect":{{{{{{effect}}}}}}}}
            """);
        Card? source = null;
        var(_, world) = Playing(board => source = InPlay(board, AuthoredCards.AuntMay), hero: true, abilities: runner);
        // Preview follows the reachable branch without predicting later state changes.
        var prompt = Assert.IsType<Prompt>(runner.PreviewChoice(world, source!, 0, 0, null, false));
        var choice = Assert.Single(prompt.Affordances);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        string title = world.Facts.Title(villain.FaceId);
        long health = Damage.Health(world, world.Facts, villain);
        string quantity = structure == "leading"
            ? "Current damage: 2 before prevention/replacement. Later effects may change it. " : "";
        Assert.Equal(structure is "leading" or "then" or "else"
            ? $"{title} · {quantity}{health}/{health} → {health - 2}/{health} HP" : title, choice.Description);
        Assert.Equal(0, villain.Damage);
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnUntakenConditionalDoesNotOfferAnUnaffectedCardAsAChoice(bool nested)
    {
        string effect = """{"if":{"test":{"inForm":{"player":"you","form":"alter-ego"}},"then":{"dealDamage":{"cards":"chosen","amount":2}}}}""";
        if (nested) effect = """{"if":{"test":{"inForm":{"player":"you","form":"hero"}},"then":EFFECT}}""".Replace("EFFECT", effect, StringComparison.Ordinal);
        var runner = Runner(AuthoredCards.AuntMay, "Action",
            """{"chooseCard":{"from":"theVillain","effect":EFFECT}}""".Replace("EFFECT", effect, StringComparison.Ordinal));
        Card? source = null;
        var (_, world) = Playing(board => source = InPlay(board, AuthoredCards.AuntMay),
            hero: true, abilities: runner);
        Assert.DoesNotContain(runner.Actions(world, 0), action => action.Card == source!.ObjectId);
        Assert.Throws<RulesNotImplementedException>(() => runner.PreviewChoice(world, source!, 0, 0, null, false));
    }

}

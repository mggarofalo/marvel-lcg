using Marvel.Cards.Dsl;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Xunit;

namespace Marvel.Content.Tests.Play;
public sealed class ActionAbilityTypedSelectorConsumersAreaChangingEffectsRefuseAnUnstableSearchTests
{
    [Theory]
    [InlineData("discard")]
    [InlineData("moveDamage")]
    [InlineData("removeThreat")]
    [InlineData("putIntoPlay")]
    public void AnEffectThatChangesASearchedAreaLeavesTheSearchInitiable(string operation)
    {
        // rr:search: what the searched area holds is read when the search resolves, after the
        // steps before it, so a step that changes the area is no reason to refuse the offer.
        var(effect, face, area) = AreaChangeCase(operation);
        var runner = Runner(AuthoredCards.AuntMay, "Action", $$$$$$"""
            {"seq":[{{{{{{effect}}}}}},
              {"search":{"in":"encounterDiscardPile","for":{"kind":["minion","sideScheme"]},"then":{"moveCard":{"card":"chosen","to":"removedFromGame"}}}}]}
            """, cost: """{"exhaust":"this"}""");
        Card? source = null;
        Card? affected = null;
        World? world = null;
        var(game, _) = Playing(board =>
        {
            world = board;
            (source, affected) = PrepareAreaChange(board, operation, face, area);
        }, hero: true, abilities: runner);
        Assert.Contains(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
        Assert.True(source!.Ready);
        Assert.Equal(area, affected!.Area.Type);
        AssertAreaChangePreserved(operation, affected, world!);
    }

    [Theory]
    [InlineData("attack", false)]
    [InlineData("attack", true)]
    [InlineData("thwart", false)]
    [InlineData("thwart", true)]
    public void PowerEligibilityAndSchedulingUseTheCompiledTarget(string operation, bool choice)
    {
        var(target, body, cards) = PowerCase(operation, choice);
        string arguments = "{\"target\":" + target + ",\"effect\":" + body + "}";
        var(runner, fields) = MutableNumericRunner(operation, arguments, false, cards: cards);
        fields["target"] = new AbilityValue.Map(new Dictionary<string, AbilityValue> { ["inForm"] = new AbilityValue.Map(new Dictionary<string, AbilityValue> { ["player"] = new AbilityValue.Word("you"), ["form"] = new AbilityValue.Word("alter-ego") }) });
        Card? source = null;
        Card? minion = null;
        var(game, world) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            minion = board.CreateCard("01103", board.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
            board.TheCardIn(DeckType.MainSchemesArea)!.PlaceTokens("k_threat", 3);
        }, hero: true, abilities: runner);
        var main = world.TheCardIn(DeckType.MainSchemesArea)!;
        long threat = main.Tokens["k_threat"];
        var action = Assert.Single(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
        game.Resolve(Decision.Take(action.Id));
        ResolvePowerChoice(game, operation, choice, minion!, main);
        AssertPowerOutcome(operation, threat, minion!, main);
        Assert.Equal(0, world.TheCardIn(DeckType.VillainArea)!.Damage);
        Assert.Equal(0, world.Seats[0].IdentityCard.Damage);
        Assert.False(source!.Ready);
        Assert.Equal(Question.TurnOption, game.Pending!.Asking);
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AutomaticThwartTargetingKeepsItsCompiledPermission(bool automatic)
    {
        string marker = automatic ? ",\"automaticTarget\":1" : string.Empty;
        var(runner, fields) = MutableEffectRunner("thwart", $$$$$$"""
            {"target":"theMainScheme"{{{{{{marker}}}}}},
             "effect":{"heal":{"card":"you","amount":1}}}
            """, false);
        if (automatic)
            fields.Remove("automaticTarget");
        else
            fields["automaticTarget"] = new AbilityValue.Number(1);
        Card? source = null;
        var(game, world) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            board.Seats[0].IdentityCard.TakeDamage(2);
            board.CreateCard("01108", board.AreaOf(DeckType.SideSchemesArea)).PlaceTokens("k_threat", 2);
            board.TheCardIn(DeckType.MainSchemesArea)!.PlaceTokens("k_threat", 3);
        }, hero: true, abilities: runner);
        Assert.True(MainScheme.Crisis(world, world.Facts));
        if (!automatic)
        {
            Assert.DoesNotContain(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
            Assert.True(source!.Ready);
            Assert.Equal(2, world.Seats[0].IdentityCard.Damage);
            return;
        }

        var action = Assert.Single(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
        game.Resolve(Decision.Take(action.Id));
        Assert.Equal(1, world.Seats[0].IdentityCard.Damage);
        Assert.True(MainScheme.Crisis(world, world.Facts));
        Assert.False(source!.Ready);
        Assert.Equal(Question.TurnOption, game.Pending!.Asking);
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GroupThwartSchedulingKeepsItsCompiledSchemeSet(bool choice)
    {
        var(runner, fields) = MutableNumericRunner("thwartSchemes", """
            {"schemes":{"select": {"kind": "sideScheme"}},"power":{"thwart":{
              "target":"chosen","effect":{"removeThreat":{"scheme":{"query":"powerTargets"},"amount":1}}}}}
            """, false, cards: choice ? "sideSchemes" : null);
        fields["schemes"] = new AbilityValue.Map(new Dictionary<string, AbilityValue> { ["query"] = new AbilityValue.Word("mainScheme"), });
        Card? source = null;
        Card? side = null;
        var(game, world) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            side = board.CreateCard("01127", board.AreaOf(DeckType.SideSchemesArea));
            side.PlaceTokens("k_threat", 3);
            board.TheCardIn(DeckType.MainSchemesArea)!.PlaceTokens("k_threat", 4);
        }, hero: true, abilities: runner);
        var main = world.TheCardIn(DeckType.MainSchemesArea)!;
        long threat = main.Tokens["k_threat"];
        var action = Assert.Single(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
        game.Resolve(Decision.Take(action.Id));
        if (choice)
        {
            Assert.Equal(Question.Element, game.Pending!.Asking);
            Assert.Equal([side!.ObjectId], game.Pending.Affordances.Select(option => option.Id));
            game.Resolve(Decision.Take(side.ObjectId));
        }

        Assert.Equal(2, side!.Tokens["k_threat"]);
        Assert.Equal(threat, main.Tokens["k_threat"]);
        Assert.False(source!.Ready);
        Assert.Equal(Question.TurnOption, game.Pending!.Asking);
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [InlineData("areas", false)]
    [InlineData("areas", true)]
    [InlineData("face", false)]
    [InlineData("face", true)]
    public void SearchEligibilityChecksItsCompiledAreasAndFace(string changed, bool ambiguous)
    {
        var(runner, fields) = MutableEffectRunner("search", """{"in":"encounterDiscardPile","for":{"title":"Shocker"},"then":{"reveal":"chosen"}}""", false);
        var(world, source) = FixedCountBoard(runner);
        var discard = world.AreaOf(DeckType.EncounterDiscardPile);
        var first = world.CreateCard("01103", discard);
        if (ambiguous)
            world.CreateCard("01103", discard);
        var other = world.CreateCard("01102", discard);
        var original = discard.Cards.ToArray();
        if (changed == "areas")
            fields["in"] = new AbilityValue.List([]);
        else
            fields["for"] = new AbilityValue.Map(new Dictionary<string, AbilityValue> { ["title"] = new AbilityValue.Word("Sandman") });
        var action = Assert.Single(runner.Actions(world, 0), ability => ability.Card == source.ObjectId);
        Assert.True(source.Ready);
        Assert.Equal(original, discard.Cards);
        runner.ExecuteAction(world, new PlayerAction(action, [], []));
        if (ambiguous)
        {
            // rr:search.1: the two copies found are the player's choice, and neither has moved.
            var asked = Sequence.Work(world, world.Facts, runner, []);
            Assert.NotNull(asked);
            Assert.Equal(original.Where(card => card.FaceId == "01103").Select(card => card.ObjectId), asked.Affordances.Select(option => option.AnchorId));
            Assert.Equal(original, discard.Cards);
            return;
        }

        Assert.Equal([other], discard.Cards);
        Assert.Equal(DeckType.RevealingArea, first.Area.Type);
        Assert.Equal(first.ObjectId, Assert.Single(world.Agenda.Outstanding, step => step.What == Steps.RevealEncounterCard).Subject);
        Assert.False(source.Ready);
        Assert.Equal(0, world.Random.Generator.WordsConsumed);
    }
}

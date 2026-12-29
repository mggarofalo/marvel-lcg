using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>A card that ignores guard, patrol or crisis in everything it performs, and in nothing another card does.</summary>
public sealed class PerformerIgnoresTests
{
    // Printed 32030a Shadowcat: "While you are in Phased mass form, Shadowcat ignores the guard
    // and patrol keywords, and any crisis icons in play." The grant is carried here by the
    // Spider-Man identity the fixture deals; the same row on an ally says it of the ally.
    private const string Hero = "01001a";
    private const string Ally = "04012";
    private const string GuardMinion = "01101";
    private const string PatrolMinion = "16119";
    private const string CrisisScheme = "01108";

    private const string Granted = """{"grant":{"card":"this","ignores":["guard","patrol","crisis"]}}""";
    private const string Remove = """{"trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},"effect":{"removeThreat":{"scheme":"theMainScheme","amount":1}}}""";

    private static AbilityRunner Runner(string effect, string holder = Hero) => new(AbilityCatalog.Parse($$$"""
        {"cards":[
          {"card":"{{{holder}}}","abilities":[{"trigger":{"timing":"Constant","subject":"this"},"effect":{{{effect}}}}]},
          {"card":"{{{(holder == Hero ? Ally : Hero)}}}","abilities":[{{{Remove}}}]}]}
        """));

    private static (Game Game, World World, Card Ally, Card Main) Board(AbilityRunner runner, string binder)
    {
        Card? ally = null;
        var (game, world) = Playing(board =>
        {
            ally = board.CreateCard(Ally, board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
            var main = board.TheCardIn(DeckType.MainSchemesArea)!;
            main.PlaceTokens("k_threat", 5 - main.Tokens.GetValueOrDefault("k_threat"));
            if (binder == Ignorable.Crisis) board.CreateCard(CrisisScheme, board.AreaOf(DeckType.SideSchemesArea)).PlaceTokens("k_threat", 2);
            else board.CreateCard(binder == Ignorable.Guard ? GuardMinion : PatrolMinion,
                board.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        }, hero: true, abilities: runner);
        return (game, world, ally!, world.TheCardIn(DeckType.MainSchemesArea)!);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Rule("rr:guard.1")]
    [Rule("rr:ignore")]
    public void TheCardAttacksTheVillainPastAGuardMinionAndAnotherCharacterDoesNot(bool granted)
    {
        // rr:guard.1: "The engaged player cannot attack any villain." rr:ignore: what is ignored
        // is treated "as not being in effect or present". rr:you-your.15: an ally's attacks
        // "are not considered to be performed by that player's identity".
        var (_, world, ally, _) = Board(Runner(granted ? Granted : """{"grant":{"card":"this","keyword":"attack","amount":0}}"""), Ignorable.Guard);
        var hero = world.Seats[0].IdentityCard;
        var villain = world.TheCardIn(DeckType.VillainArea)!;

        Assert.Equal(granted, BasicPowers.Attackable(world, world.Facts, 0, hero).Contains(villain));
        Assert.DoesNotContain(villain, BasicPowers.Attackable(world, world.Facts, 0, ally));
        Assert.DoesNotContain(villain, BasicPowers.Attackable(world, world.Facts, 0));
    }

    [Theory]
    [InlineData(Ignorable.Patrol)]
    [InlineData(Ignorable.Crisis)]
    [Rule("rr:patrol.1")]
    [Rule("rr:crisis-icon.1")]
    public void TheCardThwartsTheMainSchemeAndAnotherCharacterDoesNot(string binder)
    {
        // rr:patrol.1: "The engaged player cannot thwart the main scheme." rr:crisis-icon.1:
        // "Player cards cannot remove threat from the main scheme."
        var runner = Runner(Granted);
        var (_, world, ally, main) = Board(runner, binder);
        var hero = world.Seats[0].IdentityCard;
        long thwart = StateFields.Modified(world, hero, "thwart", world.Facts, world.Players);

        Assert.Contains(main, BasicPowers.Thwartable(world, world.Facts, 0, hero));
        Assert.DoesNotContain(main, BasicPowers.Thwartable(world, world.Facts, 0, ally));
        Assert.Throws<RulesNotImplementedException>(() =>
            BasicPowers.AllyPower(world, world.Facts, ally, main, BasicPowers.ThwartVerb, []));

        BasicPowers.BasicThwart(world, world.Facts, 0, main, []);
        Sequence.Finish(world, world.Facts, runner, []);

        Assert.Equal(5 - thwart, main.Tokens["k_threat"]);
    }

    [Theory]
    [InlineData(Hero, true)]
    [InlineData(Ally, false)]
    [Rule("rr:crisis-icon.1")]
    public void ARemovalThatIsNoThwartIsJudgedByWhoPerformsIt(string holder, bool identityIgnores)
    {
        // ruling:c68f4ff13afbdcf9: "For something to circumvent a crisis icon, it either has to
        // explicitly state so (like Shadowcat) or it has to be an ability that isn't an extension
        // of the identity". The grant is on one card and the unlabelled removal on the other.
        var runner = Runner(Granted, holder);
        var (game, world, ally, main) = Board(runner, Ignorable.Crisis);
        var hero = world.Seats[0].IdentityCard;
        var remover = holder == Hero ? ally : hero;

        // The card that removes is not the card that ignores: the icon binds it.
        Assert.DoesNotContain(game.Pending!.Affordances, option => option.AnchorId == remover.ObjectId && option.Verb == Game.ActionVerb);
        Assert.Equal(identityIgnores, BasicPowers.Thwartable(world, world.Facts, 0, hero).Contains(main));
        Assert.Equal(!identityIgnores, BasicPowers.Thwartable(world, world.Facts, 0, ally).Contains(main));
    }

    [Fact]
    [Rule("rr:crisis-icon.1")]
    public void ARemovalThatIsNoThwartByTheCardThatIgnoresReachesTheMainScheme()
    {
        var runner = new AbilityRunner(AbilityCatalog.Parse($$$"""
            {"cards":[{"card":"{{{Hero}}}","abilities":[
              {"trigger":{"timing":"Constant","subject":"this"},"effect":{{{Granted}}}},{{{Remove}}}]}]}
            """));
        var (game, world, _, main) = Board(runner, Ignorable.Crisis);
        var hero = world.Seats[0].IdentityCard;

        var action = Assert.Single(game.Pending!.Affordances, option => option.AnchorId == hero.ObjectId && option.Verb == Game.ActionVerb);
        game.Resolve(Decision.Take(action.Id));

        Assert.Equal(4, main.Tokens["k_threat"]);
    }

    [Fact]
    [Rule("rr:ignore")]
    public void TheGrantHoldsOnlyWhileItsTestDoes()
    {
        // "While you are in Phased mass form": the constant applies while its condition holds.
        var runner = Runner("""{"if":{"test":{"inForm":{"player":"you","form":"alter-ego"}},"then":{{GRANT}}}}""".Replace("{{GRANT}}", Granted, StringComparison.Ordinal));
        var (_, world, _, main) = Board(runner, Ignorable.Patrol);
        var hero = world.Seats[0].IdentityCard;

        Assert.Empty(Ignorable.By(world, hero));
        Assert.DoesNotContain(main, BasicPowers.Thwartable(world, world.Facts, 0, hero));
    }

    [Theory]
    [InlineData("""{"grant":{"card":"this","ignores":["stalwart"]}}""", "is not something a card can ignore")]
    [InlineData("""{"grant":{"card":"this","ignores":[]}}""", "expected at least one thing to ignore")]
    [InlineData("""{"grant":{"card":"this","ignores":["guard","guard"]}}""", "the same thing is ignored twice")]
    [InlineData("""{"grant":{"card":"this","ignores":["guard"],"keyword":"attack"}}""", "and nothing else")]
    [InlineData("""{"grant":{"ignores":["guard"]}}""", "is granted to one card")]
    [InlineData("""{"grant":{"card":"this","ignores":["guard"],"during":"attack"}}""", "'ignores' and 'during' and nothing else")]
    public void AGrantNoJudgeCouldReadIsRefusedWhenTheBookLoads(string effect, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => Runner(effect));

        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WhatACardIgnoresIsAConstantAndNoStateField()
    {
        var failure = Assert.Throws<AbilityException>(() => new AbilityRunner(AbilityCatalog.Parse($$$"""
            {"cards":[{"card":"{{{Hero}}}","abilities":[{"trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},"effect":{{{Granted}}}}]}]}
            """)));
        Assert.Contains("a grant with no duration belongs to a constant ability", failure.Message, StringComparison.Ordinal);

        var (_, world, _, _) = Board(Runner(Granted), Ignorable.Patrol);
        Assert.True(Ignorable.By(world, world.Seats[0].IdentityCard).SetEquals(Ignorable.ByCard));
        Assert.DoesNotContain("ignores", world.Digest().Canonical(), StringComparison.Ordinal);
    }
}

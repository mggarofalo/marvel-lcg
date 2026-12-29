using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>A constant that adds to the consequential damage an ally takes for a class of its attacks.</summary>
public sealed class ClassConsequentialDamageTests
{
    // 04012 Black Knight carries the ability under test; his printed text is not used.
    private const string Holder = "04012";

    private const string Villain = """{"grant":{"keyword":"attack_consequential_damage","amount":1,"during":{"attack":{"actor":"this","target":{"kind":"villain"}}}}}""";

    private static AbilityRunner Runner(string effect) => new(AbilityCatalog.Parse(
        $$$"""{"cards":[{"card":"{{{Holder}}}","abilities":[{"trigger":{"timing":"Constant","subject":"this"},"effect":{{{effect}}}}]}]}"""));

    private static (Game Game, World World, Card Ally, Card Villain, Card Minion, long Printed) Board(string effect)
    {
        var runner = Runner(effect);
        Card? ally = null, minion = null;
        var (game, world) = Playing(board =>
        {
            ally = board.CreateCard(Holder, board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
            minion = board.CreateCard("01103", board.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        }, hero: true, abilities: runner);
        return (game, world, ally!, world.TheCardIn(DeckType.VillainArea)!, minion!,
            world.Facts.ConsequentialDamage(ally!.FaceId, "ATK"));
    }

    [Theory]
    [InlineData(true, true, 1)]
    [InlineData(true, false, 1)]
    [InlineData(false, true, 0)]
    [InlineData(false, false, 0)]
    [Rule("rr:consequential-damage.1")]
    public void TheAllyTakesMoreAfterAnAttackInTheClassAndNoOther(bool villain, bool basic, int added)
    {
        // "Consequential damage is dealt to an ally after resolving abilities that are
        // triggered by the ally attacking or thwarting." "+1 consequential damage after he
        // attacks the villain" is about each such attack, basic or not, and no attack on a minion.
        var (_, world, ally, enemy, minion, printed) = Board(Villain);
        var target = villain ? enemy : minion;

        BasicPowerResolution.Consequential(world, world.Facts,
            new ConsequentialDamageFacts(ally, Attacked: true, ByAttack: true, basic, target), []);

        Assert.Equal(printed + added, ally.Damage);
        // The ally's own field is untouched: the amount belongs to the class, never to every attack.
        Assert.Equal(0, StateFields.Modified(world, ally, ConsequentialDamageAmount.AfterAttack, world.Facts, world.Players));
    }

    [Fact]
    [Rule("rr:consequential-damage.1")]
    public void ABasicAttackOnTheVillainDealsTheAddedDamageAtItsOwnStep()
    {
        var runner = Runner(Villain);
        var (_, world) = Playing(_ => { }, hero: true, abilities: runner);
        var ally = InPlay(world, Holder);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        long printed = world.Facts.ConsequentialDamage(ally.FaceId, "ATK");

        BasicPowers.AllyPower(world, world.Facts, ally, villain, BasicPowers.AttackVerb, []);
        Agendas.Finish(world, world.Facts, runner);

        Assert.Equal(printed + 1, ally.Damage);
    }

    [Fact]
    [Rule("rr:assault.2")]
    public void AThwartIsNoAttackEvenWhenMadeWithAttack()
    {
        // ruling:e4ca350534760edd: "the +1 consequential damage only applies when the ally
        // attacks, not thwarts", of an ally thwarting a scheme with assault.
        var (_, world, ally, villain, _, printed) = Board(Villain);

        BasicPowerResolution.Consequential(world, world.Facts,
            new ConsequentialDamageFacts(ally, Attacked: false, ByAttack: true, Basic: true, villain), []);

        Assert.Equal(printed, ally.Damage);
    }

    [Fact]
    public void AnotherAllyIsOutsideTheClass()
    {
        var (_, world, _, villain, _, _) = Board(Villain);
        var other = InPlay(world, "01002");
        long printed = world.Facts.ConsequentialDamage(other.FaceId, "ATK");

        BasicPowerResolution.Consequential(world, world.Facts,
            new ConsequentialDamageFacts(other, Attacked: true, ByAttack: true, Basic: true, villain), []);

        Assert.Equal(printed, other.Damage);
    }

    [Fact]
    [Rule("rr:consequential-damage.1")]
    public void TheClassIsInForceOnlyWhileItsCardIsInPlay()
    {
        // The constant is on another card and speaks of an ally's attacks; once that card
        // has left play no attack is in its class.
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[{"card":"04002","abilities":[{"trigger":{"timing":"Constant","subject":"this"},
             "effect":{"grant":{"keyword":"attack_consequential_damage","amount":2,
              "during":{"attack":{"actor":{"select":{"kind":"ally","controller":"you"}},"source":"basicPower"}}}}}]}]}
            """));
        var (_, world) = Playing(_ => { }, hero: true, abilities: runner);
        var holder = InPlay(world, "04002");
        var ally = InPlay(world, Holder);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        long printed = world.Facts.ConsequentialDamage(ally.FaceId, "ATK");
        var basic = new ConsequentialDamageFacts(ally, Attacked: true, ByAttack: true, Basic: true, villain);

        Assert.Equal(printed + 2, ConsequentialDamageAmount.Of(world, world.Facts, basic));
        // A labelled attack made while a basic attack is open is judged as what it is.
        Assert.Equal(printed, ConsequentialDamageAmount.Of(world, world.Facts, basic with { Basic = false }));
        Discard.Card(world, holder, "test", []);

        Assert.Equal(printed, ConsequentialDamageAmount.Of(world, world.Facts, basic));
    }

    [Fact]
    public void AnAttackWithNoRecordedTargetRaisesWhereTheClassStatesOne()
    {
        var (_, world, ally, _, _, _) = Board(Villain);

        Assert.Throws<RulesNotImplementedException>(() => BasicPowerResolution.Consequential(
            world, world.Facts, ally, byAttack: true, BasicPowers.AttackVerb, []));
    }

    [Fact]
    [Rule("rr:consequential-damage.1")]
    public void TheOfferSaysTheAmountForEachEnemyWhereTheyDiffer()
    {
        var (game, world, ally, villain, minion, printed) = Board(Villain);
        Affordance power = Assert.Single(game.Pending!.Affordances,
            option => option.AnchorId == ally.ObjectId && option.Verb == BasicPowers.AttackVerb);

        Assert.Equal(2, power.Targets!.Legal.Count);
        string first = power.Targets.Legal[0] == villain.ObjectId ? $"{printed + 1}" : $"{printed}";
        Assert.Contains($"{first} consequential damage to this ally after resolving (before later effects), ", power.Description);
        Assert.Contains(power.Targets.Legal[0] == villain.ObjectId
            ? $"{printed} against {world.Facts.Title(minion.FaceId)}"
            : $"{printed + 1} against {world.Facts.Title(villain.FaceId)}", power.Description);
    }

    [Theory]
    [InlineData("""{"grant":{"keyword":"thwart_consequential_damage","amount":1,"during":{"attack":{"actor":"this"}}}}""", "expected 'attack_consequential_damage'")]
    [InlineData("""{"grant":{"keyword":"attack","amount":1,"during":{"attack":{"actor":"this"}}}}""", "is not a statistic of this class of activities")]
    [InlineData("""{"grant":{"keyword":"attack_consequential_damage","amount":{"count":{"select":{"kind":"ally"}}},"during":{"attack":{"actor":"this"}}}}""", "a written number")]
    [InlineData("""{"grant":{"card":"this","keyword":"attack_consequential_damage","amount":1,"during":{"attack":{"actor":"this"}}}}""", "names no card")]
    [InlineData("""{"grant":{"keyword":"piercing","during":{"attack":{"actor":"this","target":{"kind":"villain"}}}}}""", "a keyword for a class of attacks stated by its target is not implemented")]
    public void ARowTheStepCannotReadIsRefusedWhenTheBookLoads(string effect, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => Runner(effect));

        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    private const string WithAvenger = """{"grant":{"keyword":"attack_consequential_damage","amount":1,"during":{"attack":{"actor":"this","source":{"trait":"AVENGER"}}}}}""";

    [Theory]
    [InlineData("AVENGER", 1)]
    [InlineData("ARROW", 0)]
    [Rule("rr:consequential-damage.1")]
    public void AClassStatedByTheCardAnAttackIsMadeWithIsJudgedAgainstTheLabelledAbilitysCard(string trait, int added)
    {
        // "Consequential damage is dealt to an ally after resolving abilities that are triggered
        // by the ally attacking". A labelled attack is made with the card its ability is on;
        // rr:attack-player-ability-type.1: a basic power is made with none, so it meets no criteria.
        var (_, world, ally, villain, _, printed) = Board(WithAvenger.Replace("AVENGER", trait, StringComparison.Ordinal));
        var labelled = new ConsequentialDamageFacts(ally, Attacked: true, ByAttack: true, Basic: false, villain, Source: ally);

        Assert.Equal(printed + added, ConsequentialDamageAmount.Of(world, world.Facts, labelled));
        Assert.Equal(printed, ConsequentialDamageAmount.Of(world, world.Facts, labelled with { Basic = true, Source = null }));
        Assert.Throws<RulesNotImplementedException>(() =>
            ConsequentialDamageAmount.Of(world, world.Facts, labelled with { Source = null }));
    }

    [Fact]
    [Rule("rr:consequential-damage.1")]
    public void ALabelledAttacksConsequentialStepDealsWhatItsCardsClassAdds()
    {
        var runner = new AbilityRunner(AbilityCatalog.Parse($$$"""
            {"cards":[{"card":"{{{Holder}}}","abilities":[
              {"trigger":{"timing":"Constant","subject":"this"},"effect":{{{WithAvenger}}}},
              {"trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
               "effect":{"attack":{"target":"theVillain","effect":{"dealDamage":{"cards":"theVillain","amount":1} } } } }]}]}
            """));
        Card? ally = null;
        var (game, world) = Playing(board =>
            ally = board.CreateCard(Holder, board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0)),
            hero: true, abilities: runner);
        long printed = world.Facts.ConsequentialDamage(ally!.FaceId, "ATK");
        Affordance action = Assert.Single(game.Pending!.Affordances,
            option => option.AnchorId == ally.ObjectId && option.Verb == Game.ActionVerb);

        game.Resolve(new Decision(action.Id, []));
        while (game.Pending is { } prompt && prompt.Affordances.All(option => option.Verb != Game.ActionVerb && option.Verb != BasicPowers.AttackVerb))
            game.Resolve(new Decision(prompt.Affordances[0].Id, []));

        Assert.Equal(1, world.TheCardIn(DeckType.VillainArea)!.Damage);
        Assert.Equal(printed + 1, ally.Damage);
    }

    [Fact]
    public void AClassOfThwartsAddsAfterAThwart()
    {
        var (_, world, ally, _, _, _) = Board(
            """{"grant":{"keyword":"thwart_consequential_damage","amount":2,"during":{"thwart":{"actor":"this","source":"basicPower"}}}}""");
        var scheme = world.TheCardIn(DeckType.MainSchemesArea)!;
        long printed = world.Facts.ConsequentialDamage(ally.FaceId, "THW");

        long basic = ConsequentialDamageAmount.Of(world, world.Facts, new(ally, Attacked: false, ByAttack: false, Basic: true, scheme));
        long labelled = ConsequentialDamageAmount.Of(world, world.Facts, new(ally, Attacked: false, ByAttack: false, Basic: false, scheme));

        Assert.Equal((printed + 2, printed), (basic, labelled));
    }
}

using Marvel.Content.Tests.Cards;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class ScopedAttackKeywordTests
{
    private const string Book = """
        {"cards":[
          {"card":"04012","abilities":[{"trigger":{"timing":"Constant","subject":"this"},"effect":{"grant":{"keyword":"piercing","during":{"attack":{"actor":"this","source":"basicPower"}}}}}]},
          {"card":"04020","abilities":[{"trigger":{"timing":"Constant","subject":"this"},"effect":{"grant":{"keyword":"ranged","during":{"attack":{"actor":"this","source":"basicPower"}}}}}]},
          {"card":"04002","abilities":[{"trigger":{"timing":"Constant","subject":"this"},"effect":{"grant":{"keyword":"ranged","during":{"attack":{"actor":"you","source":{"trait":"ARROW"}}}}}}]}
        ]}
        """;

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 0)]
    [Rule("rr:piercing.1")]
    public void BlackKnightPiercesOnlyWithHisBasicAttack(bool basic, int damage)
    {
        // "Before this attack deals damage ... discard each tough status card."
        var runner = AuthoredCards.Runner();
        var (_, world) = Playing(_ => { }, abilities: runner);
        var ally = InPlay(world, "04012");
        var target = world.TheCardIn(DeckType.VillainArea)!;
        Statuses.Give(world, target, Statuses.Tough);
        Assert.False(Keywords.Has(world, ally, Keywords.Piercing, world.Facts));
        if (basic)
        {
            Assert.Contains("Piercing", Damage.PreviewBasicAttack(world, world.Facts, ally, target, 2));
            BasicPowers.AllyPower(world, world.Facts, ally, target, BasicPowers.AttackVerb, []);
            Agendas.Finish(world, world.Facts, runner);
        }
        else
        {
            Assert.Contains("Tough prevents", Damage.PreviewAttack(world, world.Facts, ally, ally, target, 2));
            DamageAttacks.Attack(world, world.Facts, ally, target, 2, "test", "Attack", []);
        }
        Assert.Equal(damage, target.Damage);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    [Rule("rr:ranged.1")]
    public void WarMachineIgnoresRetaliateOnlyOnBasicAttack(bool basic, int damage)
    {
        // "This attack ignores the retaliate keyword."
        var runner = AuthoredCards.Runner();
        var (_, world) = Playing(_ => { }, abilities: runner);
        var ally = InPlay(world, "04020");
        var target = world.TheCardIn(DeckType.VillainArea)!;
        world.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect, "retaliate", 2, Affects: target.ObjectId));
        Assert.False(Keywords.Has(world, ally, Keywords.Ranged, world.Facts));
        if (basic)
        {
            Assert.Contains("Ranged ignores", Damage.PreviewBasicAttack(world, world.Facts, ally, target, 2));
            BasicPowers.AllyPower(world, world.Facts, ally, target, BasicPowers.AttackVerb, []);
            Agendas.Finish(world, world.Facts, runner);
        }
        else DamageAttacks.Attack(world, world.Facts, ally, target, 2, "test", "Attack", []);
        Assert.Equal(damage, ally.Damage);
    }

    [Theory]
    [InlineData("04009", true)]
    [InlineData("01005", false)]
    public void BowRangedFollowsArrowSourceAndEndsWhenBowLeaves(string face, bool ranged)
    {
        var runner = AuthoredCards.Runner();
        var (_, world) = Playing(_ => { }, abilities: runner);
        var hero = world.Seats[0].IdentityCard;
        var bow = InPlay(world, "04002");
        var source = world.CreateCard(face, world.Seats[0].Hand);
        var target = world.TheCardIn(DeckType.VillainArea)!;
        world.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect, "retaliate", 1, Affects: target.ObjectId));
        Assert.Equal(ranged, AttackKeywords.Has(world, hero, source, Keywords.Ranged));
        Assert.False(AttackKeywords.Has(world, hero, hero, Keywords.Ranged, basic: true));
        Assert.Equal(ranged, Damage.PreviewAttack(world, world.Facts, hero, source, target, 1).Contains("Ranged ignores"));
        DamageAttacks.Attack(world, world.Facts, hero, source, target, 1, "test", "Attack", []);
        Assert.Equal(ranged ? 0 : 1, hero.Damage);
        Discard.Card(world, bow, "test", []);
        Assert.False(AttackKeywords.Has(world, hero, source, Keywords.Ranged));
    }

    [Fact]
    [Rule("rr:piercing.1")]
    public void VibraniumPiercingBelongsToTheAttackItMakes()
    {
        // "Before this attack deals damage to a character, discard each tough status card from
        // that character." The attack has the keyword; the hero making it never does.
        var runner = AuthoredCards.Runner();
        var (_, world) = Playing(_ => { }, hero: true, abilities: runner);
        var hero = world.Seats[0].IdentityCard;
        InPlay(world, "04002");
        var arrow = world.CreateCard("04009", world.Seats[0].Hand);
        var energy = world.CreateCard("01088", world.Seats[0].Hand);
        var target = world.TheCardIn(DeckType.VillainArea)!;
        Statuses.Give(world, target, Statuses.Tough);
        var action = Assert.Single(runner.Actions(world, 0), offered => offered.Card == arrow.ObjectId);
        runner.ExecuteAction(world, new PlayerAction(action, [energy.ObjectId], []));
        var choice = Sequence.Work(world, world.Facts, runner, [])!;
        Assert.Contains("Piercing discards Tough", Assert.Single(choice.Affordances, option => option.Id == target.ObjectId).Description);
        Sequence.Answer(world, world.Facts, runner, choice, Decision.Take(target.ObjectId), []);
        Assert.False(Keywords.Has(world, hero, Keywords.Piercing, world.Facts));
        Sequence.Finish(world, world.Facts, runner, []);
        Assert.Equal(6, target.Damage);
        Assert.False(Statuses.Has(world, target, Statuses.Tough));
        Assert.False(Keywords.Has(world, hero, Keywords.Piercing, world.Facts));
        Assert.False(AttackKeywords.Has(world, hero, hero, Keywords.Piercing, basic: true));
    }

    [Theory]
    [InlineData("basicPower", "all")]
    [InlineData("piercing", "attack")]
    [InlineData("ARROW", "")]
    public void InvalidAttackRestrictionFailsAdmission(string from, string to)
    {
        Assert.Throws<AbilityException>(() => new AbilityRunner(AbilityCatalog.Parse(Book.Replace(from, to))));
    }

    [Fact]
    public void AttackRestrictionCannotBeSilentlyRunAsAnAction()
    {
        string book = Book.Replace("\"timing\":\"Constant\"", "\"timing\":\"Action\",\"event\":\"WhenActionTriggered\"");
        Assert.Throws<AbilityException>(() => new AbilityRunner(AbilityCatalog.Parse(book)));
    }
}

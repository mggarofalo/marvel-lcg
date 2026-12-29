using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;
using static Marvel.Content.Tests.Play.BasicAttackOverkillFixture;

namespace Marvel.Content.Tests.Play;

public sealed class BasicAttackOverkillTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [Rule("rr:overkill.1")]
    [Rule("rr:lasting-effects.1")]
    public void SettledPaymentGrantsOnlyThatAttackEvenAfterChoice(bool mixed, bool suspend)
    {
        // "If this attack defeats a minion, deal the damage beyond its hit points to the villain."
        // A lasting effect persists "for a specified duration": this synthetic bonus is for one attack.
        var runner = Runner(suspend);
        var (world, source, physical, other, minion) = Board(runner, mixed);
        var hero = world.Seats[0].IdentityCard;
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        BasicPowerInitiation.BasicAttack(world, world.Facts, 0, minion, []);
        Pay(world, runner, source, physical, other);
        if (suspend)
        {
            var choice = Sequence.Work(world, world.Facts, runner, [])!;
            Assert.Equal(0, villain.Damage);
            Sequence.Answer(world, world.Facts, runner, choice, Decision.Take(choice.Affordances[0].Id), []);
        }
        Sequence.Finish(world, world.Facts, runner, []);
        Assert.Equal(DeckType.EncounterDiscardPile, minion.Area.Type);
        Assert.Equal(mixed ? 0 : 9, villain.Damage);
        Assert.Equal(DeckType.DiscardPile, source.Area.Type);
        Assert.Equal(2, StateFields.Modified(world, hero, "attack", world.Facts, world.Players));
        Assert.False(AttackKeywords.Has(world, hero, hero, Keywords.Overkill, basic: true));
        var next = Minion(world);
        next.TakeDamage(2);
        hero.Refresh();
        BasicPowerInitiation.BasicAttack(world, world.Facts, 0, next, []);
        Sequence.Finish(world, world.Facts, runner, []);
        Assert.Equal(DeckType.EncounterDiscardPile, next.Area.Type);
        Assert.Equal(mixed ? 0 : 9, villain.Damage);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:overkill.1")]
    public void ToughPreventsDefeatAndThereforeAllSpill()
    {
        // "If this attack defeats a minion"; Tough prevents all damage from this attack.
        var runner = Runner();
        var (world, source, physical, other, minion) = Board(runner);
        Statuses.Give(world, minion, Statuses.Tough);
        BasicPowerInitiation.BasicAttack(world, world.Facts, 0, minion, []);
        Pay(world, runner, source, physical, other);
        Sequence.Finish(world, world.Facts, runner, []);
        Assert.Equal(DeckType.EngagedEnemiesArea, minion.Area.Type);
        Assert.Equal(0, minion.Damage);
        Assert.False(Statuses.Has(world, minion, Statuses.Tough));
        Assert.Equal(0, world.TheCardIn(DeckType.VillainArea)!.Damage);
    }

    [Fact]
    [Rule("rr:lasting-effects.1")]
    public void NestedCardAttackDoesNotInheritOuterBonusOrOverkill()
    {
        // The "specified duration" is the original attack, not a nested card attack.
        const string attack = """{"attack":{"target":{"titled":"Weapons Runner"},"effect":{"dealAttackDamage":{"cards":{"titled":"Weapons Runner"},"amount":4}}}}""";
        var runner = Runner(after: attack);
        var (world, source, physical, other, minion) = Board(runner);
        World.MoveToTop(minion, world.AreaOf(DeckType.EncounterDiscardPile));
        minion = world.CreateCard("01121", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        BasicPowerInitiation.BasicAttack(world, world.Facts, 0, villain, []);
        Pay(world, runner, source, physical, other);
        Sequence.Finish(world, world.Facts, runner, []);
        Assert.Equal(DeckType.EncounterDiscardPile, minion.Area.Type);
        Assert.Equal(12, villain.Damage);
    }

    [Theory]
    [InlineData("\"WhenBasicPowerInitiated\"", "Interrupt", "attack", true)]
    [InlineData("\"WhenBasicPowerInitiated\"", "Interrupt", "thwart", false)]
    [InlineData("\"WhenCharacterThwarts\",\"source\":\"basicPower\"", "Interrupt", "thwart", false)]
    [InlineData("\"WhenAttackInitiated\",\"source\":\"basicPower\"", "Interrupt", "attack", true)]
    [InlineData("\"WhenActionTriggered\"", "Action", null, false)]
    [Rule("rr:lasting-effects.6")]
    [Rule("rr:overkill.1")]
    public void AKeywordOnlyInstructionIsOfferedExactlyWhileAnAttackIsInProgress(string occurrence, string timing, string? power, bool offered)
    {
        // rr:lasting-effects.6: an effect lasting for a period "can only be initiated during
        // that time period". Synthetic row on a board that is not a played scenario.
        string trigger = timing == "Action" ? "\"subject\":\"this\"" : "\"player\":\"you\"";
        var text = """{"cards":[{"card":"01092","abilities":[{"trigger":{"event":EVENT,"timing":"TIMING",ROLE},"effect":{"grant":{"keyword":"overkill","during":"attack"}}}]}]}"""
            .Replace("EVENT", occurrence, StringComparison.Ordinal).Replace("TIMING", timing, StringComparison.Ordinal)
            .Replace("ROLE", trigger, StringComparison.Ordinal);
        var runner = new Marvel.Cards.Run.AbilityRunner(AbilityCatalog.Parse(text));
        var world = ScarletWitchBoards.Board();
        world.Abilities = runner;
        var bearer = ScarletWitchBoards.InPlay(world, "01092", DeckType.SupportsArea);
        var scheme = world.TheCardIn(DeckType.MainSchemesArea)!;
        scheme.PlaceTokens("k_threat", 6);
        if (power == "attack") BasicPowers.BasicAttack(world, world.Facts, 0, world.TheCardIn(DeckType.VillainArea)!, []);
        else if (power == "thwart") BasicPowers.BasicThwart(world, world.Facts, 0, scheme, []);
        bool seen = power is null && runner.Actions(world, 0).Any(action => action.Card == bearer.ObjectId);
        ScarletWitchBoards.Drive(world, runner, prompt =>
        {
            seen |= ScarletWitchBoards.OfferOn(prompt, bearer) is not null;
            return null;
        });

        Assert.Equal(offered, seen);
    }

    [Theory]
    [InlineData("{\"keyword\":\"overkill\"}")]
    [InlineData("\"overkill\"")]
    [InlineData("\"Overkill\"")]
    [InlineData("-1")]
    [InlineData("0")]
    [InlineData("true")]
    public void UnknownKeywordFormsAndNonpositiveAmountsAreRejected(string instruction)
    {
        var text = """{"cards":[{"card":"10003","abilities":[{"trigger":{"event":"WhenAttackInitiated","source":"basicPower","timing":"Interrupt","subject":"this"},"effect":{"boostBasicUse":BODY}}]}]}"""
            .Replace("BODY", instruction, StringComparison.Ordinal);
        Assert.Throws<AbilityException>(() => new Marvel.Cards.Run.AbilityRunner(AbilityCatalog.Parse(text)));
    }
}

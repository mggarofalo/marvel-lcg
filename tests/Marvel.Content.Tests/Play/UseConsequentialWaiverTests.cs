using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>An interrupt to an ally's use of a basic power adds the hero's matching power and waives that use's consequential damage.</summary>
public sealed class UseConsequentialWaiverTests
{
    // Printed 58020 Unified Strike: "Hero Interrupt: When an ally uses a basic power, exhaust your
    // hero → add your hero's matching power to that ally's power for this use. That ally does not
    // take consequential damage for this use."
    private const string Holder = "58020";

    private const string Both = """
        {"seq":[
          {"grant":{"card":"trigger.actor","keyword":"basicPower","amount":{"modified":{"card":"you","field":"basicPower"}},"during":"basicPower"}},
          {"grant":{"card":"trigger.actor","keyword":"takes_no_consequential_damage","during":"basicPower"}}]}
        """;

    private const string WaiverOnly = """{"grant":{"card":"trigger.actor","keyword":"takes_no_consequential_damage","during":"basicPower"}}""";

    private static AbilityRunner Runner(string effect, string trigger = """{"event":"WhenBasicPowerInitiated","timing":"Interrupt","actor":{"kind":"ally"},"form":"hero"}""") =>
        new(AbilityCatalog.Parse($$$"""
        {"cards":[{"card":"{{{Holder}}}","abilities":[{"trigger":{{{trigger}}},"cost":{"exhaust":"you"},"effect":{{{effect}}}}]}]}
        """));

    private static (World World, Card Ally, Card Source) Board(AbilityRunner runner, bool tough = false)
    {
        Card? ally = null, source = null;
        var (_, world) = Playing(board =>
        {
            source = board.CreateCard(Holder, board.Seats[0].Hand);
            ally = board.CreateCard("04012", board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
            if (tough) Statuses.Give(board, ally, Statuses.Tough);
            board.TheCardIn(DeckType.MainSchemesArea)!.PlaceTokens("k_threat", 10);
        }, hero: true, abilities: runner);
        return (world, ally!, source!);
    }

    private static void Use(World world, Card ally, bool thwart) => BasicPowers.AllyPower(world, world.Facts, ally,
        world.TheCardIn(thwart ? DeckType.MainSchemesArea : DeckType.VillainArea)!,
        thwart ? BasicPowers.ThwartVerb : BasicPowers.AttackVerb, []);

    private static long Stat(World world, Card card, bool thwart) =>
        StateFields.Modified(world, card, thwart ? "thwart" : "attack", world.Facts, world.Players);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Rule("rr:consequential-damage.1")]
    [Rule("rr:consequential-damage.2")]
    public void TheAllyAddsTheHeroesMatchingPowerAndTakesNoConsequentialDamageForThatUseOnly(bool thwart)
    {
        // rr:consequential-damage.1: "Consequential damage is dealt to an ally after resolving
        // abilities that are triggered by the ally attacking or thwarting." rr:consequential-damage.2
        // words a use with no such damage: "the ally does not take consequential damage (but still
        // exhausts)". ruling:5e2188b043634dba: the matching power added is the modified one.
        var runner = Runner(Both);
        var (world, ally, source) = Board(runner);
        var hero = world.Seats[0].IdentityCard;
        long own = Stat(world, ally, thwart), added = Stat(world, hero, thwart);
        long printed = world.Facts.ConsequentialDamage(ally.FaceId, thwart ? "THW" : "ATK");
        Assert.True(printed > 0 && added > 0);

        Use(world, ally, thwart);
        var prompt = Sequence.Work(world, world.Facts, runner, [])!;
        var offer = Assert.Single(prompt.Affordances);
        List<Marvel.Rules.Events.GameEvent> events = [];
        Sequence.Answer(world, world.Facts, runner, prompt, new(offer.Id, []), events);
        Sequence.Finish(world, world.Facts, runner, events);

        Assert.False(hero.Ready);
        Assert.False(ally.Ready);
        Assert.Equal(DeckType.DiscardPile, source.Area.Type);
        if (thwart) Assert.Equal(10 - own - added, world.TheCardIn(DeckType.MainSchemesArea)!.Tokens["k_threat"]);
        else Assert.Equal(own + added, world.TheCardIn(DeckType.VillainArea)!.Damage);
        Assert.Equal(0, ally.Damage);
        Assert.DoesNotContain(events, happened => happened.ToString()!.Contains("Consequential", StringComparison.Ordinal));

        // The next use is another use: its step is unmarked.
        ally.Refresh();
        Use(world, ally, thwart);
        Sequence.Finish(world, world.Facts, runner, []);

        Assert.Equal(printed, ally.Damage);
    }

    [Fact]
    public void NoDamageIsDealtSoAToughStatusCardIsKept()
    {
        // Ours: "does not take" is a step that deals nothing, not a prevention, so Tough
        // (rr:tough.2, "would take any amount of damage") has nothing to prevent.
        var runner = Runner(WaiverOnly);
        var (world, ally, _) = Board(runner, tough: true);

        Use(world, ally, thwart: false);
        var prompt = Sequence.Work(world, world.Facts, runner, [])!;
        Sequence.Answer(world, world.Facts, runner, prompt, new(Assert.Single(prompt.Affordances).Id, []), []);
        Sequence.Finish(world, world.Facts, runner, []);

        Assert.True(Statuses.Has(world, ally, Statuses.Tough));
        Assert.Equal(0, ally.Damage);
    }

    [Fact]
    [Rule("rr:consequential-damage")]
    public void AUseThatWouldDealNoConsequentialDamageIsNotOfferedTheMark()
    {
        // "it takes consequential damage equal to the number of consequential damage icons
        // beneath its ATK field": 01002 Black Cat prints none there, so the mark would change
        // nothing. ruling:5bbba476a198a90c: "The game state rule only applies to abilities".
        var runner = Runner(WaiverOnly);
        var (world, _, source) = Board(runner);
        var iconless = world.CreateCard("01002", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        Assert.Equal(0, world.Facts.ConsequentialDamage(iconless.FaceId, "ATK"));

        Use(world, iconless, thwart: false);
        var prompt = Sequence.Work(world, world.Facts, runner, []);

        Assert.DoesNotContain(prompt?.Affordances ?? [], offer => offer.AnchorId == source.ObjectId);
    }

    [Fact]
    [Rule("rr:consequential-damage.1")]
    public void AUseTheAbilityDoesNotAnswerDealsItsConsequentialDamage()
    {
        var runner = Runner(WaiverOnly);
        var (world, ally, source) = Board(runner);
        long printed = world.Facts.ConsequentialDamage(ally.FaceId, "ATK");

        Use(world, ally, thwart: false);
        var prompt = Sequence.Work(world, world.Facts, runner, [])!;
        Sequence.Answer(world, world.Facts, runner, prompt, new Decision(-1, []), []);
        Sequence.Finish(world, world.Facts, runner, []);

        Assert.Equal(DeckType.HandsArea, source.Area.Type);
        Assert.Equal(printed, ally.Damage);
    }

    [Fact]
    [Rule("rr:assault.2")]
    public void TheMarkAndTheStatisticSubstitutionOfOneThwartShareItsStep()
    {
        // The step of a thwart made with ATK is rewritten in place (rr:assault.2: the ally
        // "takes the consequential damage listed under its ATK instead of its THW"); the waiver
        // is written onto the same step and survives it.
        var runner = Runner(WaiverOnly);
        var (world, ally, _) = Board(runner);

        Use(world, ally, thwart: true);
        var prompt = Sequence.Work(world, world.Facts, runner, [])!;
        ThwartStatSubstitution.UseAttack(world, world.Agenda.Occurrence!);
        Sequence.Answer(world, world.Facts, runner, prompt, new(Assert.Single(prompt.Affordances).Id, []), []);
        Sequence.Finish(world, world.Facts, runner, []);

        Assert.Equal(0, ally.Damage);
    }

    [Theory]
    [InlineData("""{"grant":{"card":"trigger.actor","keyword":"takes_no_consequential_damage","during":"attack"}}""", "expected 'during' to be 'basicPower'")]
    [InlineData("""{"grant":{"card":"trigger.actor","keyword":"takes_no_consequential_damage","amount":1,"during":"basicPower"}}""", "has no amount")]
    [InlineData("""{"grantUntil":{"card":"trigger.actor","keyword":"takes_no_consequential_damage","until":"EndOfPhase"}}""", "expected 'during' to be 'basicPower'")]
    [InlineData("""{"dealDamage":{"cards":"theVillain","amount":{"modified":{"card":"trigger.actor","field":"takes_no_consequential_damage"}}}}""", "is not an engine-owned modifiable field")]
    public void TheWaiverIsRefusedAnywhereButAGrantForTheUse(string effect, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => Runner(effect));

        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(WaiverOnly)]
    [InlineData("""{"dealDamage":{"cards":"theVillain","amount":{"modified":{"card":"you","field":"basicPower"}}}}""")]
    public void WhatNamesTheUseIsRefusedWhereTheAbilityAnswersNone(string effect)
    {
        var failure = Assert.Throws<AbilityException>(() => Runner(effect,
            """{"event":"WhenActionTriggered","timing":"Action","subject":"this","form":"hero"}"""));

        Assert.Contains("the ability must answer a use of one", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheStepIsNotPartOfTheStateDigest()
    {
        // The mark lives on the queued step, and the name is no registered field of any card.
        var runner = Runner(WaiverOnly);
        var (world, ally, _) = Board(runner);
        Use(world, ally, thwart: false);
        var prompt = Sequence.Work(world, world.Facts, runner, [])!;
        string before = world.Digest().Canonical();

        ConsequentialDamageWaiver.Waive(world, world.Agenda.Occurrence!, ally);

        Assert.Equal(before, world.Digest().Canonical());
        Assert.DoesNotContain(ConsequentialDamageWaiver.Field, before, StringComparison.Ordinal);
        Assert.NotNull(prompt);
    }
}

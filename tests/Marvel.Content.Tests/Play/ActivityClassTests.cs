using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>What an attack or thwart is made with, as a trigger asks it and as a class of activities states it.</summary>
/// <remarks>Synthetic rows on a board that is not a played scenario.</remarks>
public sealed class ActivityClassTests
{
    private const string Constant = "\"trigger\":{\"timing\":\"Constant\",\"subject\":\"this\"}";
    private const string Bearer = "01092";

    private static AbilityRunner Load(string ability) =>
        new(AbilityCatalog.Parse("{\"cards\":[{\"card\":\"" + Bearer + "\",\"abilities\":[" + ability + "]}]}"));

    [Theory]
    [InlineData("\"WhenAttackInitiated\",\"source\":\"basicPower\"", "attack", true)]
    [InlineData("\"WhenAttackInitiated\",\"source\":\"basicPower\"", "labelled", false)]
    [InlineData("\"WhenAttackInitiated\",\"source\":\"basicPower\"", "thwart", false)]
    [InlineData("\"WhenAttackInitiated\"", "labelled", true)]
    [InlineData("\"WhenAttackInitiated\"", "attack", true)]
    [InlineData("\"WhenCharacterThwarts\",\"source\":\"basicPower\"", "thwart", true)]
    [InlineData("\"WhenCharacterThwarts\",\"source\":\"basicPower\"", "attack", false)]
    [InlineData("\"WhenBasicPowerInitiated\"", "attack", true)]
    [InlineData("\"WhenBasicPowerInitiated\"", "thwart", true)]
    [InlineData("\"WhenBasicPowerInitiated\"", "labelled", false)]
    [Rule("rr:attack-player-ability-type.1")]
    [Rule("rr:attack-player-ability-type.2")]
    [Rule("rr:thwart.1")]
    [Rule("rr:basic-power.1")]
    public void ATriggerAskingForTheBasicPowerAnswersABasicAttackOrThwartAndNoLabelledOne(string answered, string made, bool offered)
    {
        // rr:attack-player-ability-type.1: "A hero or ally can use their basic attack power to
        // attack an enemy." .2: "If a triggered ability is labeled as an attack ... resolving
        // that ability is considered to attack the specified target." rr:thwart.1: "A hero or
        // ally can use their basic thwart power to thwart a scheme." rr:basic-power.1 names both
        // as basic powers, so the use of one answers either.
        var runner = Load(
            "{\"trigger\":{\"event\":" + answered + ",\"timing\":\"Interrupt\",\"player\":\"you\"},"
            + "\"effect\":{\"heal\":{\"card\":\"you\",\"amount\":1}}},"
            + "{\"trigger\":{\"event\":\"WhenActionTriggered\",\"timing\":\"Action\",\"subject\":\"this\"},\"labels\":[\"attack\"],"
            + "\"effect\":{\"attack\":{\"target\":\"theVillain\",\"effect\":{\"dealDamage\":{\"cards\":\"theVillain\",\"amount\":1}}}}}");
        var world = ScarletWitchBoards.Board();
        world.Abilities = runner;
        var bearer = ScarletWitchBoards.InPlay(world, Bearer, DeckType.SupportsArea);
        var hero = world.Seats[0].IdentityCard;
        hero.TakeDamage(3);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var scheme = world.TheCardIn(DeckType.MainSchemesArea)!;
        scheme.PlaceTokens("k_threat", 6);
        if (made == "attack") BasicPowers.BasicAttack(world, world.Facts, 0, villain, []);
        else if (made == "thwart") BasicPowers.BasicThwart(world, world.Facts, 0, scheme, []);
        else runner.ExecuteAction(world, new PlayerAction(Assert.Single(runner.Actions(world, 0), action => action.Card == bearer.ObjectId), [], []));
        bool seen = false;
        ScarletWitchBoards.Drive(world, runner, prompt =>
        {
            seen |= prompt.When == TimingPriority.Interrupt && ScarletWitchBoards.OfferOn(prompt, bearer) is not null;
            return null;
        });

        Assert.Equal(offered, seen);
        // The attack or thwart was made either way, so a missing offer is the trigger's answer.
        Assert.True(made == "thwart" ? scheme.Tokens["k_threat"] < 6 : villain.Damage > 0);
    }

    [Theory]
    [InlineData("\"WhenAttackInitiated\",\"source\":\"labelled\"", "is not what an activity is made with")]
    [InlineData("\"WhenAttackInitiated\",\"source\":{\"trait\":\"ARROW\"}", "the occurrence holds no card it was made with")]
    [InlineData("\"WhenAttackEnds\",\"source\":\"basicPower\"", "is never a character using a basic power")]
    [InlineData("\"WhenEnemySchemes\",\"source\":\"basicPower\"", "is never a character using a basic power")]
    [InlineData("\"WhenActionTriggered\",\"source\":\"basicPower\"", "is never a character using a basic power")]
    public void ATriggerRefusesASourceItsOccurrenceCannotAnswer(string answered, string reason)
    {
        var refusal = Assert.Throws<AbilityException>(() => Load(
            "{\"trigger\":{\"event\":" + answered + ",\"timing\":\"Interrupt\",\"player\":\"you\"},\"effect\":{\"heal\":{\"card\":\"you\",\"amount\":1}}}"));
        Assert.Contains(reason, refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{\"keyword\":\"overkill\",\"during\":{\"attack\":{\"actor\":\"this\"},\"thwart\":{\"actor\":\"this\"}}}", "names one kind of activity")]
    [InlineData("{\"keyword\":\"overkill\",\"during\":{}}", "names one kind of activity")]
    [InlineData("{\"keyword\":\"overkill\",\"during\":{\"defense\":{\"actor\":\"this\"}}}", "is not an activity an effect lasts during")]
    [InlineData("{\"keyword\":\"overkill\",\"during\":{\"thwart\":{\"actor\":\"this\"}}}", "only a class of attacks gains a keyword")]
    [InlineData("{\"keyword\":\"overkill\",\"during\":{\"activation\":{\"actor\":\"this\"}}}", "only a class of attacks gains a keyword")]
    [InlineData("{\"ignores\":\"crisis\",\"during\":{\"thwart\":{\"actor\":\"this\"}}}", "what a class of activities ignores is not implemented")]
    [InlineData("{\"card\":\"this\",\"keyword\":\"attack\",\"amount\":1,\"during\":{\"attack\":{\"actor\":\"this\"}}}", "a statistic for a class is not implemented")]
    [InlineData("{\"keyword\":\"overkill\",\"amount\":1,\"during\":{\"attack\":{\"actor\":\"this\"}}}", "a statistic for a class is not implemented")]
    [InlineData("{\"trait\":\"AERIAL\",\"during\":{\"attack\":{\"actor\":\"this\"}}}", "a statistic for a class is not implemented")]
    [InlineData("{\"keyword\":\"attack\",\"during\":{\"attack\":{\"actor\":\"this\"}}}", "is not a keyword an attack gains")]
    [InlineData("{\"keyword\":\"stalwart\",\"during\":{\"attack\":{\"actor\":\"this\"}}}", "is not a keyword an attack gains")]
    [InlineData("{\"keyword\":\"overkill\",\"during\":{\"attack\":{\"actor\":\"this\",\"target\":{\"kind\":\"minion\"}}}}", "stated by its target is not implemented")]
    [InlineData("{\"keyword\":\"overkill\",\"during\":{\"attack\":{\"source\":\"basicPower\"}}}", "expected 'actor'")]
    [InlineData("{\"keyword\":\"overkill\",\"during\":{\"attack\":{\"actor\":\"this\",\"basic\":\"true\"}}}", "attack/basic")]
    [InlineData("{\"keyword\":\"overkill\",\"during\":{\"attack\":{\"actor\":\"this\",\"source\":\"basic\"}}}", "is not what an activity is made with")]
    [InlineData("{\"keyword\":\"overkill\",\"during\":{\"attack\":{\"actor\":\"this\",\"source\":{\"controller\":\"you\"}}}}", "source/controller")]
    [InlineData("{\"keyword\":\"overkill\",\"during\":{\"attack\":{\"actor\":\"this\",\"source\":{\"in\":\"hand\"}}}}", "source/in")]
    [InlineData("{\"keyword\":\"overkill\",\"attackScope\":\"basic\"}", "grant/attackScope")]
    public void AMalformedClassOfActivitiesIsRefusedWhenTheBookLoads(string grant, string reason)
    {
        var refusal = Assert.Throws<AbilityException>(() => Load("{" + Constant + ",\"effect\":{\"grant\":" + grant + "}}"));
        Assert.Contains(reason, refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"trigger\":{\"event\":\"WhenActionTriggered\",\"timing\":\"Action\",\"subject\":\"this\"}")]
    [InlineData(Constant + ",\"when\":{\"inForm\":{\"player\":\"you\",\"form\":\"hero\"}}")]
    [InlineData(Constant + ",\"cost\":{\"exhaust\":\"this\"}")]
    public void AClassOfActivitiesIsStatedOnlyByAnUnconditionalCostFreeConstant(string envelope)
    {
        // rr:constant-abilities: a constant "is always interacting with the game state as long
        // as the card is in play". A class is re-read at every attack; a triggered ability
        // resolves once and has no class to leave in force.
        var refusal = Assert.Throws<AbilityException>(() => Load("{" + envelope
            + ",\"effect\":{\"grant\":{\"keyword\":\"overkill\",\"during\":{\"attack\":{\"actor\":\"this\",\"source\":\"basicPower\"}}}}}"));
        Assert.Contains("stated by an unconditional, cost-free constant", refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Constant, "{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}}", "resolves in no attack, thwart or activation")]
    [InlineData("\"trigger\":{\"timing\":\"Setup\",\"subject\":\"this\"}", "{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}}", "resolves in no attack, thwart or activation")]
    [InlineData("\"trigger\":{\"event\":\"WhenAttackEnds\",\"timing\":\"Response\",\"player\":\"you\"}",
        "{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}}", "resolves when this attack is over")]
    [InlineData("\"trigger\":{\"event\":\"WhenBasicAttackEnds\",\"timing\":\"Response\",\"player\":\"you\"}",
        "{\"seq\":[{\"ready\":\"you\"},{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}}]}", "resolves when this attack is over")]
    [InlineData("\"trigger\":{\"event\":\"WhenAttackEnds\",\"timing\":\"Response\",\"player\":\"you\"}",
        "{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"seq\":[{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}},{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}}]}}}",
        "resolves when this attack is over")]
    [Rule("rr:lasting-effects.6")]
    public void AKeywordForThisAttackIsRefusedWhereItsAbilityCanNeverHaveAnAttack(string envelope, string effect, string reason)
    {
        // rr:lasting-effects.6: "A lasting effect that expires at the end of a specified time
        // period can only be initiated during that time period."
        var refusal = Assert.Throws<AbilityException>(() => Load("{" + envelope + ",\"effect\":" + effect + "}"));
        Assert.Contains(reason, refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    // An attack made in answer to an attack's end is its own attack: what stands in its effect names it.
    [InlineData("\"trigger\":{\"event\":\"WhenAttackEnds\",\"timing\":\"Response\",\"player\":\"you\"},\"labels\":[\"attack\"]",
        "{\"attack\":{\"target\":\"theVillain\",\"effect\":{\"seq\":[{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}},{\"dealDamage\":{\"cards\":\"theVillain\",\"amount\":1}}]}}}")]
    // An Action, an answer to a thwart or to damage may each resolve while an attack is in progress.
    [InlineData("\"trigger\":{\"event\":\"WhenActionTriggered\",\"timing\":\"Action\",\"subject\":\"this\"}", "{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}}")]
    [InlineData("\"trigger\":{\"event\":\"WhenCharacterThwarts\",\"timing\":\"Interrupt\",\"player\":\"you\"}", "{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}}")]
    [InlineData("\"trigger\":{\"event\":\"WhenAttackEnds\",\"timing\":\"Response\",\"player\":\"you\"}", "{\"grant\":{\"card\":\"you\",\"keyword\":\"attack\",\"amount\":1,\"during\":\"attack\"}}")]
    public void AKeywordForThisAttackIsAdmittedWhereAnAttackMayBeInProgressAndACardsGrantIsLeftToTheBoard(string envelope, string effect)
    {
        Assert.NotNull(Load("{" + envelope + ",\"effect\":" + effect + "}"));
    }
}

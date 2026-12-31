using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using static Marvel.Content.Tests.Play.ActionAbilityOrderedPaymentFixtures;
using static Marvel.Content.Tests.Play.ActionAbilityTypedFixedCountsFixtures;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Admission;

/// <summary>
/// The cost differential: each part before the arrow keeps the effect record its words lower
/// to, and the engine holds the payment's answer to that record's contract wherever a test
/// asks whether a cost can be paid.
/// </summary>
public sealed class AbilityCostDifferentialTests
{
    // rr:cost-arrow-icon: "everything before the arrow is a cost". Each part has an effect
    // record: the one its words lower to after the arrow, or the record of a word only a cost uses.
    [Fact]
    [Rule("rr:cost-arrow-icon")]
    public void EachPartBeforeTheArrowKeepsItsEffectRecord()
    {
        var parts = Ability("""{"and":[{"exhaust":"this"},{"dealEncounterCard":"you"},{"chooseCard":{"from":{"select":{"in":"yourHand"}},"effect":{"discard":"chosen"}}}]}""").CostParts;

        Assert.Equal(3, parts.Length);
        Assert.Equal(AbilityCardInstruction.Exhaust, Assert.IsType<AbilityEffect.CardAction>(parts[0]).Instruction);
        Assert.IsType<AbilityCostEffect.DealEncounterToYou>(parts[1]);
        Assert.IsType<AbilityCostEffect.ChooseCards>(parts[2]);
    }

    [Fact]
    public void ACostOfOnePartKeepsOneRecord() =>
        Assert.IsType<AbilityEffect.Heal>(Assert.Single(Ability("""{"heal":{"card":"you","amount":1}}""").CostParts));

    [Fact]
    public void AnAbilityWithoutACostKeepsNone() =>
        Assert.Empty(Assert.Single(AbilityLowering.Book(AbilityCatalog.Parse(Row(cost: null))).On("14006")).CostParts);

    // Were the switch off, every other test would pass without the comparison having been made.
    [Fact]
    public void TheComparisonIsOnForThisAssembly() =>
        Assert.True(AppContext.TryGetSwitch(AbilityCostDifferential.Switch, out bool on) && on);

    // The instrument is only worth its green runs if a difference turns one red. The planted
    // ability pays by exhausting its ready source, and is given the record of a counter removal
    // from a card that holds no counter: the payment says payable, the record says it is not.
    [Fact]
    public void APlantedDifferenceRaisesAndTheHonestRecordDoesNot()
    {
        var (program, runner) = PaymentRunner(AuthoredCards.AuntMay, """{"draw":{"player":"you","count":1}}""", """{"exhaust":"this"}""");
        var (world, source) = FixedCountBoard(runner);
        var honest = Assert.Single(program.Abilities);
        var planted = honest with
        {
            CostParts = Ability("""{"removeCounters":{"card":"this","counter":"arrow","count":1}}""").CostParts,
        };

        AbilityCostDifferential.Observe(world, source, 0, honest, program, runner);
        var raised = Assert.Throws<InvalidOperationException>(
            () => AbilityCostDifferential.Observe(world, source, 0, planted, program, runner));

        Assert.Contains("the payment says payable and the effect contract says unpayable", raised.Message, StringComparison.Ordinal);
    }

    // rr:cost-arrow-icon: a cost is paid in the order written, so damage an earlier part deals
    // is there for a later part to heal. The effect record is asked on that projected board.
    [Fact]
    [Rule("rr:cost-arrow-icon")]
    public void AHealPartIsAskedOnTheBoardTheEarlierPartLeaves()
    {
        var (program, runner) = PaymentRunner(AuthoredCards.AuntMay, """{"draw":{"player":"you","count":1}}""",
            """{"and":[{"takeDamage":{"cards":"you","amount":1}},{"heal":{"card":"you","amount":1}}]}""");
        var (world, source) = FixedCountBoard(runner);
        var ability = Assert.Single(program.Abilities);
        var heal = Assert.IsType<AbilityEffect.Heal>(ability.CostParts[1]);
        var context = AbilityCostContract.Context(world, source, 0, program, runner);

        Assert.Equal(0, world.Seats[0].IdentityCard.Damage);
        Assert.False(AbilityCostContract.Payable(heal, context));
        Assert.True(AbilityPaymentRules.Payable(world, source, 0, ability, program, runner));
    }

    private static CompiledCardAbility Ability(string cost) =>
        Assert.Single(AbilityLowering.Book(AbilityCatalog.Parse(Row(cost))).On("14006"));

    private static string Row(string? cost) =>
        "{\"cards\":[{\"card\":\"14006\",\"abilities\":[{\"trigger\":{\"event\":\"WhenActionTriggered\",\"timing\":\"Action\",\"subject\":\"this\"},"
        + (cost is null ? "" : "\"cost\":" + cost + ",")
        + "\"effect\":{\"dealDamage\":{\"cards\":\"you\",\"amount\":1}}}]}]}";
}

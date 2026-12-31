using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using static Marvel.Content.Tests.Play.ActionAbilityOrderedPaymentFixtures;
using static Marvel.Content.Tests.Play.ActionAbilityTypedFixedCountsFixtures;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Admission;

/// <summary>
/// A compiled cost is the effect record of each part before the arrow, and the payment asks
/// those records whether they can be paid.
/// </summary>
public sealed class AbilityCostContractTests
{
    // rr:cost-arrow-icon: "everything before the arrow is a cost". Each part is the effect
    // record its words lower to after the arrow, or the record of a word only a cost uses.
    [Fact]
    [Rule("rr:cost-arrow-icon")]
    public void ACostIsTheEffectRecordOfEachPartInTheOrderWritten()
    {
        var parts = CostJson.Lower("""{"and":[{"exhaust":"this"},{"dealEncounterCard":"you"},{"chooseCard":{"from":{"select":{"in":"yourHand"}},"effect":{"discard":"chosen"}}}]}""");

        Assert.Equal(3, parts.Length);
        Assert.True(AbilityCostShape.ExhaustsThis(parts[0]));
        Assert.IsType<AbilityCostEffect.DealEncounterToYou>(parts[1]);
        Assert.True(Assert.IsType<AbilityCostEffect.ChooseCards>(parts[2]).Discards);
    }

    [Fact]
    public void AnAbilityWithoutACostHasNoParts()
    {
        var (program, _) = PaymentRunner(AuthoredCards.AuntMay, """{"draw":{"player":"you","count":1}}""", """{"exhaust":"this"}""");
        var costless = Assert.Single(program.Abilities) with { Cost = [] };

        Assert.Empty(AbilityPersistentCosts.Describe(costless.Cost)!);
        Assert.False(AbilityPlayerBindingAnalysis.Contains(costless.Cost));
    }

    // rr:cost-arrow-icon: a cost is paid in the order written, so damage an earlier part deals
    // is there for a later part to heal. The heal's effect record is asked on that projected
    // board, not on the board as it stands.
    [Fact]
    [Rule("rr:cost-arrow-icon")]
    public void AHealPartIsAskedOnTheBoardTheEarlierPartLeaves()
    {
        var (program, runner) = PaymentRunner(AuthoredCards.AuntMay, """{"draw":{"player":"you","count":1}}""",
            """{"and":[{"takeDamage":{"cards":"you","amount":1}},{"heal":{"card":"you","amount":1}}]}""");
        var (world, source) = FixedCountBoard(runner);
        var ability = Assert.Single(program.Abilities);
        var heal = Assert.IsType<AbilityEffect.Heal>(ability.Cost[1]);
        var context = AbilityCostContract.Context(world, source, 0, program, runner);

        Assert.Equal(0, world.Seats[0].IdentityCard.Damage);
        Assert.False(AbilityCostContract.Payable(heal, context));
        Assert.True(AbilityPaymentRules.Payable(world, source, 0, ability, program, runner));
    }

    // rr:cost.10: a heal that cannot heal its whole amount is not paid.
    [Fact]
    [Rule("rr:cost.10")]
    public void AHealOfAnUndamagedCardCannotBePaid()
    {
        var (program, runner) = PaymentRunner(AuthoredCards.AuntMay, """{"draw":{"player":"you","count":1}}""",
            """{"heal":{"card":"you","amount":1}}""");
        var (world, source) = FixedCountBoard(runner);

        Assert.Equal(0, world.Seats[0].IdentityCard.Damage);
        Assert.False(AbilityPaymentRules.Payable(world, source, 0, Assert.Single(program.Abilities), program, runner));
    }

    // rr:exhausted.2: "An exhausted card cannot be exhausted again", which the exhaust record's
    // own arms say; the payment has no rule of its own for it.
    [Fact]
    [Rule("rr:exhausted.2")]
    public void AnExhaustPartIsPaidOnlyByAReadyCard()
    {
        var (program, runner) = PaymentRunner(AuthoredCards.AuntMay, """{"draw":{"player":"you","count":1}}""", """{"exhaust":"this"}""");
        var (world, source) = FixedCountBoard(runner);
        var ability = Assert.Single(program.Abilities);

        Assert.True(AbilityPaymentRules.Payable(world, source, 0, ability, program, runner));
        AbilityCardOperations.Exhaust(source, "test", new List<Marvel.Rules.Events.GameEvent>());
        Assert.False(AbilityPaymentRules.Payable(world, source, 0, ability, program, runner));
    }

    // A price is somebody's: an ability offered to every seat at once has no hand to price it against.
    [Fact]
    public void APriceOfferedToNoOnePlayerRaises()
    {
        var (program, runner) = PaymentRunner(AuthoredCards.AuntMay, """{"draw":{"player":"you","count":1}}""", """{"spend":"energy"}""");
        var (world, source) = FixedCountBoard(runner);

        Assert.Throws<RulesNotImplementedException>(
            () => AbilityPaymentRules.Payable(world, source, -1, Assert.Single(program.Abilities), program, runner));
    }

    // A random discard is counted among the other cards of the hand; an event that pays one is
    // not implemented, and says so when it is offered rather than when it is paid.
    [Fact]
    public void ARandomDiscardIsCountedInTheHandAndAnEventPayingOneRaises()
    {
        const string cost = """{"discard":{"atRandom":{"player":"you","count":1}}}""";
        var (program, runner) = PaymentRunner(AuthoredCards.AuntMay, """{"draw":{"player":"you","count":1}}""", cost);
        var (world, source) = FixedCountBoard(runner);
        var ability = Assert.Single(program.Abilities);

        Assert.False(AbilityPaymentRules.Payable(world, source, 0, ability, program, runner));
        world.CreateCard("01088", world.Seats[0].Hand);
        Assert.True(AbilityPaymentRules.Payable(world, source, 0, ability, program, runner));

        var (events, eventRunner) = PaymentRunner(AuthoredCards.Backflip, """{"draw":{"player":"you","count":1}}""", cost);
        var (table, _) = FixedCountBoard(eventRunner);
        var played = table.CreateCard(AuthoredCards.Backflip, table.Seats[0].Hand);
        var printed = Assert.Single(events.Abilities);
        Assert.Throws<RulesNotImplementedException>(
            () => { _ = AbilityPaymentRules.Payable(table, played, 0, printed, events, eventRunner); });
    }

    // Every shipped cost is read by each reader of the payment without reaching an arm it lacks.
    [Fact]
    public void EveryShippedCostHasAnArmInTheReadersThatNeedNoBoard()
    {
        var costed = AuthoredCards.Program.Abilities.Where(ability => !ability.Cost.IsEmpty).ToList();

        Assert.NotEmpty(costed);
        foreach (var ability in costed)
        {
            _ = AbilityPlayerBindingAnalysis.Contains(ability.Cost);
            _ = AbilityPersistentCosts.Describe(ability.Cost);
            _ = AbilityPaymentRules.MandatoryCostIsAutomatic(ability.Cost);
            Assert.All(ability.Cost, part => Assert.Equal(AbilityPaymentPosition.Paid, AbilityEffectPayment.For(part)));
        }
    }
}

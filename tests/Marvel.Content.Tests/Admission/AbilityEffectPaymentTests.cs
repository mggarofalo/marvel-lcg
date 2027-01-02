using System.Runtime.CompilerServices;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Admission;

/// <summary>Every compiled effect record says whether it may stand before the arrow, and none by default.</summary>
public sealed class AbilityEffectPaymentTests
{
    // The arm is chosen by the record's type alone, so an instance whose
    // fields were never set is enough to find it without building a program.
    [Theory]
    [Rule("rr:cost-arrow-icon")]
    [MemberData(nameof(AbilityEffectAdmissionTests.Records), MemberType = typeof(AbilityEffectAdmissionTests))]
    public void EveryEffectRecordSaysWhetherItMayStandBeforeTheArrow(string record)
    {
        var type = typeof(AbilityEffect).Assembly.GetType(record)!;
        var effect = (AbilityEffect)RuntimeHelpers.GetUninitializedObject(type);

        Assert.True(Enum.IsDefined(AbilityEffectPayment.For(effect)));
    }

    [Fact]
    public void ARecordWithoutAnArmRaisesWhenTheBookLoads()
    {
        var error = Assert.Throws<RulesNotImplementedException>(() => AbilityEffectPayment.For(new Unanswered()));

        Assert.Contains(nameof(Unanswered), error.Message, StringComparison.Ordinal);
    }

    // rr:cost.10: a cost is paid in full or not at all, so the records that pay are a closed
    // set, named here so that widening it is a reviewed change.
    [Fact]
    [Rule("rr:cost.10")]
    public void TheRecordsThatPayAreAClosedSet()
    {
        string[] paid = [.. AbilityEffectAdmissionTests.Records().Select(row => row.Data)
            .Where(record => record != typeof(AbilityEffect.CardAction).FullName)
            .Where(record => AbilityEffectPayment.For((AbilityEffect)RuntimeHelpers.GetUninitializedObject(
                typeof(AbilityEffect).Assembly.GetType(record)!)) == AbilityPaymentPosition.Paid)
            .Select(record => record[(record.LastIndexOf('.') + 1)..])];

        Assert.Equal(
        [
            "AbilityCostEffect+ChooseCards", "AbilityCostEffect+ConsumeCampaignCard", "AbilityCostEffect+DealEncounterToYou",
            "AbilityCostEffect+DiscardUntilMinionEngaged", "AbilityCostEffect+InvocationTop", "AbilityCostEffect+RemoveChosenCounters",
            "AbilityCostEffect+SpendChosen",
            "AbilityCounterEffect+RemoveCounters", "AbilityEffect+Damage", "AbilityEffect+DiscardTop", "AbilityEffect+Heal",
            "AbilityEffect+MoveCard", "AbilityEffect+PlaceThreat", "AbilityEffect+Spend",
        ], paid);
    }

    [Theory]
    [Rule("rr:exhausted.2")]
    [InlineData(AbilityCardInstruction.Exhaust, AbilityPaymentPosition.Paid)]
    [InlineData(AbilityCardInstruction.Discard, AbilityPaymentPosition.Paid)]
    [InlineData(AbilityCardInstruction.Ready, AbilityPaymentPosition.NotBeforeArrow)]
    [InlineData(AbilityCardInstruction.DiscardEach, AbilityPaymentPosition.NotBeforeArrow)]
    [InlineData(AbilityCardInstruction.Reveal, AbilityPaymentPosition.NotBeforeArrow)]
    public void ACardInstructionPaysOnlyAsAnExhaustOrADiscard(AbilityCardInstruction instruction, AbilityPaymentPosition expected)
    {
        var action = new AbilityEffect.CardAction(instruction, new AbilityCardSelection.Bound(AbilityCardBinding.This));

        Assert.Equal(expected, AbilityEffectPayment.For(action));
    }

    private sealed record Unanswered : AbilityEffect;
}

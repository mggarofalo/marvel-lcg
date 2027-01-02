using Marvel.Decisions;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Xunit;

namespace Marvel.Decisions.Tests;

public sealed class VariablePaymentDraftTests : DecisionComposerTestBase
{
    [Fact]
    public void IncreasingTypedVariableCannotTurnAnUnrelatedIconIntoAValidPayment()
    {
        var cost = new CostOption(0, "X",
            Sources: [new ResourceSource(1, "Y"), new ResourceSource(2, "B"), new ResourceSource(3, "G")],
            Variables: [new VariableRequest("X", 1, 2)],
            Components: [new ResourceCost("X") { RepeatedResource = Resources.Energy }]);
        var composer = new DecisionComposer(Prompt(false, new Affordance(7, "Ability", 20, 0, "Variable payment", Costs: [cost])));
        composer.SelectAffordance(7);
        composer.Define("X", 1);
        composer.ToggleResource(1);
        Assert.True(composer.TryBuild(out _, out _));
        composer.Define("X", 2);
        Assert.False(composer.TryBuild(out _, out _));
        Assert.False(DecisionResourceEligibility.CanToggle(composer, 2));
        composer.ToggleResource(2);
        Assert.False(composer.TryBuild(out _, out _));
        Assert.True(DecisionResourceEligibility.CanToggle(composer, 2));
        composer.ToggleResource(2);
        Assert.True(DecisionResourceEligibility.CanToggle(composer, 3));
        composer.ToggleResource(3);
        Assert.True(composer.TryBuild(out var answer, out var error), error);
        Assert.All(answer!.Allocations!, icon => Assert.Equal("Y", icon.PaidAs));
        Assert.Equal(2, answer.Values!["X"]);
    }

    // A chosen number that no resource pays for: the price says nothing about it, so the draft
    // must still ask for it, hold the answer to the offered range, and never commit unasked.
    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    public void AChosenNumberThatIsNotAResourceAmountIsDraftedAndHeldToItsRange(string price)
    {
        var cost = new CostOption(20, price, Sources: [new ResourceSource(1, "Y")],
            Variables: [new VariableRequest("growth counters", 1, 3)]);
        var prompt = Prompt(false, new Affordance(7, "Ability", 20, 0, "Counted cost", Costs: [cost]));
        var composer = new DecisionComposer(prompt);
        composer.SelectAffordance(7);

        Assert.False(DecisionCommitmentAssessment.IsReadyWithoutPaymentChoice(composer));
        Assert.Equal(1, composer.Progress().Payment.RequestedVariables);
        Assert.False(composer.Progress().Payment.IsSatisfied);

        if (price == "1") composer.ToggleResource(1);
        composer.Define("growth counters", 4);
        Assert.False(composer.TryBuild(out _, out _));
        composer.Define("growth counters", 3);
        Assert.True(composer.Progress().Payment.IsSatisfied);
        Assert.True(composer.TryBuild(out var answer, out var error), error);
        Assert.Equal(3, answer!.Values!["growth counters"]);
        Assert.True(DecisionAssessment.Assess(prompt, answer).IsAccepted);
    }
}

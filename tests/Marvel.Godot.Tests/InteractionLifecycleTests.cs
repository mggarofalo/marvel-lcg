using Marvel.Godot;
using Xunit;

namespace Marvel.Godot.Tests;

public sealed class InteractionLifecycleTests
{
    [Fact]
    public void ADeferredOperationOnlyBelongsToItsIssuingRender()
    {
        var generation = new InteractionGeneration();

        int first = generation.Advance();
        int second = generation.Advance();

        Assert.False(generation.IsCurrent(first));
        Assert.True(generation.IsCurrent(second));
    }

    [Fact]
    public void DisposingABoardInvalidatesItsGenerationAndCallback()
    {
        var lifetime = new BoardRenderLifetime();
        var rendered = new BoardRenderResult { IsCurrent = static () => true };
        int generation = lifetime.Advance();

        lifetime.Dispose(rendered);

        Assert.False(lifetime.IsCurrent(generation));
        Assert.False(rendered.IsCurrent());
    }

    [Fact]
    public void OnePromptRevisionAcceptsOnlyOneMixedSubmission()
    {
        var latch = new DecisionSubmission();

        latch.Render(7);

        Assert.True(latch.TrySubmit(7)); // Pointer click.
        Assert.False(latch.TrySubmit(7)); // Enter repeat.
        Assert.False(latch.TrySubmit(7)); // Mixed pointer/keyboard burst.
    }

    [Fact]
    public void ANewRevisionReopensButAnUncertainOneRemainsLatched()
    {
        var latch = new DecisionSubmission();

        latch.Render(7);
        Assert.True(latch.TrySubmit(7));
        latch.Render(7);
        Assert.False(latch.TrySubmit(7));
        latch.Render(8);
        Assert.True(latch.TrySubmit(8));
    }

    [Fact]
    public void AProvenNotSentDecisionCanBeRetried()
    {
        var latch = new DecisionSubmission();

        latch.Render(7);
        Assert.True(latch.TrySubmit(7));
        latch.AllowRetry(7);

        Assert.True(latch.TrySubmit(7));
    }

    [Fact]
    public void ARejectedAuthoritativeViewCanReopenItsSameRevision()
    {
        var latch = new DecisionSubmission();

        latch.Render(7);
        Assert.True(latch.TrySubmit(7));
        latch.Render(7); // A synchronization alone must preserve the lock.
        Assert.False(latch.TrySubmit(7));
        latch.AllowRetry(7); // The engine explicitly rejected this decision.

        Assert.True(latch.TrySubmit(7));
    }

    [Fact]
    public void AnUncertainRecoveryViewReopensOnlyAfterAuthoritativeSynchronization()
    {
        var latch = new DecisionSubmission();

        latch.Render(7);
        Assert.True(latch.TrySubmit(7));
        latch.Render(7); // The uncertain failure carried no authoritative table.

        Assert.False(latch.TrySubmit(7));

        latch.AuthoritativeSynchronization(7); // Recovery returned the same authoritative revision.

        Assert.True(latch.TrySubmit(7));
    }

    [Fact]
    public void AnOperationalHoldLocksEveryAnswerAndSurvivesARenderOfTheSameOrANewRevision()
    {
        var submission = new DecisionSubmission();

        submission.Render(7);
        submission.Hold(true);
        Assert.True(submission.Locked);
        Assert.False(submission.TrySubmit(7));
        submission.Render(8); // A staged response commits its board while the operation still holds.
        Assert.True(submission.Locked);
        Assert.False(submission.TrySubmit(8));
        submission.AllowRetry(8); // Retry reopens a sent answer, never an operational hold.
        Assert.True(submission.Locked);
        submission.Hold(false);

        Assert.False(submission.Locked);
        Assert.True(submission.TrySubmit(8));
        Assert.True(submission.Locked);
    }

    [Fact]
    public void ReleasingAHoldDoesNotReopenASentAnswer()
    {
        var submission = new DecisionSubmission();

        submission.Render(7);
        Assert.True(submission.TrySubmit(7));
        submission.Hold(true);
        submission.Hold(false);

        Assert.True(submission.Locked);
        Assert.False(submission.TrySubmit(7));
    }
}

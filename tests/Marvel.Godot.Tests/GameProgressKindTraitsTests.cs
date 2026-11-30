using Marvel.Client;
using Xunit;

namespace Marvel.Godot.Tests;

public sealed class GameProgressKindTraitsTests
{
    public static TheoryData<GameProgressKind> EveryKind() => [.. Enum.GetValues<GameProgressKind>()];

    // A new kind fails here until the one traits table names it.
    [Theory]
    [MemberData(nameof(EveryKind))]
    public void EveryProgressKindHasTraits(GameProgressKind kind) =>
        Assert.Null(Record.Exception(() => GameProgressKindTraits.Of(kind)));

    [Fact]
    public void AnUndefinedKindHasNoTraits() =>
        Assert.Throws<System.Runtime.CompilerServices.SwitchExpressionException>(
            () => GameProgressKindTraits.Of((GameProgressKind)(-1)));

    [Fact]
    public void LossesAndFailuresAreTheAdverseKinds()
    {
        GameProgressKind[] adverse = [.. Enum.GetValues<GameProgressKind>()
            .Where(kind => GameProgressKindTraits.Of(kind).Adverse)];

        Assert.Equal([
            GameProgressKind.SynchronizationUnavailable, GameProgressKind.DecisionRejected,
            GameProgressKind.VillainWins, GameProgressKind.PlayersLose, GameProgressKind.Unconfirmed,
            GameProgressKind.Unavailable, GameProgressKind.ServiceUnavailable, GameProgressKind.VersionMismatch,
            GameProgressKind.SessionUnavailable, GameProgressKind.StorageFailure,
        ], adverse);
    }

    [Fact]
    public void OnlyFailuresAndAnUnsentDecisionMayLeaveTheTableStale()
    {
        GameProgressKind[] stale = [.. Enum.GetValues<GameProgressKind>()
            .Where(kind => GameProgressKindTraits.Of(kind).MayBeStale)];

        Assert.Equal([
            GameProgressKind.DecisionNotSent, GameProgressKind.SynchronizationUnavailable,
            GameProgressKind.DecisionRejected, GameProgressKind.Unconfirmed, GameProgressKind.Unavailable,
            GameProgressKind.ServiceUnavailable, GameProgressKind.VersionMismatch,
            GameProgressKind.SessionUnavailable, GameProgressKind.StorageFailure,
        ], stale);
    }

    [Fact]
    public void ACurrentTableThatOwesNoInputRemainsReviewable()
    {
        GameProgressKind[] reviewable = [.. Enum.GetValues<GameProgressKind>()
            .Where(kind => GameProgressKindTraits.Of(kind).ReviewableWhileLocked)];

        Assert.Equal([
            GameProgressKind.WaitingForOtherPlayer, GameProgressKind.PlayersWin,
            GameProgressKind.VillainWins, GameProgressKind.PlayersLose,
        ], reviewable);
    }
}

using Marvel.Observability;
using Marvel.Protocol;
using Marvel.View;
using Xunit;

namespace Marvel.Server.Tests;

/// <summary>A withdrawal's outcome reaches the operational log by its own code, and its invitation never does.</summary>
public sealed class OperationalLoggingWithdrawalTests : OperationalLoggingTestBase
{
    [Fact]
    public void WithdrawalsAreLoggedByOutcomeWithoutTheirInvitation()
    {
        var sink = new CollectingSink();
        var log = new OperationalLog(sink, "test-process", () => new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
        var host = new EngineHost(DatasetGameFactory.Load(Marvel.Tests.RepositoryPaths.Root),
            new SequenceCapabilities("owner-secret", "invitation-secret", "other-invitation-secret", "seat-secret"),
            new RestrictedVisibilityPolicy(0), new MemorySessionStore(), log);
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "logged-table",
            new GameSpecification("rhino", ["captain_marvel", "spider_man", "she_hulk"], [], Seed: 73)));
        EngineResponse seated = host.Exchange(EngineRequest.AttachGame("attach", "logged-table",
            Assert.Single(opened.Invitations!, invitation => invitation.Seat == 1).Invitation));

        Assert.Null(seated.Error);
        host.Exchange(EngineRequest.WithdrawInvitation("by-guest", "logged-table", seated.Capability!, 2));
        host.Exchange(EngineRequest.WithdrawInvitation("withdrawn", "logged-table", opened.Capability!, 2));
        host.Exchange(EngineRequest.WithdrawInvitation("again", "logged-table", opened.Capability!, 2));

        OperationalRecord[] Withdrawals() => [.. sink.Records.Where(record =>
            record.EventId == OperationalEventIds.RequestCompleted && record.Operation == EngineProtocol.Withdraw)];
        Assert.True(SpinWait.SpinUntil(() => Withdrawals().Length >= 3, TimeSpan.FromSeconds(2)));
        OperationalRecord[] withdrawals = Withdrawals();
        Assert.Equal(["not_table_owner", null, EngineErrorCodes.InvitationNotPending],
            withdrawals.Select(record => record.ErrorCode));
        Assert.Equal(["rejected", "accepted", "rejected"], withdrawals.Select(record => record.Disposition));
        Assert.True(withdrawals[1].SaveCommitted);
        Assert.DoesNotContain(sink.Records, record => record.ToString().Contains("secret", StringComparison.Ordinal));
    }
}

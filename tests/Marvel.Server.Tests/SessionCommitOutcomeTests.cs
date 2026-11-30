using Marvel.Protocol;
using Marvel.Rules.Play;
using Marvel.Session;
using Xunit;

namespace Marvel.Server.Tests;

/// <summary>
/// A save that may have reached disk is reported as uncertain and freezes its
/// session until a restart reads the generation the manifest names.
/// </summary>
public sealed class SessionCommitOutcomeTests : IDisposable
{
    private static readonly DatasetGameFactory Factory =
        DatasetGameFactory.Load(Marvel.Tests.RepositoryPaths.Root);

    private static readonly GameSpecification Rhino =
        new("rhino", ["spider_man"], [], Seed: 7);

    private readonly string root = Path.Combine(
        Path.GetTempPath(), $"marvel-commit-outcome-{Guid.NewGuid():N}");

    private ManifestFault fault = ManifestFault.None;

    private enum ManifestFault
    {
        None,
        BeforeRename,
        AfterRename,
        UnexpectedAfterRename,
        UnexpectedBeforeRename,
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void AManifestFailureAfterItsRenameIsUncertainAndTheNewGenerationIsDurable()
    {
        var store = FaultingStore();
        Assert.NotNull(store.Commit(Stored(revision: 0)));
        fault = ManifestFault.AfterRename;

        Assert.Throws<CommitUncertainException>(() => store.Commit(Stored(revision: 1)));

        Assert.Equal(1, Assert.Single(new FileSessionStore(root).Load()).Save.Revision);
    }

    [Fact]
    public void AnyFailureTypeAfterTheRenameIsUncertain()
    {
        var store = FaultingStore();
        _ = store.Commit(Stored(revision: 0));
        fault = ManifestFault.UnexpectedAfterRename;

        Assert.Throws<CommitUncertainException>(() => store.Commit(Stored(revision: 1)));

        Assert.Equal(1, Assert.Single(new FileSessionStore(root).Load()).Save.Revision);
    }

    [Fact]
    public void AnyFailureTypeBeforeTheRenameIsNotCommitted()
    {
        var store = FaultingStore();
        _ = store.Commit(Stored(revision: 0));
        fault = ManifestFault.UnexpectedBeforeRename;

        Assert.Throws<InvalidOperationException>(() => store.Commit(Stored(revision: 1)));

        Assert.Equal(0, Assert.Single(new FileSessionStore(root).Load()).Save.Revision);
    }

    [Fact]
    public void AManifestFailureBeforeItsRenameIsNotCommitted()
    {
        var store = FaultingStore();
        _ = store.Commit(Stored(revision: 0));
        fault = ManifestFault.BeforeRename;

        IOException failure = Assert.ThrowsAny<IOException>(() => store.Commit(Stored(revision: 1)));

        Assert.IsNotType<CommitUncertainException>(failure);
        Assert.Equal(0, Assert.Single(new FileSessionStore(root).Load()).Save.Revision);
    }

    [Fact]
    public void AnUncertainDecisionFreezesTheSessionUntilRestartRestoresTheNewRevision()
    {
        var host = new EngineHost(Factory, store: FaultingStore());
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", Rhino));
        Assert.Null(opened.Error);
        fault = ManifestFault.AfterRename;

        EngineResponse resolved = host.Exchange(Keep(opened, "keep"));

        AssertRecoveryRequired(resolved, EngineFailureDisposition.CommitUncertain);
        fault = ManifestFault.None;
        AssertRecoveryRequired(
            host.Exchange(EngineRequest.SyncGame("sync", "table", opened.Capability!)),
            EngineFailureDisposition.CommitUncertain);
        AssertRecoveryRequired(
            host.Exchange(Keep(opened, "again")), EngineFailureDisposition.CommitUncertain);

        var restarted = new EngineHost(Factory, store: new FileSessionStore(root));
        EngineResponse synced = restarted.Exchange(
            EngineRequest.SyncGame("restart", "table", opened.Capability!));
        Assert.Null(synced.Error);
        Assert.Equal(opened.Revision + 1, synced.Revision);
    }

    [Fact]
    public void AnUncertainUndoFreezesTheSessionUntilRestartRestoresTheEarlierCursor()
    {
        var host = new EngineHost(Factory, store: FaultingStore());
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", Rhino));
        EngineResponse kept = host.Exchange(Keep(opened, "keep"));
        Assert.Null(kept.Error);
        Assert.Contains(0, kept.History!.Undo);
        fault = ManifestFault.AfterRename;

        EngineResponse undone = host.Exchange(EngineRequest.UndoGame(
            "undo", "table", opened.Capability!, 0, kept.Revision));

        AssertRecoveryRequired(undone, EngineFailureDisposition.CommitUncertain);
        fault = ManifestFault.None;
        AssertRecoveryRequired(
            host.Exchange(EngineRequest.SyncGame("sync", "table", opened.Capability!)),
            EngineFailureDisposition.CommitUncertain);
        var restarted = new EngineHost(Factory, store: new FileSessionStore(root));
        EngineResponse synced = restarted.Exchange(
            EngineRequest.SyncGame("restart", "table", opened.Capability!));
        Assert.Equal(kept.Revision + 1, synced.Revision);
        Assert.Equal(0, synced.History!.Cursor);
    }

    [Fact]
    public void ADecisionWhoseManifestNeverMovedIsReportedNotCommittedAndPlayContinues()
    {
        var host = new EngineHost(Factory, store: FaultingStore());
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", Rhino));
        fault = ManifestFault.BeforeRename;

        EngineResponse resolved = host.Exchange(Keep(opened, "keep"));

        Assert.Equal("save_failed", resolved.Error?.Code);
        Assert.Equal(EngineFailureDisposition.Rejected, resolved.Error?.Disposition);
        fault = ManifestFault.None;
        EngineResponse retried = host.Exchange(Keep(opened, "retry"));
        Assert.Null(retried.Error);
        Assert.Equal(opened.Revision + 1, retried.Revision);
    }

    [Fact]
    public void AnUncertainOpenRefusesItsEntryRetryUntilRestartRecoversTheOneTable()
    {
        var host = new EngineHost(Factory, store: FaultingStore());
        EngineRequest open = EngineRequest.OpenGame("open", "table", Rhino);
        fault = ManifestFault.AfterRename;

        AssertRecoveryRequired(host.Exchange(open), EngineFailureDisposition.CommitUncertain);
        fault = ManifestFault.None;
        AssertRecoveryRequired(
            host.Exchange(open with { RequestId = "retry" }),
            EngineFailureDisposition.CommitUncertain);

        var restarted = new EngineHost(Factory, store: new FileSessionStore(root));
        EngineResponse recovered = restarted.Exchange(open with { RequestId = "after-restart" });
        Assert.Null(recovered.Error);
        Assert.Single(new FileSessionStore(root).Load());
    }

    [Fact]
    public void AnUncertainOwnerCloseFreezesTheTableUntilRestartFindsItRetired()
    {
        var host = new EngineHost(Factory, store: FaultingStore());
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", Rhino));
        fault = ManifestFault.AfterRename;

        AssertRecoveryRequired(
            host.Exchange(EngineRequest.CloseGame("close", "table", opened.Capability!, opened.Revision)),
            EngineFailureDisposition.CommitUncertain);
        fault = ManifestFault.None;
        AssertRecoveryRequired(
            host.Exchange(EngineRequest.SyncGame("sync", "table", opened.Capability!)),
            EngineFailureDisposition.CommitUncertain);

        var restarted = new EngineHost(Factory, store: new FileSessionStore(root));
        Assert.Equal(
            "session_not_found",
            restarted.Exchange(EngineRequest.SyncGame("restart", "table", opened.Capability!)).Error?.Code);
    }

    [Fact]
    public void ALiveGameThatCannotBeRestoredAfterAFailedSaveFreezesItsSession()
    {
        var factory = new FailingAfterArmFactory(Factory);
        var store = new MemorySessionStore();
        var host = new EngineHost(factory, store: new ArmingFailureStore(store, factory));
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", Rhino));
        Assert.Null(opened.Error);

        EngineResponse resolved = host.Exchange(Keep(opened, "keep"));

        AssertRecoveryRequired(resolved, EngineFailureDisposition.CommitUncertain);
        AssertRecoveryRequired(
            host.Exchange(EngineRequest.SyncGame("sync", "table", opened.Capability!)),
            EngineFailureDisposition.CommitUncertain);
        var restarted = new EngineHost(Factory, store: store);
        EngineResponse synced = restarted.Exchange(
            EngineRequest.SyncGame("restart", "table", opened.Capability!));
        Assert.Null(synced.Error);
        Assert.Equal(opened.Revision, synced.Revision);
    }

    private static void AssertRecoveryRequired(
        EngineResponse response, EngineFailureDisposition disposition)
    {
        Assert.Equal("session_recovery_required", response.Error?.Code);
        Assert.Equal(disposition, response.Error?.Disposition);
    }

    private static EngineRequest Keep(EngineResponse opened, string requestId) =>
        EngineRequest.ResolveGame(
            requestId,
            "table",
            opened.Capability!,
            new Decision(Assert.Single(Assert.IsType<Marvel.Rules.Prompts.Prompt>(opened.Prompt).Affordances).Id, []),
            opened.Revision);

    private FileSessionStore FaultingStore() => new(root, (temporary, manifest) =>
    {
        if (fault == ManifestFault.BeforeRename)
        {
            throw new IOException("simulated rename failure");
        }

        if (fault == ManifestFault.UnexpectedBeforeRename)
        {
            throw new InvalidOperationException("simulated unexpected publisher failure");
        }

        DurableFiles.MoveDurably(temporary, manifest, overwrite: true);
        if (fault == ManifestFault.AfterRename)
        {
            throw new IOException("simulated directory flush failure");
        }

        if (fault == ManifestFault.UnexpectedAfterRename)
        {
            throw new InvalidOperationException("simulated unexpected flush failure");
        }
    });

    private static StoredSession Stored(long revision)
    {
        var opened = Factory.Create(Rhino);
        SessionSave save = SessionSave.Open(
            Factory.Compatibility,
            new string('e', 32),
            "table",
            new SessionSetup(Rhino.Scenario, [.. Rhino.Heroes], [], Rhino.Seed),
            opened.Game,
            opened.SetupEvents) with { Revision = revision };
        return new StoredSession(save, [new StoredAuthority(new string('f', 64), [0], Owner: true, Invitation: false)]);
    }

    /// <summary>Fails every deal once armed, so the live game cannot be rebuilt.</summary>
    private sealed class FailingAfterArmFactory(DatasetGameFactory inner) : IDurableGameFactory
    {
        public bool Armed { get; set; }

        public SessionCompatibility Compatibility => inner.Compatibility;

        public OpenedGame Create(GameSpecification specification) => Armed
            ? throw new InvalidOperationException("simulated deal failure")
            : inner.Create(specification);
    }

    /// <summary>Fails the first decision's commit and arms the factory against recovery.</summary>
    private sealed class ArmingFailureStore(ISessionStore inner, FailingAfterArmFactory factory) : ISessionStore
    {
        public IReadOnlyList<StoredSession> Load() => inner.Load();

        public string? Commit(StoredSession session)
        {
            if (session.Save.Revision == 0)
            {
                return inner.Commit(session);
            }

            factory.Armed = true;
            throw new IOException("simulated interrupted write");
        }
    }
}

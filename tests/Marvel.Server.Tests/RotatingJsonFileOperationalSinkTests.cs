using Marvel.Observability;
using Xunit;

namespace Marvel.Server.Tests;

public sealed class RotatingJsonFileOperationalSinkTests
{
    [Fact]
    public void AWriteAfterDisposalFailsInsteadOfReopeningTheFile()
    {
        string root = Path.Combine(Path.GetTempPath(), "operational-" + Guid.NewGuid().ToString("N"));
        try
        {
            var sink = new RotatingJsonFileOperationalSink(root);
            sink.Write(Record());
            sink.Dispose();
            long length = new FileInfo(Path.Combine(root, "operational.jsonl")).Length;

            Assert.Throws<ObjectDisposedException>(() => sink.Write(Record()));
            Assert.Equal(length, new FileInfo(Path.Combine(root, "operational.jsonl")).Length);
            sink.Dispose();
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    private static OperationalRecord Record() => new(
        OperationalEventIds.RequestCompleted, "test", DateTimeOffset.UnixEpoch, 1, 0, "accepted");
}

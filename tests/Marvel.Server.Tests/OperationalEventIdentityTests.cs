using System.Reflection;
using Marvel.Observability;
using Marvel.Protocol;
using Xunit;

namespace Marvel.Server.Tests;

public sealed class OperationalEventIdentityTests : OperationalLoggingTestBase
{
    [Fact]
    public void EveryDeclaredEventSurvivesIncidentVerification()
    {
        string[] events = [.. typeof(OperationalEventIds).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)];
        var sink = new CollectingSink();
        var log = new OperationalLog(sink, "Marvel.Server");

        foreach (string eventId in events) log.Write(eventId, "accepted", requestId: "request", gameId: "game");
        log.Flush(TimeSpan.FromSeconds(2));

        Assert.Equal(events.Order(StringComparer.Ordinal), sink.Records
            .Select(record => OperationalJson.ReadVerified(OperationalJson.Serialize(record)).EventId)
            .Order(StringComparer.Ordinal));
    }

    [Fact]
    public void EveryProtocolOperationIsRecordedByItsOwnName()
    {
        Assert.All(EngineOperations.All, operation =>
            Assert.Equal(operation.Name, OperationalLog.SafeOperation(operation.Name)));
        Assert.Equal(EngineProtocol.Campaign, OperationalLog.SafeOperation(EngineProtocol.Campaign));
        Assert.Equal("unknown", OperationalLog.SafeOperation("not-an-operation"));
    }
}

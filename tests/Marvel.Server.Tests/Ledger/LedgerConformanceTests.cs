using Marvel.Tests;
using Xunit;

namespace Marvel.Server.Tests.Ledger;

/// <summary>
/// Holds a public <see cref="EngineHost"/> to the LedgerHistory model's
/// answers along every trace in the generated dataset
/// (models/tla/ledger/LedgerTraces.tla): after each request, the outcome and
/// the save's revision, cursor, edit frontier and unit statuses must be the
/// model's. The traces carry no rule authority; every property they check is
/// the ledger's own choice (docs/session-ledger.md).
/// </summary>
public sealed class LedgerConformanceTests
{
    private static readonly string DatasetPath =
        Path.Combine(RepositoryPaths.Root, "tests", "Marvel.Server.Tests", "Ledger", "Traces", "ledger-traces.ndjson");

    private static readonly Lazy<IReadOnlyList<string>> Lines = new(() => File.ReadAllLines(DatasetPath));
    private static readonly Lazy<IDurableGameFactory> Core = new(() => DatasetGameFactory.Load(RepositoryPaths.Root));

    public static TheoryData<int> Traces() => [.. Enumerable.Range(1, Lines.Value.Count)];

    [Theory]
    [MemberData(nameof(Traces))]
    public void TheHostAgreesWithTheModelAfterEveryRequest(int trace)
    {
        IReadOnlyList<LedgerTraceStep> steps = LedgerTraceStep.ReadTrace(Lines.Value[trace - 1]);
        var table = new LedgerTraceTable(Core.Value);
        for (int index = 0; index < steps.Count; index++)
        {
            LedgerTraceStep step = steps[index];
            LedgerObservation observed = table.Send(step);
            Assert.True(observed.Matches(step.Expect),
                $"trace {trace}, request {index + 1} ({step.Op} by seat {step.Seat}): the model expects {step.Expect}; the host gave {observed}");
        }
    }

    [Fact]
    public void TheDatasetHoldsTraces() => Assert.NotEmpty(Lines.Value);
}

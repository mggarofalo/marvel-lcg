using System.Text.Json;
using System.Text.Json.Serialization;

namespace Marvel.Server.Tests.Ledger;

/// <summary>
/// One request of a ledger trace, in the trace model's terms: seats count
/// from 1, units from 1 and cursors from 0, all after the scenario's setup.
/// </summary>
internal sealed record LedgerTraceStep(
    [property: JsonRequired] string Op,
    [property: JsonRequired] int Seat,
    [property: JsonRequired] bool Fresh,
    [property: JsonRequired] LedgerObservation Expect,
    bool? Exposes = null,
    bool? Complete = null,
    bool? Offered = null,
    int? Cursor = null,
    IReadOnlyList<int>? Order = null)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    /// <summary>Reads one dataset line: a JSON array of steps.</summary>
    public static IReadOnlyList<LedgerTraceStep> ReadTrace(string line) =>
        JsonSerializer.Deserialize<List<LedgerTraceStep>>(line, Options)
        ?? throw new InvalidDataException("a ledger trace line is null");
}

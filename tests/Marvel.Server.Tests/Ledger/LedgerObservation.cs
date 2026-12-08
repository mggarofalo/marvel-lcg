using System.Text.Json.Serialization;

namespace Marvel.Server.Tests.Ledger;

/// <summary>
/// What the conformance theory compares after each request, in the trace
/// model's terms: the outcome, and the revision, cursor, edit frontier and
/// unit statuses of the save.
/// </summary>
internal sealed record LedgerObservation(
    [property: JsonRequired] string Outcome,
    [property: JsonRequired] long Revision,
    [property: JsonRequired] int Cursor,
    [property: JsonRequired] int Frontier,
    [property: JsonRequired] IReadOnlyList<string> Units)
{
    /// <summary>Compares the unit list by value, which a record does not.</summary>
    public bool Matches(LedgerObservation other) =>
        Outcome == other.Outcome && Revision == other.Revision && Cursor == other.Cursor
        && Frontier == other.Frontier && Units.SequenceEqual(other.Units);

    public override string ToString() =>
        $"{Outcome} revision {Revision} cursor {Cursor} frontier {Frontier} units [{string.Join(", ", Units)}]";
}

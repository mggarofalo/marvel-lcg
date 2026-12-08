namespace Marvel.Server.Tests.Ledger;

/// <summary>
/// What a new root decision's unit does in the trace model: whether it
/// exposes information, and whether it completes or waits for a dependent
/// answer.
/// </summary>
internal readonly record struct LedgerUnitKind(bool Exposes, bool Complete);

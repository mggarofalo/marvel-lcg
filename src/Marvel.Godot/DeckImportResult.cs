namespace Marvel.Godot;

/// <summary>The kinds of ending a deck import can have.</summary>
internal enum DeckImportResult
{
    /// <summary>The editor closed, or a newer import replaced this one.</summary>
    Superseded,
    /// <summary>The import was cancelled or timed out.</summary>
    Cancelled,
    /// <summary>The open draft changed during the download.</summary>
    DraftChanged,
    /// <summary>A replacement draft arrived.</summary>
    Imported,
    /// <summary>The download or its parsing failed.</summary>
    Failed,
}

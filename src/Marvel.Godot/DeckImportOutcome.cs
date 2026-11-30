using Marvel.Client;

namespace Marvel.Godot;

/// <summary>How one deck import ended, from the editor's point of view.</summary>
internal sealed record DeckImportOutcome
{
    private DeckImportOutcome(DeckImportResult result, DeckDraft? draft = null, string? failure = null)
    {
        Result = result;
        Draft = draft;
        Failure = failure;
    }

    internal DeckImportResult Result { get; }

    /// <summary>The downloaded replacement; present only for <see cref="DeckImportResult.Imported"/>.</summary>
    internal DeckDraft? Draft { get; }

    /// <summary>Why the download failed; present only for <see cref="DeckImportResult.Failed"/>.</summary>
    internal string? Failure { get; }

    /// <summary>The editor closed, or a newer import replaced this one; report nothing.</summary>
    internal static DeckImportOutcome Superseded { get; } = new(DeckImportResult.Superseded);

    /// <summary>The import was cancelled or timed out.</summary>
    internal static DeckImportOutcome Cancelled { get; } = new(DeckImportResult.Cancelled);

    /// <summary>The open draft changed during the download, so it is kept.</summary>
    internal static DeckImportOutcome DraftChanged { get; } = new(DeckImportResult.DraftChanged);

    internal static DeckImportOutcome Imported(DeckDraft draft) => new(DeckImportResult.Imported, draft);

    internal static DeckImportOutcome Failed(string failure) => new(DeckImportResult.Failed, failure: failure);
}

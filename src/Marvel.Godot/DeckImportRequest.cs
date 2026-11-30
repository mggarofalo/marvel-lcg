using Marvel.Client;

namespace Marvel.Godot;

/// <summary>
/// The deck editor's one URL import. A newer import or the editor's closing cancels the
/// running one. A draft edited during the download is never replaced. These are client
/// product choices; the tabletop rules do not define deck acquisition.
/// </summary>
internal sealed class DeckImportRequest : IDisposable
{
    private readonly Func<string, CancellationToken, Task<DeckDraft>> import;
    private readonly CancellationToken lifetime;
    private CancellationTokenSource? attempt;
    private bool disposed;

    internal DeckImportRequest(Func<string, CancellationToken, Task<DeckDraft>> import, CancellationToken lifetime)
    {
        this.import = import;
        this.lifetime = lifetime;
    }

    /// <summary>Whether an import is running; the next commitment is Cancel rather than Fetch.</summary>
    internal bool Importing => attempt is not null;

    /// <summary>Asks the running import, if any, to stop.</summary>
    internal void Cancel() => attempt?.Cancel();

    /// <summary>Downloads one deck, superseding any earlier import.</summary>
    /// <param name="url">The deck's MarvelCDB address.</param>
    /// <param name="revision">The open draft's current revision, read at start and at completion.</param>
    internal async Task<DeckImportOutcome> RunAsync(string url, Func<long> revision)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        attempt?.Cancel();
        attempt?.Dispose();
        var mine = attempt = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
        long started = revision();
        try
        {
            var draft = await import(url, mine.Token);
            if (mine.IsCancellationRequested) return Finish(mine, DeckImportOutcome.Cancelled);
            return Finish(mine, started == revision() ? DeckImportOutcome.Imported(draft) : DeckImportOutcome.DraftChanged);
        }
        catch (OperationCanceledException) { return Finish(mine, DeckImportOutcome.Cancelled); }
        catch (Exception error) { return Finish(mine, DeckImportOutcome.Failed(error.Message)); }
    }

    private DeckImportOutcome Finish(CancellationTokenSource mine, DeckImportOutcome outcome)
    {
        if (disposed || lifetime.IsCancellationRequested) return DeckImportOutcome.Superseded;
        if (ReferenceEquals(mine, attempt))
        {
            attempt.Dispose();
            attempt = null;
        }
        return outcome;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        attempt?.Cancel();
        attempt?.Dispose();
        attempt = null;
    }
}

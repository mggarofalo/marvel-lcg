using Marvel.Client;

namespace Marvel.Godot;

/// <summary>
/// The published-deck browser's one search request. The first page also supplies the
/// search options, so the browser cannot filter until a page has loaded. Only the newest
/// attempt reports; an older one is cancelled and its outcome is dropped. These are client
/// product choices; the tabletop rules do not define deck discovery.
/// </summary>
internal sealed class PublishedDeckSearchRequest : IDisposable
{
    private readonly Func<IReadOnlyList<KeyValuePair<string, string>>, int, CancellationToken, Task<PublishedDeckPage>> search;
    private CancellationTokenSource? attempt;
    private bool disposed;

    internal PublishedDeckSearchRequest(
        Func<IReadOnlyList<KeyValuePair<string, string>>, int, CancellationToken, Task<PublishedDeckPage>> search) =>
        this.search = search;

    internal PublishedDeckSearchPhase Phase { get; private set; } = PublishedDeckSearchPhase.LoadingOptions;

    /// <summary>The latest page received; it stays selectable while a newer search loads or fails.</summary>
    internal PublishedDeckPage? Current { get; private set; }

    internal int Page { get; private set; } = 1;

    /// <summary>Why the latest attempt ended without a page.</summary>
    internal string? Failure { get; private set; }

    internal bool OptionsLoaded => Phase is not (PublishedDeckSearchPhase.LoadingOptions or PublishedDeckSearchPhase.OptionsUnavailable);

    internal bool CanPrevious => Phase == PublishedDeckSearchPhase.Showing && Page > 1;

    internal bool CanNext => Phase == PublishedDeckSearchPhase.Showing && Current!.HasNext;

    /// <summary>What pressing Search does now.</summary>
    internal PublishedDeckSearchPress Press => Phase switch
    {
        PublishedDeckSearchPhase.LoadingOptions => PublishedDeckSearchPress.Wait,
        PublishedDeckSearchPhase.OptionsUnavailable => PublishedDeckSearchPress.LoadOptions,
        _ => PublishedDeckSearchPress.Search,
    };

    /// <summary>Fetches one page, superseding any earlier attempt.</summary>
    internal async Task<PublishedDeckSearchOutcome> RunAsync(IReadOnlyList<KeyValuePair<string, string>> filters, int page)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        var older = attempt;
        var mine = attempt = new CancellationTokenSource();
        older?.Cancel();
        older?.Dispose();
        bool loadingOptions = !OptionsLoaded;
        Phase = loadingOptions ? PublishedDeckSearchPhase.LoadingOptions : PublishedDeckSearchPhase.Searching;
        Failure = null;
        try
        {
            var found = await search(filters, page, mine.Token);
            if (!IsCurrent(mine)) return PublishedDeckSearchOutcome.Superseded;
            Current = found;
            Page = page;
            Phase = PublishedDeckSearchPhase.Showing;
            return loadingOptions ? PublishedDeckSearchOutcome.OptionsLoaded : PublishedDeckSearchOutcome.Results;
        }
        catch (OperationCanceledException) { return Fail(mine, loadingOptions, "Search cancelled or timed out. Search again to retry."); }
        catch (Exception error) { return Fail(mine, loadingOptions, "Search failed: " + error.Message); }
    }

    private PublishedDeckSearchOutcome Fail(CancellationTokenSource mine, bool loadingOptions, string message)
    {
        if (!IsCurrent(mine)) return PublishedDeckSearchOutcome.Superseded;
        Failure = message;
        Phase = loadingOptions ? PublishedDeckSearchPhase.OptionsUnavailable : PublishedDeckSearchPhase.SearchFailed;
        return PublishedDeckSearchOutcome.Failed;
    }

    private bool IsCurrent(CancellationTokenSource mine) => !disposed && ReferenceEquals(mine, attempt);

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        attempt?.Cancel();
        attempt?.Dispose();
        attempt = null;
    }
}

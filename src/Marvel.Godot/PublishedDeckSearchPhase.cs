namespace Marvel.Godot;

/// <summary>Where the browser's search request stands.</summary>
internal enum PublishedDeckSearchPhase
{
    /// <summary>The first page, which carries the search options, is loading.</summary>
    LoadingOptions,
    /// <summary>The first page failed; there are no options to search with yet.</summary>
    OptionsUnavailable,
    /// <summary>Options are loaded and a page is loading.</summary>
    Searching,
    /// <summary>A page is on display.</summary>
    Showing,
    /// <summary>Options are loaded and the latest page failed.</summary>
    SearchFailed,
}

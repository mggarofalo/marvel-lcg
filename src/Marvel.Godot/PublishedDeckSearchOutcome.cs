namespace Marvel.Godot;

/// <summary>How one search attempt ended, from the browser's point of view.</summary>
internal enum PublishedDeckSearchOutcome
{
    /// <summary>A newer attempt or the browser's closing replaced this one; report nothing.</summary>
    Superseded,
    /// <summary>The first page arrived and carries the options to render.</summary>
    OptionsLoaded,
    /// <summary>A page arrived.</summary>
    Results,
    /// <summary>The attempt failed; <see cref="PublishedDeckSearchRequest.Failure"/> says why.</summary>
    Failed,
}

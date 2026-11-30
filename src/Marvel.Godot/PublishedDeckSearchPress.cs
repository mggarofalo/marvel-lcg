namespace Marvel.Godot;

/// <summary>What the Search button does in the current phase.</summary>
internal enum PublishedDeckSearchPress
{
    /// <summary>Options are still loading.</summary>
    Wait,
    /// <summary>Retry the first page, which loads the options.</summary>
    LoadOptions,
    /// <summary>Search with the chosen filters.</summary>
    Search,
}

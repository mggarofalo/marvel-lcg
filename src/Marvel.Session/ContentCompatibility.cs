namespace Marvel.Session;

/// <summary>Decides whether the content a save names is the content this runtime has loaded.</summary>
/// <remarks>
/// A save names only the sources its game used, so a source the save does not
/// name cannot refuse it. Every choice here is the engine's; no rule decides it.
/// </remarks>
internal static class ContentCompatibility
{
    /// <summary>Whether the save's record of the shipped datasets equals the runtime's.</summary>
    public static bool SameShipped(SessionCompatibility loaded, SessionCompatibility saved) =>
        saved.Content is { Count: > 0 } && saved.Content[0] == loaded.Shipped;

    /// <summary>Refuses a save that names a source this runtime does not have, or has with different files.</summary>
    public static void Require(SessionCompatibility loaded, SessionCompatibility saved)
    {
        if (saved.Content is not { Count: > 0 } || saved.Content[0] is not { } shipped)
        {
            throw new SessionSaveException("save compatibility does not match this engine and dataset");
        }

        RequireIdentity(loaded.Shipped.CardsSha256, shipped.CardsSha256, "cards_dataset_mismatch");
        RequireIdentity(loaded.Shipped.SetupSha256, shipped.SetupSha256, "setup_dataset_mismatch");
        RequireIdentity(loaded.Shipped.AbilitiesSha256, shipped.AbilitiesSha256, "abilities_dataset_mismatch");
        foreach (var source in saved.Content.Skip(1))
        {
            var present = loaded.Content.Skip(1).FirstOrDefault(candidate =>
                string.Equals(candidate.Source, source.Source, StringComparison.Ordinal));
            if (present is null)
            {
                throw new SessionCompatibilityException(
                    "content_missing", "save uses a content source this runtime has not loaded");
            }

            if (present != source)
            {
                throw new SessionCompatibilityException(
                    "content_changed", "save uses a content source whose files have changed");
            }
        }
    }

    private static void RequireIdentity(string? expected, string? actual, string category)
    {
        if (!string.Equals(expected, actual, StringComparison.Ordinal))
        {
            throw new SessionCompatibilityException(category, $"save compatibility differs for {category}");
        }
    }
}

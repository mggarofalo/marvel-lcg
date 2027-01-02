namespace Marvel.Session;

/// <summary>Structural validation of the content list a save records.</summary>
/// <remarks>
/// The shipped source comes first with all three files; every other source
/// follows once, in ordinal order of its id, with at least one file. The shape
/// is the engine's choice.
/// </remarks>
internal static class ContentIdentityValidation
{
    public static bool IsValid(IReadOnlyList<ContentSourceIdentity>? content)
    {
        if (content is not { Count: > 0 } || !IsShipped(content[0]))
        {
            return false;
        }

        string previous = "";
        foreach (var source in content.Skip(1))
        {
            if (!IsOther(source) || string.CompareOrdinal(previous, source.Source) >= 0)
            {
                return false;
            }

            previous = source.Source;
        }

        return true;
    }

    private static bool IsShipped(ContentSourceIdentity? source) =>
        source is { Source: ContentSourceIdentity.Shipped }
        && Sha256(source.CardsSha256) && Sha256(source.SetupSha256) && Sha256(source.AbilitiesSha256);

    private static bool IsOther(ContentSourceIdentity? source)
    {
        if (source is null || !SourceId(source.Source)
            || string.Equals(source.Source, ContentSourceIdentity.Shipped, StringComparison.Ordinal))
        {
            return false;
        }

        string?[] files = [source.CardsSha256, source.SetupSha256, source.AbilitiesSha256];
        return files.Any(file => file is not null) && files.All(file => file is null || Sha256(file));
    }

    private static bool SourceId(string? value) =>
        value is { Length: > 0 and <= 64 } && value[0] is >= 'a' and <= 'z' && value.All(character =>
            character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_');

    private static bool Sha256(string? value) =>
        value is { Length: 64 } && value.All(character =>
            character is (>= '0' and <= '9') or (>= 'a' and <= 'f'));
}

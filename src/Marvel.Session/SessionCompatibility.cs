using System.Text.Json.Serialization;

namespace Marvel.Session;

/// <summary>Replay identities selected by this engine build, and the content sources a game was dealt from.</summary>
/// <remarks>
/// <see cref="Content"/> lists the shipped source first, then every other source
/// in ordinal order of its id. A save lists the sources its own game used; a
/// runtime lists every source it has loaded.
/// </remarks>
public sealed record SessionCompatibility(
    [property: JsonRequired] string Application,
    [property: JsonRequired] string ReplayContract,
    [property: JsonRequired] string RngContract,
    [property: JsonRequired] string StateDigest,
    [property: JsonRequired] IReadOnlyList<ContentSourceIdentity> Content)
{
    /// <summary>The shipped source's fingerprints.</summary>
    [JsonIgnore]
    public ContentSourceIdentity Shipped => Content[0];

    /// <summary>These identities with only the named sources, and always the shipped one.</summary>
    public SessionCompatibility Using(IReadOnlySet<string> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        return this with
        {
            Content =
            [
                .. Content.Where((source, index) => index == 0 || sources.Contains(source.Source)),
            ],
        };
    }
}

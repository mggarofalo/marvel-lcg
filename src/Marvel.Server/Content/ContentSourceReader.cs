using System.Security.Cryptography;
using System.Text;
using Marvel.Session;

namespace Marvel.Server;

/// <summary>Reads the folders of a content root: one folder is one source of added content.</summary>
/// <remarks>
/// <para>
/// A folder's name is its source id: a lower-case letter followed by lower-case
/// letters, digits or <c>_</c>, and not <c>shipped</c>. Inside it the runtime
/// reads <c>setup.json</c> and <c>abilities.json</c>, in the shipped shapes,
/// and needs at least one. There is no manifest, version or load order. All
/// of this is the engine's choice; no rule decides it.
/// </para>
/// <para>
/// A folder that cannot be a source is refused by name, never skipped, so the
/// person who put it there is told. Files beside the folders are not content.
/// </para>
/// </remarks>
internal static class ContentSourceReader
{
    private const string Setup = "setup.json";
    private const string Abilities = "abilities.json";
    private const string Cards = "cards.json";

    /// <summary>Every folder of <paramref name="contentRoot"/>, in ordinal order of name, as a source or a refusal.</summary>
    /// <param name="contentRoot">The content root, or null for none. A root that does not exist holds nothing.</param>
    public static (IReadOnlyList<ContentSource> Sources, IReadOnlyList<RefusedContentSource> Refused) Read(
        string? contentRoot)
    {
        var sources = new List<ContentSource>();
        var refused = new List<RefusedContentSource>();
        if (contentRoot is null || !Directory.Exists(contentRoot))
        {
            return (sources, refused);
        }

        foreach (string folder in Directory.GetDirectories(contentRoot)
            .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal))
        {
            string id = Path.GetFileName(folder);
            try
            {
                sources.Add(ReadSource(id, folder));
            }
            catch (Exception failure) when (failure is ArgumentException or IOException or UnauthorizedAccessException)
            {
                refused.Add(new(id, failure.Message));
            }
        }

        return (sources, refused);
    }

    /// <summary>Whether a name can be a source id.</summary>
    public static bool IsSourceId(string id) =>
        id is { Length: > 0 and <= 64 } && id[0] is >= 'a' and <= 'z'
        && id.All(character => character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_')
        && !string.Equals(id, ContentSourceIdentity.Shipped, StringComparison.Ordinal);

    private static ContentSource ReadSource(string id, string folder)
    {
        if (!IsSourceId(id))
        {
            throw new ArgumentException(
                "the folder's name is not a source id: a lower-case letter followed by lower-case letters, "
                + "digits or '_', at most 64 characters, and not 'shipped'");
        }

        if (File.Exists(Path.Combine(folder, Cards)))
        {
            throw new ArgumentException("the folder has a cards.json, and this runtime does not read card rows from a content source");
        }

        byte[]? setup = ReadFile(folder, Setup);
        byte[]? abilities = ReadFile(folder, Abilities);
        if (setup is null && abilities is null)
        {
            throw new ArgumentException("the folder has neither a setup.json nor an abilities.json");
        }

        return new(id, new(id, null, Hash(setup), Hash(abilities)), Text(setup), Text(abilities));
    }

    private static byte[]? ReadFile(string folder, string name)
    {
        string path = Path.Combine(folder, name);
        return File.Exists(path) ? File.ReadAllBytes(path) : null;
    }

    private static string? Text(byte[]? bytes) => bytes is null ? null : Encoding.UTF8.GetString(bytes);

    private static string? Hash(byte[]? bytes) =>
        bytes is null ? null : Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
}

using System.Security.Cryptography;
using System.Text;
using Marvel.Session;

namespace Marvel.Server;

/// <summary>Reads the folders of a content root: one folder is one source of added content.</summary>
/// <remarks>
/// <para>
/// A folder's name is its source id: a lower-case letter followed by lower-case
/// letters, digits or <c>_</c>, and not <c>shipped</c>. Inside it the runtime
/// reads <c>cards.json</c>, <c>setup.json</c> and <c>abilities.json</c>, in
/// the shipped shapes, and needs at least one. There is no manifest, version
/// or load order. All of this is the engine's choice; no rule decides it.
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
    private const string Unreadable = "the folder could not be read";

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

        string[] folders;
        try
        {
            folders = Directory.GetDirectories(contentRoot);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // The root itself is the one thing that could not be read, so it is what is named.
            refused.Add(new(Path.GetFileName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(contentRoot))), Unreadable));
            return (sources, refused);
        }

        foreach (string folder in folders.OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal))
        {
            string id = Path.GetFileName(folder);
            try
            {
                sources.Add(ReadSource(id, folder));
            }
            catch (ArgumentException failure)
            {
                refused.Add(new(id, failure.Message));
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                // The system's own message names a local path, and a refusal is shown to clients.
                refused.Add(new(id, Unreadable));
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

        byte[]? cards = ReadFile(folder, Cards);
        byte[]? setup = ReadFile(folder, Setup);
        byte[]? abilities = ReadFile(folder, Abilities);
        if (cards is null && setup is null && abilities is null)
        {
            throw new ArgumentException("the folder has none of cards.json, setup.json and abilities.json");
        }

        return new(id, new(id, Hash(cards), Hash(setup), Hash(abilities)), Text(cards), Text(setup), Text(abilities));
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

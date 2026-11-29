using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Runtime.InteropServices;
using Marvel.Session;

namespace Marvel.Server;

/// <summary>Generation-based filesystem persistence with one atomic manifest switch.</summary>
public sealed class FileSessionStore : ISessionStore
{
    private const string Current = "current";
    private static readonly Encoding StrictUtf8 = new UTF8Encoding(
        encoderShouldEmitUTF8Identifier: false,
        throwOnInvalidBytes: true);
    private readonly string root;
    private readonly Action<string, string> publishManifest;

    /// <summary>Uses one private directory beneath the supplied server storage root.</summary>
    public FileSessionStore(string root)
        : this(root, (temporary, manifest) => DurableFiles.MoveDurably(temporary, manifest, overwrite: true))
    {
    }

    /// <summary>Publishes each manifest through <paramref name="publishManifest"/>, so tests can fault the commit point.</summary>
    internal FileSessionStore(string root, Action<string, string> publishManifest)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        ArgumentNullException.ThrowIfNull(publishManifest);
        this.root = Path.GetFullPath(root);
        this.publishManifest = publishManifest;
    }

    /// <inheritdoc />
    public IReadOnlyList<StoredSession> Load()
    {
        if (!Directory.Exists(root))
        {
            return [];
        }

        var loaded = new List<StoredSession>();
        foreach (string directory in Directory.EnumerateDirectories(root)
                     .OrderBy(path => path, StringComparer.Ordinal))
        {
            string storageId = Path.GetFileName(directory);
            if (ReservedDirectory(storageId))
            {
                continue;
            }

            RequireStorageId(storageId);
            string manifest = Path.Combine(directory, Current);
            if (!File.Exists(manifest))
            {
                continue;
            }

            string generation = ReadStrict(manifest).Trim();
            if (!ValidGeneration(generation))
            {
                throw new SessionSaveException(
                    $"session {storageId} has an invalid generation manifest");
            }

            SessionSave save = SessionSaveJson.Read(ReadStrict(
                Path.Combine(directory, generation + ".session.json")));
            IReadOnlyList<StoredAuthority> authorities = StoredAuthorityJson.Read(
                ReadStrict(Path.Combine(
                    directory, generation + ".authority.json")));
            var session = new StoredSession(save, authorities);
            StoredSessionJson.ValidateLoaded(session);
            if (!string.Equals(
                    storageId, session.Save.Session.StorageId, StringComparison.Ordinal))
            {
                throw new SessionSaveException(
                    $"session {storageId} generation names another storage id");
            }

            loaded.Add(session);
        }

        return loaded;
    }

    /// <inheritdoc />
    public IReadOnlyList<SessionLoadResult> LoadForRestore()
    {
        if (!Directory.Exists(root))
        {
            return [];
        }

        var results = new List<SessionLoadResult>();
        foreach (string directory in Directory.EnumerateDirectories(root)
                     .OrderBy(path => path, StringComparer.Ordinal))
        {
            string storageId = Path.GetFileName(directory);
            string? generation = null;
            try
            {
                if (ReservedDirectory(storageId))
                {
                    continue;
                }

                RequireStorageId(storageId);
                string manifest = Path.Combine(directory, Current);
                if (!File.Exists(manifest))
                {
                    continue;
                }

                generation = ReadStrict(manifest).Trim();
                if (!ValidGeneration(generation))
                {
                    throw new SessionSaveException(
                        $"session {storageId} has an invalid generation manifest");
                }

                SessionSave save = SessionSaveJson.Read(ReadStrict(
                    Path.Combine(directory, generation + ".session.json")));
                IReadOnlyList<StoredAuthority> authorities = StoredAuthorityJson.Read(
                    ReadStrict(Path.Combine(directory, generation + ".authority.json")));
                var session = new StoredSession(save, authorities);
                StoredSessionJson.ValidateLoaded(session);
                if (!string.Equals(
                        storageId, session.Save.Session.StorageId, StringComparison.Ordinal))
                {
                    throw new SessionSaveException(
                        $"session {storageId} generation names another storage id");
                }

                results.Add(new SessionLoadResult(session, storageId, null, generation));
            }
            catch (Exception failure) when (failure is IOException
                or UnauthorizedAccessException
                or JsonException
                or SessionSaveException)
            {
                results.Add(Unreadable(directory, storageId, generation));
            }
        }

        return results;
    }

    /// <inheritdoc />
    public string? Commit(StoredSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        string directory = PrepareDirectory(session.Save.Session.StorageId);
        using var lease = DurableFiles.AcquireWriterLease(directory);
        return CommitGeneration(session);
    }

    private static SessionLoadResult Unreadable(string directory, string storageId, string? generation)
    {
        string? valid = ValidGeneration(generation ?? string.Empty) ? generation : null;
        RefusedSchema? refused = valid is null ? null : SessionSchemaProbe.Read(directory, valid);
        return new SessionLoadResult(null, storageId, refused?.Category ?? "restore_failed", valid) { Refused = refused };
    }

    private string PrepareDirectory(string storageId)
    {
        RequireStorageId(storageId);
        DurableFiles.EnsurePrivateDirectory(root);
        string directory = Path.Combine(root, storageId);
        DurableFiles.EnsurePrivateDirectory(directory);
        return directory;
    }

    private string? CommitGeneration(StoredSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        string storageId = session.Save.Session.StorageId;
        RequireStorageId(storageId);
        string directory = Path.Combine(root, storageId);
        DurableFiles.EnsurePrivateDirectory(root);
        DurableFiles.EnsurePrivateDirectory(directory);
        DurableFiles.FlushDirectory(root);

        string manifest = Path.Combine(directory, Current);
        string? previous = File.Exists(manifest)
            ? ReadStrict(manifest).Trim()
            : null;
        if (previous is not null && !ValidGeneration(previous))
        {
            throw new SessionSaveException(
                $"session {storageId} has an invalid generation manifest");
        }

        string generation = Convert.ToHexString(RandomNumberGenerator.GetBytes(16))
            .ToLowerInvariant();
        _ = StoredSessionJson.Write(session);
        string finalSave = Path.Combine(directory, generation + ".session.json");
        string temporarySave = finalSave + ".tmp";
        WriteTextFlushed(temporarySave, SessionSaveJson.Write(session.Save));
        DurableFiles.MoveDurably(temporarySave, finalSave, overwrite: false);

        string finalAuthority = Path.Combine(directory, generation + ".authority.json");
        string temporaryAuthority = finalAuthority + ".tmp";
        WriteTextFlushed(
            temporaryAuthority,
            StoredAuthorityJson.Write(session.Authorities));
        DurableFiles.MoveDurably(temporaryAuthority, finalAuthority, overwrite: false);

        string temporaryManifest = Path.Combine(directory, ".current-" + generation + ".tmp");
        WriteTextFlushed(temporaryManifest, generation + "\n");
        PublishManifest(temporaryManifest, manifest);
        RemoveObsoleteGenerationsBestEffort(directory, generation, previous);
        return generation;
    }

    /// <summary>
    /// The commit point. Every earlier failure leaves the previous manifest
    /// authoritative, and so does a failed rename, which leaves its source in
    /// place. Once the source has moved, the new manifest may be the durable
    /// one, as when the directory flush after the rename fails, so the commit
    /// is reported as uncertain.
    /// </summary>
    private void PublishManifest(string temporaryManifest, string manifest)
    {
        try
        {
            publishManifest(temporaryManifest, manifest);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // File.Exists answers false when it cannot tell, which reports uncertainty.
            if (File.Exists(temporaryManifest))
            {
                throw;
            }

            throw new CommitUncertainException(failure);
        }
    }

    private static void WriteTextFlushed(string path, string value) =>
        DurableFiles.WriteFlushed(path, StrictUtf8.GetBytes(value));

    internal static string ReadStrict(string path)
    {
        try
        {
            return File.ReadAllText(path, StrictUtf8);
        }
        catch (DecoderFallbackException failure)
        {
            throw new SessionSaveException(
                $"stored session file {Path.GetFileName(path)} is not valid UTF-8",
                failure);
        }
    }

    private static void RemoveObsoleteGenerationsBestEffort(
        string directory,
        string current,
        string? previous)
    {
        try
        {
            foreach (string file in Directory.EnumerateFiles(directory))
            {
                string name = Path.GetFileName(file);
                int separator = name.IndexOf('.', StringComparison.Ordinal);
                if (separator != 32)
                {
                    continue;
                }

                string generation = name[..separator];
                if (ValidGeneration(generation)
                    && generation != current
                    && generation != previous)
                {
                    File.Delete(file);
                }
            }
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // The manifest is already durable. Obsolete generations are not
            // authority, so cleanup failure cannot turn a committed gameplay
            // command into a reported failure. A later commit tries again.
        }
    }

    private static bool ReservedDirectory(string storageId) => storageId == ".campaigns"
        || storageId.StartsWith(".creating-", StringComparison.Ordinal);

    private static void RequireStorageId(string value)
    {
        if (value.Length != 32 || value.Any(character =>
                character is not (>= '0' and <= '9') and not (>= 'a' and <= 'f')))
        {
            throw new SessionSaveException("session storage id is invalid");
        }
    }

    internal static bool ValidGeneration(string value) =>
        value.Length == 32 && value.All(character =>
            character is (>= '0' and <= '9') or (>= 'a' and <= 'f'));
}

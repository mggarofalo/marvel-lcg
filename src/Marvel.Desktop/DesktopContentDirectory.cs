namespace Marvel.Desktop;

/// <summary>Chooses the folder the embedded host reads added content from.</summary>
/// <remarks>
/// The normal location is beside the per-user save folder and outside the installed
/// application, so adding content never touches a signed bundle. A folder that does not
/// exist holds no content. The location and the override are this project's choices.
/// </remarks>
internal static class DesktopContentDirectory
{
    internal static string Resolve(string? configured = null)
    {
        configured ??= Environment.GetEnvironmentVariable("MARVEL_CONTENT_DIRECTORY");
        try
        {
            return Path.GetFullPath(string.IsNullOrEmpty(configured)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MarvelLCG", "Content")
                : configured);
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new DesktopStorageException(error);
        }
    }
}

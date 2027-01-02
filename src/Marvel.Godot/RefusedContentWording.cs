using Marvel.Protocol;

namespace Marvel.Godot;

/// <summary>How the setup screen says which folders of added content the game service did not load.</summary>
/// <remarks>
/// The service decides what loads and why; these words only frame its list. Every word here
/// is our choice; none of it is a rule.
/// </remarks>
internal static class RefusedContentWording
{
    /// <summary>The notice's heading: how many folders were left out.</summary>
    internal static string Heading(int count) => count == 1
        ? "1 content folder was not loaded"
        : $"{count} content folders were not loaded";

    /// <summary>One folder: its name, then the service's reason.</summary>
    internal static string Line(RefusedContent refused) => $"{refused.Source}: {refused.Reason}";

    /// <summary>What being left out means for this setup, and what to do about it.</summary>
    internal static string Consequence(int count) =>
        (count == 1 ? "Nothing from this folder is offered" : "Nothing from these folders is offered")
        + "; everything else is available. Content folders are read when the game starts, so restart after fixing one.";
}

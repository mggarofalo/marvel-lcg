namespace Marvel.Godot;

/// <summary>
/// The two offers the Complete Choices entry can carry instead of opening the editor: the accepted
/// next decision during prior-table playback, and resuming a set-aside local decision. Each slot is
/// cleared only by its owner; the accepted decision takes precedence while both exist.
/// </summary>
internal sealed class CompleteChoicesOffers<TOpen> where TOpen : class
{
    internal const string ResumeHeading = "Resume current choice";
    private (string Heading, TOpen Open)? accepted;
    private TOpen? resume;

    internal (string Heading, TOpen Open)? Current =>
        accepted ?? (resume is { } action ? (ResumeHeading, action) : null);

    internal void PresentAccepted(string heading, TOpen open) => accepted = (heading, open);
    internal void ClearAccepted() => accepted = null;
    internal void PresentResume(TOpen open) => resume = open;
    internal void ClearResume() => resume = null;
}

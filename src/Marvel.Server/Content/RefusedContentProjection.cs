using Marvel.Protocol;

namespace Marvel.Server;

/// <summary>What a setup answer says of the content sources the host did not load.</summary>
/// <remarks>
/// A reason is written for the person who owns the content folder, and a setup answer goes
/// to any client. So the answer keeps to the protocol's bounds, holds one line for each
/// source, and never carries the content root's path: wherever a reason names it, the
/// answer says "the content folder". The choices are this project's.
/// </remarks>
internal static class RefusedContentProjection
{
    private const string Elided = "...";

    /// <summary>The refused sources as a setup answer lists them.</summary>
    /// <param name="refused">The refused sources, in ordinal order of name.</param>
    /// <param name="contentRoot">The full path of the content root they were read from, or null.</param>
    internal static IReadOnlyList<RefusedContent> From(IReadOnlyList<RefusedContentSource> refused, string? contentRoot) =>
    [
        .. refused.Take(RefusedContent.MaximumListed).Select(item => new RefusedContent(
            Line(item.Source, RefusedContent.MaximumSource, contentRoot),
            Line(item.Reason, RefusedContent.MaximumReason, contentRoot))),
    ];

    private static string Line(string text, int maximum, string? contentRoot)
    {
        if (contentRoot is { Length: > 0 })
            text = text.Replace(contentRoot, "the content folder", StringComparison.OrdinalIgnoreCase);
        string line = new([.. text.Select(character => char.IsControl(character) ? ' ' : character)]);
        line = line.Trim();
        if (line.Length == 0) return "?";
        return line.Length <= maximum ? line : string.Concat(line.AsSpan(0, maximum - Elided.Length), Elided);
    }
}

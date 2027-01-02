namespace Marvel.Protocol;

/// <summary>One folder of added content the host did not load, and why.</summary>
/// <remarks>
/// The host reads content folders; a client only shows this list. The name is the folder's
/// name and the reason is the host's words, both bounded so that a response stays small and
/// carries one line for each. The bounds are protocol choices of this project.
/// </remarks>
/// <param name="Source">The folder's name.</param>
/// <param name="Reason">Why the host did not load it.</param>
public sealed record RefusedContent(string Source, string Reason)
{
    /// <summary>The most folders a setup answer lists.</summary>
    public const int MaximumListed = 64;

    /// <summary>The longest folder name a setup answer carries.</summary>
    public const int MaximumSource = 64;

    /// <summary>The longest reason a setup answer carries.</summary>
    public const int MaximumReason = 240;

    /// <summary>Whether a list is within the bounds a setup answer keeps to.</summary>
    public static bool Bounded(IReadOnlyList<RefusedContent>? refused) =>
        refused is { Count: <= MaximumListed } && refused.All(item =>
            item is { Source: { Length: > 0 and <= MaximumSource }, Reason: { Length: > 0 and <= MaximumReason } }
            && !item.Source.Any(char.IsControl) && !item.Reason.Any(char.IsControl));
}

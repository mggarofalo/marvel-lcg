namespace Marvel.Server;

/// <summary>A content source the runtime did not load, and why.</summary>
/// <param name="Source">The folder's name.</param>
/// <param name="Reason">What was wrong with it, in words for the person who put it there.</param>
public sealed record RefusedContentSource(string Source, string Reason);

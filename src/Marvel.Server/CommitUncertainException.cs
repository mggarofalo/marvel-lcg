namespace Marvel.Server;

/// <summary>A manifest publication failed at or after its rename, so the new generation may be the durable one.</summary>
/// <remarks>
/// A failure before the manifest rename leaves the prior generation
/// authoritative and is an ordinary <see cref="IOException"/>. This one is not:
/// the caller must stop changing the aggregate and let a restart read which
/// complete generation the manifest names, instead of claiming a rollback.
/// </remarks>
public sealed class CommitUncertainException : IOException
{
    /// <summary>Records an uncertain manifest publication without guessing which generation survived.</summary>
    public CommitUncertainException(Exception inner) : base("publication requires recovery", inner) { }
}

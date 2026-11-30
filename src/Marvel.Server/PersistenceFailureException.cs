namespace Marvel.Server;

/// <summary>A commit that failed, and whether it may nonetheless have reached disk.</summary>
internal sealed class PersistenceFailureException(Exception failure)
    : IOException("session persistence failed", failure)
{
    /// <summary>The manifest may name the new generation, so the change cannot be reported as not committed.</summary>
    public bool Uncertain { get; } = failure is CommitUncertainException;

    /// <summary>Whether <paramref name="failure"/> is a commit that may have reached disk.</summary>
    public static bool IsUncertain(Exception failure) =>
        failure is PersistenceFailureException { Uncertain: true };
}

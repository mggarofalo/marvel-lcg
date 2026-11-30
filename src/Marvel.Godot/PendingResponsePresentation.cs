namespace Marvel.Godot;

/// <summary>
/// The staged-response lifecycle: idle, or one staged response held together with its commitment.
/// A response is staged by <see cref="Begin"/> and leaves that state exactly once, by
/// <see cref="Complete"/> (its commitment runs) or <see cref="Cancel"/> (a newer authority replaces it).
/// </summary>
internal sealed class PendingResponsePresentation<TResponse> where TResponse : class
{
    private (TResponse Response, Action Commit)? staged;
    internal int Generation { get; private set; }
    internal bool Pending => staged is not null;
    internal TResponse? Staged => staged?.Response;

    internal int Begin(TResponse response, Action commit)
    {
        Cancel();
        staged = (response, commit);
        return Generation;
    }

    internal void Cancel()
    {
        Generation++;
        staged = null;
    }

    internal bool Complete(int generation)
    {
        if (generation != Generation || staged is not { } current) return false;
        staged = null;
        current.Commit();
        return true;
    }
}

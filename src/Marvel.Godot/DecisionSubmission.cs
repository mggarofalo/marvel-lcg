namespace Marvel.Godot;

/// <summary>
/// The one owner of whether the rendered prompt may still be answered. A prompt revision accepts one
/// sent decision; independently, an outstanding operation or staged playback holds every answer.
/// Renderers and draft-mutation checks read <see cref="Locked"/> and nothing else.
/// </summary>
internal sealed class DecisionSubmission
{
    private long? revision;
    private bool sent;
    private bool held;

    internal bool Locked => sent || held;

    internal void Render(long currentRevision)
    {
        if (revision != currentRevision)
        {
            revision = currentRevision;
            sent = false;
        }
    }

    internal bool TrySubmit(long currentRevision)
    {
        if (revision != currentRevision || Locked)
        {
            return false;
        }

        sent = true;
        return true;
    }

    internal void AllowRetry(long currentRevision)
    {
        if (revision == currentRevision)
        {
            sent = false;
        }
    }

    internal void AuthoritativeSynchronization(long currentRevision) =>
        AllowRetry(currentRevision);

    internal void Hold(bool value) => held = value;
}

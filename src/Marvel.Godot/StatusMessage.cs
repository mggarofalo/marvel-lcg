using Marvel.Client;

namespace Marvel.Godot;

/// <summary>One main status line: its words and the tone they are read in, never one without the other.</summary>
internal readonly record struct StatusMessage(string Text, StatusTone Tone)
{
    /// <summary>No status; the line is hidden.</summary>
    internal static StatusMessage None { get; } = new(string.Empty, StatusTone.Ordinary);

    /// <summary>Information, such as guidance or a completed local action.</summary>
    internal static StatusMessage Notice(string text) => new(text, StatusTone.Ordinary);

    /// <summary>A local action that failed.</summary>
    internal static StatusMessage Alert(string text) => new(text, StatusTone.Danger);

    /// <summary>
    /// The line for one table state. A staged accepted response reads as resolving until it settles,
    /// unless the table state is adverse: a failure is never masked by playback.
    /// </summary>
    internal static StatusMessage For(GameProgressPresentation progress, bool responseStaged)
    {
        ArgumentNullException.ThrowIfNull(progress);
        bool adverse = GameProgressKindTraits.Of(progress.Kind).Adverse;
        if (responseStaged && !adverse) return Notice("RESOLVING");
        return new(progress.Status, adverse ? StatusTone.Danger : StatusTone.Ordinary);
    }

    /// <summary>
    /// A local notice over a standing table status. An adverse table status keeps its words and its
    /// warning, and the notice follows it; any other table status gives way to the notice.
    /// </summary>
    /// <remarks>Our presentation choice: a completed local action never hides a failure that still locks the table.</remarks>
    internal static StatusMessage Over(StatusMessage table, StatusMessage notice) =>
        table.Tone == StatusTone.Danger && !string.IsNullOrWhiteSpace(table.Text)
            ? new(table.Text + "  ·  " + notice.Text, StatusTone.Danger)
            : notice;
}

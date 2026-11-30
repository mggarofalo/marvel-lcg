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

    /// <summary>The line for one table state; a staged accepted response reads as resolving until it settles.</summary>
    internal static StatusMessage For(GameProgressPresentation progress, bool responseStaged)
    {
        ArgumentNullException.ThrowIfNull(progress);
        if (responseStaged) return Notice("RESOLVING");
        return new(progress.Status,
            GameProgressKindTraits.Of(progress.Kind).Adverse ? StatusTone.Danger : StatusTone.Ordinary);
    }
}

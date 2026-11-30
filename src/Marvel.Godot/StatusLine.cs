using Godot;

namespace Marvel.Godot;

/// <summary>The one writer of the main status line: it sets the words and their tone together.</summary>
/// <remarks>Whether the line has room on screen stays with the layout; this owner only reveals or hides it on request.</remarks>
internal sealed class StatusLine(Label text, PanelContainer panel)
{
    /// <summary>The message the line shows.</summary>
    internal StatusMessage Current { get; private set; } = StatusMessage.Notice(text.Text);

    // The table state the line last reported; a local notice is shown over it, never in place of a warning.
    private StatusMessage table = StatusMessage.None;

    /// <summary>Whether the line has anything to say.</summary>
    internal bool HasText => !string.IsNullOrWhiteSpace(Current.Text);

    /// <summary>Shows or hides the line without changing what it says.</summary>
    internal bool Visible
    {
        set => panel.Visible = value;
    }

    /// <summary>Reports the table's state, which later local notices are shown over.</summary>
    internal void ShowTable(StatusMessage message)
    {
        Apply(message);
        table = message;
    }

    /// <summary>Reports a completed or failed local action over the table's standing state.</summary>
    internal void Notify(StatusMessage notice) => Apply(StatusMessage.Over(table, notice));

    /// <summary>Replaces the message and forgets the table state, leaving visibility to the layout.</summary>
    internal void Show(StatusMessage message)
    {
        Apply(message);
        table = StatusMessage.None;
    }

    private void Apply(StatusMessage message)
    {
        Current = message;
        text.Text = message.Text;
        bool danger = message.Tone == StatusTone.Danger;
        text.ThemeTypeVariation = danger ? GodotThemeVariations.DangerText : GodotThemeVariations.StatusText;
        panel.ThemeTypeVariation = danger ? GodotThemeVariations.DangerStatusPanel : GodotThemeVariations.StatusPanel;
    }

    /// <summary>Replaces the message and makes sure the line is on screen.</summary>
    internal void Reveal(StatusMessage message)
    {
        Show(message);
        panel.Visible = true;
    }

    /// <summary>Empties the line and hides it.</summary>
    internal void Clear()
    {
        Show(StatusMessage.None);
        panel.Visible = false;
    }
}

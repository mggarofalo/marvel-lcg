using Godot;

namespace Marvel.Godot;

/// <summary>The one writer of the main status line: it sets the words and their tone together.</summary>
/// <remarks>Whether the line has room on screen stays with the layout; this owner only reveals or hides it on request.</remarks>
internal sealed class StatusLine(Label text, PanelContainer panel)
{
    /// <summary>The message the line shows.</summary>
    internal StatusMessage Current { get; private set; } = StatusMessage.Notice(text.Text);

    /// <summary>Whether the line has anything to say.</summary>
    internal bool HasText => !string.IsNullOrWhiteSpace(Current.Text);

    /// <summary>Shows or hides the line without changing what it says.</summary>
    internal bool Visible
    {
        set => panel.Visible = value;
    }

    /// <summary>Replaces the message, leaving visibility to the layout.</summary>
    internal void Show(StatusMessage message)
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

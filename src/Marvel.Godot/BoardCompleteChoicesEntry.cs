using Godot;

namespace Marvel.Godot;

/// <summary>
/// One decision entry. During prior-table playback it opens the accepted next decision; after a local
/// decision is set aside it resumes that choice. The two offers are separate slots, each cleared only by
/// its owner, and the accepted decision takes precedence while both exist.
/// </summary>
internal sealed class BoardCompleteChoicesEntry(Func<bool> isCurrent)
{
    private Button? entry;
    private Action<Control>? open;
    private (string Heading, Action<Control> Open)? accepted;
    private Action<Control>? resume;
    private bool opened;
    private bool available;
    private string restingVariation = string.Empty;
    private string disclosureLabel = "All choices";
    private const string ResumeHeading = "Resume current choice";

    private (string Heading, Action<Control> Open)? Offer =>
        accepted ?? (resume is { } action ? (ResumeHeading, action) : null);

    internal void Register(Button button)
    {
        entry = button;
        disclosureLabel = button.Text;
        button.Pressed += () => Open(button);
    }

    internal void Bind(Action<Control> action) => open = action;

    internal void Open(Control source)
    {
        if (!InteractionControl.IsUsable(source)) return;
        if (Offer is { } offer) offer.Open(source);
        else if (isCurrent()) open?.Invoke(source);
    }

    internal void SetOpen(bool value, bool hasDraft)
    {
        opened = value;
        available = hasDraft;
        Refresh();
    }

    internal void PresentAccepted(string heading, Action<Control> action)
    {
        accepted = (heading, action);
        Present();
    }

    internal void ClearAccepted()
    {
        accepted = null;
        Present();
    }

    internal void PresentResume(Action<Control> action)
    {
        resume = action;
        Present();
    }

    internal void ClearResume()
    {
        resume = null;
        Present();
    }

    private void Present()
    {
        if (!InteractionControl.IsUsable(entry)) return;
        bool offering = entry!.HasMeta("accepted_decision_entry");
        if (Offer is { } offer)
        {
            if (!offering) restingVariation = entry.ThemeTypeVariation;
            SetVariation(GodotThemeVariations.ChoiceButton);
            entry.Text = offer.Heading;
            entry.SetMeta("accepted_decision_entry", true);
        }
        else
        {
            if (offering) SetVariation(restingVariation);
            entry.Text = disclosureLabel;
            entry.RemoveMeta("accepted_decision_entry");
        }
        entry.AccessibilityName = entry.Text;
        Refresh();
    }

    private void Refresh()
    {
        if (InteractionControl.IsUsable(entry))
            entry!.Disabled = opened || !available && Offer is null;
    }

    private void SetVariation(string variation)
    {
        entry!.ThemeTypeVariation = variation;
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
            entry.RemoveThemeStyleboxOverride(state);
        TableCompactButtonStyle.Apply(entry);
    }
}

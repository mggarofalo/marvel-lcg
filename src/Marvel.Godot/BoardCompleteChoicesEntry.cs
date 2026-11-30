using Godot;

namespace Marvel.Godot;

/// <summary>One decision entry, which carries its <see cref="CompleteChoicesOffers{TOpen}"/> when one exists.</summary>
internal sealed class BoardCompleteChoicesEntry(Func<bool> isCurrent)
{
    private Button? entry;
    private Action<Control>? open;
    private readonly CompleteChoicesOffers<Action<Control>> offers = new();
    private bool opened;
    private bool available;
    private string restingVariation = string.Empty;
    private string disclosureLabel = "All choices";
    private (string Heading, Action<Control> Open)? Offer => offers.Current;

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
        offers.PresentAccepted(heading, action);
        Present();
    }

    internal void ClearAccepted()
    {
        offers.ClearAccepted();
        Present();
    }

    internal void PresentResume(Action<Control> action)
    {
        offers.PresentResume(action);
        Present();
    }

    internal void ClearResume()
    {
        offers.ClearResume();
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

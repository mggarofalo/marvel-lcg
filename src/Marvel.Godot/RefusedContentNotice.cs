using Godot;
using Marvel.Protocol;

namespace Marvel.Godot;

/// <summary>A read-only list on the setup sheet of the content folders the game service did not load.</summary>
/// <remarks>
/// It is shown only while a table is being created and only when the service refused a
/// folder. Each folder's name and reason is on the sheet itself, never behind a hover.
/// </remarks>
internal static class RefusedContentNotice
{
    internal const string NodeName = "RefusedContent";

    /// <summary>Shows the service's list on the setup sheet, or hides the notice when there is nothing to say.</summary>
    internal static void Refresh(Main main, VBoxContainer fields)
    {
        IReadOnlyList<RefusedContent> refused = main.setupChoices?.RefusedContent ?? [];
        VBoxContainer notice = Ensure(fields);
        notice.Visible = refused.Count > 0 && !main.joining;
        if (!notice.Visible) return;
        notice.GetNode<Label>("Heading").Text = RefusedContentWording.Heading(refused.Count);
        notice.GetNode<Label>("Folders").Text = string.Join("\n", refused.Select(RefusedContentWording.Line));
        notice.GetNode<Label>("Consequence").Text = RefusedContentWording.Consequence(refused.Count);
    }

    private static VBoxContainer Ensure(VBoxContainer fields)
    {
        if (fields.GetNodeOrNull<VBoxContainer>(NodeName) is { } existing) return existing;
        var notice = new VBoxContainer { Name = NodeName, Visible = false };
        notice.AddChild(Text("Heading", GodotThemeVariations.DangerText));
        notice.AddChild(Text("Folders", GodotThemeVariations.Body));
        notice.AddChild(Text("Consequence", GodotThemeVariations.BodyMuted));
        fields.AddChild(notice);
        return notice;
    }

    private static Label Text(string name, string variation) => new()
    {
        Name = name, ThemeTypeVariation = variation, AutowrapMode = TextServer.AutowrapMode.WordSmart,
        SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
    };
}

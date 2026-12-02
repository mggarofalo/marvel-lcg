using Godot;
using Marvel.View;

namespace Marvel.Godot;

/// <summary>Renders spatial deck piles and bounded drawers without interpreting their contents.</summary>
internal sealed class SpatialTablePileRenderer(
    Control surface,
    BoardRenderResult result,
    InterfaceScale scale,
    ICardArtProvider? art,
    bool openingMulligan)
{
    internal bool Render(IReadOnlyList<BoardAreaPresentation> areas, string zone, Rect2 rect)
    {
        BoardAreaPresentation? area = areas.FirstOrDefault(candidate => candidate.Zone == zone);
        if (area is null)
        {
            return false;
        }
        TabletopAreaObject pile = TabletopAreaObject.From(area);
        var panel = PilePanel($"Pile{area.Id}", rect, $"{area.Title}. {area.Context}");
        Button inspect = InspectButton(pile);
        inspect.Pressed += () => TabletopPileInspector.Show(inspect, pile, result, scale, art);
        panel.AddChild(inspect);
        surface.AddChild(panel);
        if (pile.Count > 0) PileMaterialDepth.Add(surface, panel);
        PileFaceStyle.ApplyFrame(panel);
        PileFaceStyle.Apply(inspect);
        if (area.Zone.Contains("Discard", StringComparison.Ordinal) && pile.Top is { } top)
            result.TrackPreviewOnly(inspect, top);
        if (openingMulligan && area.Zone == "DiscardPile")
        {
            result.RegisterMulliganDiscard(panel);
        }
        return true;
    }

    /// <summary>A named pile; a stacked one puts its count above its kind, for a narrow upright pile.</summary>
    internal void RenderNamed(BoardAreaPresentation area, Rect2 rect, string title, bool stacked = false)
    {
        var pile = TabletopAreaObject.From(area);
        var panel = PilePanel($"Pile{area.Id}", rect, title);
        var inspect = InspectButton(pile);
        inspect.Text = PileWording.NamedFace(PileWording.Kind(area.Zone), pile.Count, stacked);
        inspect.AccessibilityName = PileWording.Named(title, pile.Count);
        inspect.TooltipText = inspect.AccessibilityName;
        inspect.Pressed += () => TabletopPileInspector.Show(inspect, pile, result, scale, art);
        panel.AddChild(inspect);
        surface.AddChild(panel);
        PileFaceStyle.ApplyFrame(panel);
        PileFaceStyle.Apply(inspect);
        if (area.Zone.Contains("Discard", StringComparison.Ordinal) && pile.Top is { } top)
            result.TrackPreviewOnly(inspect, top);
    }

    private static Button InspectButton(TabletopAreaObject pile)
    {
        BoardAreaPresentation area = pile.Area;
        string kind = PileWording.Kind(area.Zone);
        var inspect = new Button
        {
            Name = $"InspectPile{area.Id}",
            Text = pile.Count == 0 ? PileWording.EmptyFace(kind) : $"{PileGlyph(area.Zone)}\n{pile.Count}\n{kind}",
            ClipText = true,
            AccessibilityName = TabletopAreaNames.Title(area.Title),
            Disabled = pile.InspectionOrder.Count == 0,
            TooltipText = pile.Count == 0 ? "Empty pile." : pile.InspectionOrder.Count == 0
                ? PileWording.Concealed(pile.Count)
                : $"Inspect {area.Title.ToLowerInvariant()}, top card first.",
        };
        return inspect;
    }

    internal void RenderEmpty(string name, string text, Rect2 rect, bool mulliganDiscard)
    {
        var panel = PilePanel(
            $"PileEmpty{name}",
            rect,
            mulliganDiscard
                ? "Drop an opening-hand card here to select it for replacement."
                : "Empty pile.");
        var face = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            ThemeTypeVariation = GodotThemeVariations.Caption,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        panel.AddChild(face);
        surface.AddChild(panel);
        PileFaceStyle.ApplyFrame(panel);
        PileFaceStyle.Apply(face);
        if (mulliganDiscard)
        {
            result.RegisterMulliganDiscard(panel);
        }
    }

    internal void RenderOverflow(IReadOnlyList<BoardAreaPresentation> areas, Rect2 slot)
    {
        if (areas.Count == 0) return;
        var drawer = new MenuButton
        {
            Name = "InspectOtherRegions", Text = "Other piles",
            FocusMode = Control.FocusModeEnum.All,
            TooltipText = "Inspect other areas and their visible contents.",
            Position = slot.Position, Size = slot.Size,
            ClipText = true, ZIndex = 30,
        };
        PopupMenu menu = drawer.GetPopup();
        for (int index = 0; index < areas.Count; index++)
        {
            BoardAreaPresentation area = areas[index];
            menu.AddItem($"{area.Title} · {PileWording.Compact(TabletopAreaObject.From(area).Count)}", index);
        }
        menu.IdPressed += id => TabletopPileInspector.Show(drawer,
            TabletopAreaObject.From(areas[(int)id]), result, scale, art);
        surface.AddChild(drawer);
    }

    internal void RenderRegion(IReadOnlyList<BoardAreaPresentation> areas, string zone, Rect2 slot,
        CardControl? host = null)
    {
        BoardCardPresentation[] cards = [.. areas.SelectMany(SpatialTableZones.Current)];
        var drawer = new MenuButton
        {
            Name = $"InspectRegion{zone}",
            Text = $"{TabletopAreaNames.Region(zone)}\n{cards.Length}",
            TooltipText = "Inspect a card and use its offered actions through the current draft.",
            Position = slot.Position, Size = slot.Size,
            ClipText = false, ZIndex = 30, Flat = false,
            AccessibilityName = PileWording.Named($"Inspect {TabletopAreaNames.Region(zone)}", cards.Length),
            CustomMinimumSize = new Vector2(0, 44),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            ThemeTypeVariation = GodotThemeVariations.ChoiceButton,
        };
        drawer.AddThemeFontSizeOverride("font_size", 14);
        TabletopInspectionMenu.Bind(drawer, areas, result, scale, art);
        if (host is null) surface.AddChild(drawer);
        else
        {
            drawer.Position = Vector2.Zero;
            drawer.ZAsRelative = true;
            drawer.ZIndex = 0;
            SpatialCardSidecar.For(host).AddChild(drawer);
            Callable.From(() => SpatialCardSidecar.Place(host)).CallDeferred();
        }
    }

    private static PanelContainer PilePanel(string name, Rect2 rect, string tooltip) => new()
    {
        Name = name,
        Position = rect.Position,
        Size = rect.Size,
        CustomMinimumSize = rect.Size,
        ThemeTypeVariation = GodotThemeVariations.SpatialPile,
        TooltipText = tooltip,
        ZIndex = 6,
    };

    private static string PileGlyph(string zone) =>
        zone.Contains("Discard", StringComparison.Ordinal) ? "▱" : "▰";

}

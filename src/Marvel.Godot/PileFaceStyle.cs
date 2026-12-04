using Godot;

namespace Marvel.Godot;

/// <summary>Fits a pile's face inside the pile: padded on every side and centred by its ink.</summary>
/// <remarks>
/// Godot centres text by its line box, ascent over descent. Barlow's ascent (1.0 em) leaves more
/// room above its capitals (0.70 em) than its descent (0.2 em) leaves below the baseline, so a
/// line-box-centred face sits low. The face's top and bottom margins move it up by half that
/// difference. The cap height is the pinned Barlow fonts' OS/2 <c>sCapHeight</c> (700 of 1000
/// units). A pile face keeps the table's fixed 14px compact type at every interface scale, so its
/// padding is that type's: the design system's extra-small spacing at 100%. Both are our choices.
/// </remarks>
internal static class PileFaceStyle
{
    internal const float CapHeightEm = 0.70f;

    // Pile faces share the table's 14px compact type.
    private const int FontSize = 14;
    internal static readonly int Padding = VisualSystem.Spacing(InterfaceScale.Percent100).ExtraSmall;
    private static readonly string[] ButtonStates = ["normal", "hover", "pressed", "hover_pressed", "disabled"];

    /// <summary>Pads the pile's own frame like its face.</summary>
    internal static void ApplyFrame(PanelContainer pile)
    {
        int pad = Padding;
        using var style = (StyleBox)pile.GetThemeStylebox("panel").Duplicate();
        style.ContentMarginLeft = style.ContentMarginRight = pad;
        style.ContentMarginTop = style.ContentMarginBottom = pad;
        pile.AddThemeStyleboxOverride("panel", style);
    }

    internal static void Apply(Button face)
    {
        face.AddThemeFontSizeOverride("font_size", FontSize);
        float shift = OpticalShift(face.GetThemeFont("font"), FontSize);
        int pad = Padding;
        foreach (string state in ButtonStates)
        {
            // The button retains the native resource; the owned wrapper is temporary.
            using var style = (StyleBox)face.GetThemeStylebox(state).Duplicate();
            Pad(style, Border(style) + pad, pad, shift);
            face.AddThemeStyleboxOverride(state, style);
        }
    }

    internal static void Apply(Label face)
    {
        float shift = OpticalShift(face.GetThemeFont("font"), face.GetThemeFontSize("font_size"));
        int pad = Padding;
        using var style = new StyleBoxEmpty();
        Pad(style, pad, pad, shift);
        face.AddThemeStyleboxOverride("normal", style);
    }

    /// <summary>How far line-box centring sets capitals below the centre of their line.</summary>
    internal static float OpticalShift(Font font, int size) =>
        (font.GetAscent(size) - font.GetDescent(size) - CapHeightEm * size) / 2;

    private static void Pad(StyleBox style, float horizontal, float vertical, float shift)
    {
        style.ContentMarginLeft = style.ContentMarginRight = horizontal;
        style.ContentMarginTop = vertical - shift;
        style.ContentMarginBottom = vertical + shift;
    }

    private static int Border(StyleBox style) => style is StyleBoxFlat flat
        ? Math.Max(flat.BorderWidthLeft, flat.BorderWidthRight) : 0;
}

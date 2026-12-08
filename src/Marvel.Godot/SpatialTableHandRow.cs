using Godot;
using Marvel.View;

namespace Marvel.Godot;

/// <summary>Builds the physical table's hand row: its drop area, its caption and the opening-hand stage.</summary>
internal static class SpatialTableHandRow
{
    internal static void Add(Main main, BoardRenderResult result, Control surface,
        AstraTableGeometry geometry, DisplayedSeatSelection selection, bool openingHand)
    {
        var handArea = new Control { Name = "HandDropArea", Position = geometry.Hand.Position,
            Size = geometry.Hand.Size, MouseFilter = Control.MouseFilterEnum.Ignore };
        surface.AddChild(handArea);
        TableCanvasReflow.AnchorBottom(surface, handArea);
        result.RegisterHandArea(handArea, selection.ExpandedSeat, geometry.HandCard);
        Label caption = AddHandCaption(surface, geometry, Caption(main.boardPresentation!, selection, openingHand));
        if (openingHand)
        {
            AddMulliganStage(main, result, surface, geometry, caption);
        }
    }

    /// <summary>Names whose hand the row shows, what this viewer may see of it, and who owes the decision.</summary>
    /// <remarks>
    /// The counts come from the visibility-filtered presentation: a card concealed from this viewer
    /// is counted, never named. When another seat owes the pending decision, the caption says so,
    /// because this row then shows the expanded seat's hand rather than the deciding seat's. Both seats
    /// carry their public seat name, the one the decision controls use, so a seat has one name on the table.
    /// </remarks>
    internal static string Caption(BoardPresentation board, DisplayedSeatSelection selection, bool openingHand)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(selection);
        int seat = selection.ExpandedSeat;
        string heading = $"{board.SeatName(seat)}'s {(openingHand ? "opening hand" : "hand")}";
        string answering = selection.PromptOwner is { } owner && !selection.ExpandsPromptOwner
            ? $" · {board.SeatName(owner)} is answering"
            : string.Empty;
        return $"{heading} · {Counts(board, seat)}{answering}";
    }

    // What this viewer may see of the seat's hand: the visible count, then any concealed count.
    private static string Counts(BoardPresentation board, int seat)
    {
        BoardAreaPresentation? hand = board.Areas.FirstOrDefault(area => area.Zone == "HandsArea" && area.Seat == seat);
        int visible = hand?.Cards.Where(card => !card.Concealed).Sum(card => card.Count) ?? 0;
        int concealed = hand?.Cards.Where(card => card.Concealed).Sum(card => card.Count) ?? 0;
        return concealed > 0 ? $"{visible} · {concealed} concealed" : $"{visible}";
    }

    // Placement is ours: the hand caption and the staged-redraw column share the hand row's left
    // edge, so the column starts below the caption and the staged cards never cover it.
    private static void AddMulliganStage(Main main, BoardRenderResult result, Control surface,
        AstraTableGeometry geometry, Label caption)
    {
        float top = caption.Position.Y + caption.GetCombinedMinimumSize().Y + 6;
        var stage = new Control { Name = "MulliganStage", Position = new Vector2(caption.Position.X, top),
            Size = new Vector2(geometry.Hand.Position.X - 14 - caption.Position.X, geometry.Hand.End.Y - top),
            MouseFilter = Control.MouseFilterEnum.Ignore };
        stage.AddChild(Chip.Create("MulliganStageLabel", TableWording.StagedForRedraw, null, main.interfaceScale));
        surface.AddChild(stage);
        TableCanvasReflow.AnchorBottom(surface, stage);
        result.RegisterMulliganStage(stage);
    }

    private static Label AddHandCaption(Control surface, AstraTableGeometry geometry, string text)
    {
        float left = geometry.PlayerMat.Position.X + 22;
        float top = geometry.Hand.Position.Y + 12;
        var caption = new Label
        {
            Name = "SpatialHandHeading",
            Text = text,
            Position = new Vector2(left, top),
            ThemeTypeVariation = GodotThemeVariations.Caption,
            ZIndex = 60,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        surface.AddChild(caption);
        TableCanvasReflow.AnchorBottom(surface, caption);
        return caption;
    }
}

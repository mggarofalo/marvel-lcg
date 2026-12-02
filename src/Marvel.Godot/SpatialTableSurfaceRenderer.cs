using Godot;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.View;

namespace Marvel.Godot;

/// <summary>Builds the supported desktop route as one stable physical-table scene graph.</summary>
internal static class SpatialTableSurfaceRenderer
{
    internal static BoardRenderResult Render(
        Main main,
        DisplayedSeatSelection selection,
        Action<int> switchSeat,
        Prompt? prompt,
        BoardRenderResult? previous)
    {
        using var faces = new BoardCardFaceReuse(previous);
        Prepare(main);
        AstraTableGeometry geometry = Geometry(main, selection, prompt);
        TableCanvasSurface surface = CreateSurface(main, geometry);
        var result = new BoardRenderResult(main.boardPresentation);
        surface.Reflow = new TableCanvasReflow(surface, result);
        AddMats(surface, result, geometry, selection);
        RenderObjects(main, result, surface, geometry, selection, prompt, faces);
        AddSeats(surface, geometry, main.boardPresentation!, selection, switchSeat);
        surface.SetMeta("spatial_table_grammar", "astra-far-to-near-v1");
        surface.SetMeta("expanded_seat", selection.ExpandedSeat);
        return result;
    }

    private static void Prepare(Main main)
    {
        TabletopPileInspector.Close();
        BoardActionChoiceSurface.Close();
        CardContextMenu.Close();
        BoardRenderCleanup.Clear(main.boardAreas);
        BoardRenderCleanup.Clear(main.handRail);
        main.GetNode<PanelContainer>("Margin/Shell/Content/Play/Board/HandShelf").Visible = false;
    }

    private static AstraTableGeometry Geometry(Main main, DisplayedSeatSelection selection, Prompt? prompt)
    {
        Vector2 viewport = main.GetViewportRect().Size;
        bool expanded = main.invitationOffer.Visible;
        float reserved = CardPaymentWorkspaceLayout.Active(main)
            ? Math.Max(CardPaymentWorkspaceLayout.Width(viewport),
                expanded ? TableHistoryDrawer.ExpandedWidth(main) : 0) + 40
            : expanded ? TableHistoryDrawer.ExpandedWidth(main) + 40 : 56;
        float width = Math.Max(expanded ? 920 : 1060, viewport.X - reserved);
        float height = TableCanvasBounds.Height(main);
        return ActivityGeometry(new(width, height), main.interfaceScale, main.boardPresentation!,
            selection.ExpandedSeat, Context(main, prompt));
    }

    internal static AstraTableGeometry ActivityGeometry(Vector2 size, InterfaceScale scale,
        BoardPresentation board, int seat, IReadOnlyList<BoardCardPresentation> context) =>
        new(size.X, size.Y, scale >= InterfaceScale.Percent130,
            HasRevealingCard: board.Areas.Any(area => SpatialTableZones.IsResolving(area)
                && SpatialTableZones.Current(area).Length > 0) || context.Count > 0,
            PhysicalCardSize: PhysicalCardSize(board, scale, size.Y, context),
            HasSeatSummaries: board.PlayerSummaries.Count > 1,
            HasSourceTableau: CardSourceGroups.Controlled(board.Areas, seat).Length > 0)
        {
            HasEncounterGroups = board.EncounterGroups.Count > 0,
            HasGameAreas = GameAreaTableProjection.From(board, seat)?.Separated == true,
            HasEngagedEnemies = board.Areas.Any(area => area.Zone == "EngagedEnemiesArea" && area.Seat == seat
                && SpatialTableZones.Current(area).Length > 0),
            HasAllies = board.Areas.Any(area => area.Zone == "AlliesArea" && area.Seat == seat && area.Cards.Count > 0),
            ReadingScale = scale,
        };

    private static IReadOnlyList<BoardCardPresentation> Context(Main main, Prompt? prompt) =>
        DecisionContextCards.MissingFromTable(prompt is null || main.boardController.PresentedGame?.World is null ? null
            : PromptPresentation.From(prompt, main.boardController.PresentedGame.World), main.boardPresentation!);

    private static Vector2 PhysicalCardSize(BoardPresentation board, InterfaceScale scale, float height, IReadOnlyList<BoardCardPresentation> context)
    {
        IEnumerable<BoardCardPresentation> cards = board.Areas
            .Where(area => area.Zone != "HandsArea")
            .SelectMany(SpatialTableZones.Current);
        InterfaceScale cardScale = SpatialCardMetrics.TableScale(scale, height);
        Vector2 installed = SpatialCardMetrics.Envelope(cards, CardDisplaySize.Board, cardScale);
        Vector2 revealing = SpatialCardMetrics.Envelope(board.Areas
            .Where(SpatialTableZones.IsResolving).SelectMany(SpatialTableZones.Current).Concat(context),
            CardDisplaySize.Hand, cardScale);
        return context.Count > 0 || board.Areas.Any(area => SpatialTableZones.IsResolving(area) && SpatialTableZones.Current(area).Length > 0)
            ? new Vector2(Math.Max(installed.X, revealing.X), Math.Max(installed.Y, revealing.Y)) : installed;
    }

    private static TableCanvasSurface CreateSurface(Main main, AstraTableGeometry geometry)
    {
        var surface = new TableCanvasSurface
        {
            Name = "AstraTableSurface",
            Size = new Vector2(geometry.Width, geometry.Height),
            CustomMinimumSize = new Vector2(geometry.Width, geometry.Height),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Pass,
        };
        main.boardAreas.AddChild(surface);
        TableCanvasBounds.Observe(main, surface);
        TableMaterialLighting.Add(surface);
        return surface;
    }

    private static void AddMats(
        Control surface,
        BoardRenderResult result,
        AstraTableGeometry geometry,
        DisplayedSeatSelection selection)
    {
        AddMat(surface, "VillainTable", geometry.VillainMat,
            GodotThemeVariations.SpatialVillainMat, "Villain's play area");
        PanelContainer playerMat = AddMat(surface, "PlayerTable", geometry.PlayerMat,
            GodotThemeVariations.SpatialPlayerMat,
            $"Player {selection.ExpandedSeat + 1}");
        result.RegisterDropTarget(selection.ExpandedSeat, playerMat);
        TableCanvasReflow.Grow(surface, playerMat);
        TableCanvasReflow.MoveMiddle(surface, playerMat);
        AddConfrontationSeam(surface, geometry, selection.ExpandedSeat);
    }

    private static void RenderObjects(
        Main main,
        BoardRenderResult result,
        Control surface,
        AstraTableGeometry geometry,
        DisplayedSeatSelection selection,
        Prompt? prompt, BoardCardFaceReuse faces)
    {
        BoardPresentation board = main.boardPresentation!;
        BoardAreaPresentation[] scenario = Lane(board, "scenario");
        BoardAreaPresentation[] player = Lane(board, $"player-{selection.ExpandedSeat}");
        InterfaceScale cardScale = SpatialCardMetrics.TableScale(main.interfaceScale, geometry.Height);
        var objects = new SpatialTableObjectRenderer(
            surface, result, geometry, new SpatialCardFactory(cardScale, main.art, faces, main.interfaceScale),
            MulliganPrompt.IsOpening(prompt));
        var handArea = new Control { Name = "HandDropArea", Position = geometry.Hand.Position,
            Size = geometry.Hand.Size, MouseFilter = Control.MouseFilterEnum.Ignore };
        surface.AddChild(handArea);
        TableCanvasReflow.AnchorBottom(surface, handArea);
        int handSeat = prompt?.Player ?? selection.ExpandedSeat;
        result.RegisterHandArea(handArea, handSeat, geometry.HandCard);
        Label caption = AddHandCaption(surface, geometry, board, handSeat, prompt);
        if (MulliganPrompt.IsOpening(prompt))
        {
            AddMulliganStage(main, result, surface, geometry, caption);
        }
        BoardAreaPresentation[] separated = RenderScenarioTable(objects, surface, geometry, board, scenario, player,
            selection.ExpandedSeat);
        objects.RenderRevealing(board.Areas, Context(main, prompt));
        objects.RenderPlayer(player);
        PendingEncounterIndicator.Add(surface, geometry.PendingEncounters,
            board.PendingEncounterCount(selection.ExpandedSeat), selection.ExpandedSeat);
        objects.RenderHosted([.. scenario.Concat(player).Concat(separated)]);
        objects.RenderHand(board.Areas.FirstOrDefault(area =>
            area.Zone == "HandsArea" && area.Seat == handSeat));
        objects.RenderOverflow([.. scenario.Concat(player).Concat(Lane(board, "other"))]);

        SpatialTableContextRenderer.Add(surface, result, geometry, main.boardController.PresentedGame?.World, prompt);
    }

    private static PanelContainer AddMat(
        Control surface,
        string name,
        Rect2 rect,
        string variation,
        string caption)
    {
        var mat = new PanelContainer
        {
            Name = name,
            Position = rect.Position,
            Size = rect.Size,
            CustomMinimumSize = rect.Size,
            ThemeTypeVariation = variation,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = 0,
        };
        surface.AddChild(mat);
        MatMaterialHighlight.Attach(mat, variation == GodotThemeVariations.SpatialVillainMat
            ? VisualSystem.Palette.Danger : VisualSystem.Palette.Legal);
        return mat;
    }

    private static void AddConfrontationSeam(
        Control surface, AstraTableGeometry geometry, int expandedSeat)
    {
        Rect2 villain = geometry.VillainMat;
        Rect2 player = geometry.PlayerMat;
        var seam = new HSeparator
        {
            Name = "ConfrontationAxis",
            Position = new Vector2(villain.Position.X + villain.Size.X * 0.36f, villain.End.Y + 10),
            Size = new Vector2(villain.Size.X * 0.42f, 1),
            ZIndex = 3,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        surface.AddChild(seam);
        surface.AccessibilityDescription = $"Expanded player {expandedSeat + 1} tableau; engaged enemies are on the far right.";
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

    private static Label AddHandCaption(
        Control surface,
        AstraTableGeometry geometry,
        BoardPresentation board,
        int seat,
        Prompt? prompt)
    {
        BoardAreaPresentation? hand = board.Areas.FirstOrDefault(area =>
            area.Zone == "HandsArea" && area.Seat == seat);
        int visible = hand?.Cards.Where(card => !card.Concealed).Sum(card => card.Count) ?? 0;
        int concealed = hand?.Cards.Where(card => card.Concealed).Sum(card => card.Count) ?? 0;
        string heading = MulliganPrompt.IsOpening(prompt)
            ? $"Player {seat + 1} opening hand"
            : $"Player {seat + 1} hand";
        float left = geometry.PlayerMat.Position.X + 22;
        float top = geometry.Hand.Position.Y + 12;
        var caption = new Label
        {
            Name = "SpatialHandHeading",
            Text = $"{heading} · {visible}" + (concealed > 0 ? $" · {concealed} concealed" : string.Empty),
            Position = new Vector2(left, top),
            ThemeTypeVariation = GodotThemeVariations.Caption,
            ZIndex = 60,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        surface.AddChild(caption);
        TableCanvasReflow.AnchorBottom(surface, caption);
        return caption;
    }

    private static void AddSeats(
        Control surface,
        AstraTableGeometry geometry,
        BoardPresentation board,
        DisplayedSeatSelection selection,
        Action<int> switchSeat)
    {
        if (board.PlayerSummaries.Count < 2)
        {
            return;
        }
        Control seats = MulliganSeatStripRenderer.CreateCompact(board, selection, switchSeat, geometry.ReadingScale);
        seats.Name = "SpatialSeatSummaries";
        seats.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var viewport = new ScrollContainer { Name = "SeatSummaryViewport", Position = geometry.SeatStrip.Position.Round(),
            Size = geometry.SeatStrip.Size.Floor(), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto, FollowFocus = true, ZIndex = 24 };
        viewport.AddChild(seats);
        surface.AddChild(viewport);
        SeatRailOverflow.Add(surface, viewport, seats, geometry.ReadingScale);
    }

    // A separated table replaces the single villain mat with game-area columns; it returns the
    // other seats' areas whose attachments travel with their placed villains and schemes. The columns
    // reserve room for exactly the attachments RenderHosted hangs from those areas.
    private static BoardAreaPresentation[] RenderScenarioTable(SpatialTableObjectRenderer objects, Control surface,
        AstraTableGeometry geometry, BoardPresentation board, BoardAreaPresentation[] scenario,
        BoardAreaPresentation[] player, int seat)
    {
        GameAreaTable? areas = GameAreaTableProjection.From(board, seat);
        if (areas is { Separated: true })
        {
            BoardAreaPresentation[] hosts = GameAreaHosts(board, seat);
            objects.RenderGameAreas(board, areas, [.. scenario, .. player, .. hosts]);
            return hosts;
        }
        objects.RenderScenario(scenario, board.EncounterGroups);
        if (areas is not null) GameAreaTableChrome.AddBanner(surface, geometry, areas);
        return [];
    }

    // Another seat's game-area villains and schemes sit in its lane; their attachments travel with them.
    private static BoardAreaPresentation[] GameAreaHosts(BoardPresentation board, int seat) => [.. board.Areas
        .Where(area => area.Seat >= 0 && area.Seat != seat && area.Host < 0
            && (area.Zone is "VillainArea" or "MainSchemesArea" || SpatialTableZones.IsEncounterSupport(area)))];

    private static BoardAreaPresentation[] Lane(BoardPresentation board, string key) => [.. board.Lanes
        .Where(lane => lane.Key == key)
        .SelectMany(lane => lane.Areas)];

}

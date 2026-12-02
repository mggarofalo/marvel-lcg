using Marvel.Godot;
using Marvel.View;
using Xunit;

namespace Marvel.Godot.Tests;

public sealed class SpatialTableHandRowTests
{
    [Fact]
    public void InspectedSeatsHandNamesItsOwnSeatCountsWhatIsConcealedAndNamesTheDecidingSeat()
    {
        var inspecting = new DisplayedSeatSelection(ExpandedSeat: 1, ActivePlayer: 0, PromptOwner: 0,
            ViewedPrivateSeat: 0, PublicFocusSeat: 0);

        string caption = SpatialTableHandRow.Caption(Hand(seat: 1, visible: 0, concealed: 6), inspecting,
            openingHand: false);

        Assert.Equal("Player 2 hand · 0 · 6 concealed · Player 1 is answering", caption);
    }

    [Fact]
    public void DecidingSeatsOpeningHandCarriesNoRedirect()
    {
        var deciding = new DisplayedSeatSelection(ExpandedSeat: 1, ActivePlayer: 0, PromptOwner: 1,
            ViewedPrivateSeat: 1, PublicFocusSeat: 0);

        string caption = SpatialTableHandRow.Caption(Hand(seat: 1, visible: 6, concealed: 0), deciding,
            openingHand: true);

        Assert.Equal("Player 2 opening hand · 6", caption);
    }

    [Fact]
    public void WithoutAPendingDecisionTheHandNamesOnlyItsSeat()
    {
        var idle = new DisplayedSeatSelection(ExpandedSeat: 0, ActivePlayer: 0, PromptOwner: null,
            ViewedPrivateSeat: 0, PublicFocusSeat: 0);

        Assert.Equal("Player 1 hand · 0", SpatialTableHandRow.Caption(null, idle, openingHand: false));
    }

    private static BoardAreaPresentation Hand(int seat, int visible, int concealed) =>
        new(7, "Hand", string.Empty,
        [
            .. Enumerable.Range(0, visible).Select(index =>
                new BoardCardPresentation(100 + index, 1, false, $"Card {index}", "", "Event", "", [])),
            .. concealed > 0 ? [new BoardCardPresentation(null, concealed, true, "", "", "", "", [])] : Array.Empty<BoardCardPresentation>(),
        ], [])
        {
            Zone = "HandsArea",
            Seat = seat,
        };
}

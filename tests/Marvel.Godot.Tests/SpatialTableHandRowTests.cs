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

        string caption = SpatialTableHandRow.Caption(Board(Hand(seat: 1, visible: 0, concealed: 6)), inspecting,
            openingHand: false);

        Assert.Equal("Captain Marvel's hand · 0 · 6 concealed · Spider-Man is answering", caption);
    }

    [Fact]
    public void DecidingSeatsOpeningHandCarriesNoRedirect()
    {
        var deciding = new DisplayedSeatSelection(ExpandedSeat: 1, ActivePlayer: 0, PromptOwner: 1,
            ViewedPrivateSeat: 1, PublicFocusSeat: 0);

        string caption = SpatialTableHandRow.Caption(Board(Hand(seat: 1, visible: 6, concealed: 0)), deciding,
            openingHand: true);

        Assert.Equal("Captain Marvel's opening hand · 6", caption);
    }

    [Fact]
    public void WithoutAPendingDecisionTheHandNamesOnlyItsSeat()
    {
        var idle = new DisplayedSeatSelection(ExpandedSeat: 0, ActivePlayer: 0, PromptOwner: null,
            ViewedPrivateSeat: 0, PublicFocusSeat: 0);

        Assert.Equal("Spider-Man's hand · 0", SpatialTableHandRow.Caption(Board(), idle, openingHand: false));
    }

    [Fact]
    public void ASeatTheSnapshotDoesNotNameFallsBackToItsNumber()
    {
        var idle = new DisplayedSeatSelection(ExpandedSeat: 2, ActivePlayer: 0, PromptOwner: null,
            ViewedPrivateSeat: 0, PublicFocusSeat: 0);

        Assert.Equal("Player 3's hand · 0", SpatialTableHandRow.Caption(Board(), idle, openingHand: false));
    }

    private static BoardPresentation Board(params BoardAreaPresentation[] areas) => new(areas)
    {
        Players = [new PlayerDescriptor(0, "Spider-Man", false), new PlayerDescriptor(1, "Captain Marvel", false)],
    };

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

namespace Marvel.Godot;

/// <summary>One expanded player workspace and the distinct authoritative roles shown beside it.</summary>
internal sealed record DisplayedSeatSelection(
    int ExpandedSeat,
    int? ActivePlayer,
    int? PromptOwner,
    int? ViewedPrivateSeat,
    int? PublicFocusSeat,
    int? FirstPlayer = null)
{
    /// <summary>Whether the expanded workspace is the seat that owes the pending decision.</summary>
    /// <remarks>
    /// The hand row always belongs to the expanded seat, so the deciding seat's hand and its
    /// decision-only table affordances appear only while that seat is the one expanded.
    /// </remarks>
    internal bool ExpandsPromptOwner => PromptOwner == ExpandedSeat;

    /// <summary>Whether a seat owes the pending decision while another seat's workspace is expanded.</summary>
    /// <remarks>The table's decision controls then name the deciding seat beside the expanded seat's hand.</remarks>
    internal bool ShowsAnotherSeatThanPromptOwner => PromptOwner is not null && !ExpandsPromptOwner;
}

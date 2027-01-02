using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>One pending choice of where a support or an upgrade put into play enters.</summary>
/// <remarks>The places are read from the board when the step asks, never stored.</remarks>
public sealed record PlacedEntryOperation : AgendaOperation
{
    /// <summary>The step that asks where the card enters. The spelling is ours.</summary>
    public const string Step = "ChooseEntryPlacement";

    internal PlacedEntryOperation(PlacedEntryRequest request)
    {
        Request = request;
        Incarnation = request.Card.Incarnation;
        Area = request.Card.Area.Id;
    }

    internal PlacedEntryRequest Request { get; }
    internal int Incarnation { get; }
    internal int Area { get; }

    /// <summary>Whether this is still the exact card that waited to enter.</summary>
    internal bool MatchesPending => Request.Card.Incarnation == Incarnation && Request.Card.Area.Id == Area;

    /// <inheritdoc/>
    public override string What => Step;
    /// <inheritdoc/>
    private protected override AgendaProcedureKind ProcedureOwner => AgendaProcedureKind.PlayerAction;
}

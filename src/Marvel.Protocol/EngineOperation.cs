namespace Marvel.Protocol;

/// <summary>One protocol operation: the request fields it carries and what an accepted answer reports.</summary>
/// <param name="Name">The operation's wire name.</param>
/// <param name="Required">Fields that must be present and well formed.</param>
/// <param name="Permitted">Fields that may be present in addition to <paramref name="Required"/>.</param>
/// <param name="Replays">Whether an accepted request verifies a replayed candidate before it commits.</param>
/// <param name="AnswersWithRevision">Whether an accepted response reports the table revision it leaves.</param>
public sealed record EngineOperation(
    string Name,
    RequestFields Required,
    RequestFields Permitted,
    bool Replays = false,
    bool AnswersWithRevision = false)
{
    /// <summary>Whether the operation creates or redeems authority through an entry recovery claim.</summary>
    public bool ClaimsEntry => Required.HasFlag(RequestFields.Entry);

    /// <summary>Whether <paramref name="request"/> carries exactly this operation's fields, each well formed.</summary>
    public bool Admits(EngineRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequestFields present = Present(request);
        return (present & Required) == Required
            && (present & ~(Required | Permitted)) == RequestFields.None
            && WellFormed(request, Required);
    }

    private static readonly (RequestFields Field, Func<EngineRequest, object?> Value)[] Fields =
    [
        (RequestFields.Capability, request => request.Capability),
        (RequestFields.Game, request => request.Game),
        (RequestFields.Decision, request => request.Decision),
        (RequestFields.Viewer, request => request.Viewer),
        (RequestFields.ExpectedRevision, request => request.ExpectedRevision),
        (RequestFields.Cursor, request => request.Cursor),
        (RequestFields.Order, request => request.Order),
        (RequestFields.Entry, request => request.Entry),
        (RequestFields.Deck, request => request.Deck),
        (RequestFields.Campaign, request => request.Campaign),
        (RequestFields.Seat, request => request.Seat),
    ];

    private static RequestFields Present(EngineRequest request) => Fields
        .Where(item => item.Value(request) is not null)
        .Aggregate(RequestFields.None, (present, item) => present | item.Field);

    // The protocol's choice: a revision, cursor or seat counts table positions and is never
    // negative, and a reorder that names fewer than two units changes nothing.
    private static bool WellFormed(EngineRequest request, RequestFields required) =>
        (!required.HasFlag(RequestFields.ExpectedRevision) || request.ExpectedRevision >= 0)
        && (!required.HasFlag(RequestFields.Cursor) || request.Cursor >= 0)
        && (!required.HasFlag(RequestFields.Seat) || request.Seat >= 0)
        && (!required.HasFlag(RequestFields.Order) || request.Order!.Count >= 2);
}

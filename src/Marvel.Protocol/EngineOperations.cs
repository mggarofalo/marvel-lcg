namespace Marvel.Protocol;

/// <summary>The one table of protocol operations, read by the host, its transports and its observers.</summary>
public static class EngineOperations
{
    private const RequestFields Authority = RequestFields.Capability;

    /// <summary>Every operation the protocol defines.</summary>
    public static IReadOnlyList<EngineOperation> All { get; } =
    [
        new(EngineProtocol.Setup, RequestFields.None, RequestFields.None),
        new(EngineProtocol.Decks, RequestFields.None, RequestFields.Deck),
        new(EngineProtocol.Open, RequestFields.Game | RequestFields.Entry, RequestFields.Viewer,
            AnswersWithRevision: true),
        new(EngineProtocol.Attach, RequestFields.Entry, Authority, AnswersWithRevision: true),
        new(EngineProtocol.Sync, RequestFields.None, Authority, AnswersWithRevision: true),
        new(EngineProtocol.Resolve, RequestFields.Decision | RequestFields.ExpectedRevision, Authority,
            Replays: true, AnswersWithRevision: true),
        new(EngineProtocol.Undo, RequestFields.ExpectedRevision | RequestFields.Cursor, Authority,
            Replays: true, AnswersWithRevision: true),
        new(EngineProtocol.Redo, RequestFields.ExpectedRevision | RequestFields.Cursor, Authority,
            Replays: true, AnswersWithRevision: true),
        new(EngineProtocol.Reorder, RequestFields.ExpectedRevision | RequestFields.Order, Authority,
            Replays: true, AnswersWithRevision: true),
        new(EngineProtocol.Close, RequestFields.ExpectedRevision, Authority),
        new(EngineProtocol.Invitations, RequestFields.None, Authority),
        new(EngineProtocol.Withdraw, RequestFields.Seat, Authority),
        new(EngineProtocol.Campaign, RequestFields.Campaign,
            Authority | RequestFields.Viewer | RequestFields.ExpectedRevision | RequestFields.Entry),
    ];

    /// <summary>The operation named <paramref name="name"/>, if the protocol defines one.</summary>
    public static EngineOperation? Find(string? name) =>
        All.FirstOrDefault(operation => string.Equals(operation.Name, name, StringComparison.Ordinal));

    /// <summary>Whether <paramref name="request"/> carries exactly the fields its own operation defines.</summary>
    public static bool Admits(EngineRequest request) =>
        Find(request?.Operation) is { } operation && operation.Admits(request!);
}

using Marvel.Protocol;
using Marvel.Rules.Campaign;
using Marvel.Session;
namespace Marvel.Server;

/// <summary>Restricts a campaign attempt's game to what the campaign has not yet recorded.</summary>
/// <remarks>
/// Campaign choice: once the campaign records an attempt's result, by leaving
/// play or by moving to a later attempt, that attempt is sealed. Its table can
/// still be read, joined and left, and its invitations withdrawn, but no decision or history change reaches it,
/// because none could change what the campaign already recorded.
/// </remarks>
internal static class CampaignGameHistory
{
    internal static EngineResponse Project(StoredCampaign campaign, EngineResponse response)
    {
        if (response.History is not { } history) return response;
        var attempt = Attempt(campaign, response.GameId);
        var proof = Proof(campaign, attempt);
        bool sealedAttempt = Sealed(campaign, attempt);
        int[] undo = sealedAttempt ? [] : history.Undo.Where(cursor => cursor >= proof.Cursor).ToArray();
        return response with { History = history with { Undo = undo,
            Redo = sealedAttempt ? [] : history.Redo,
            UndoStatus = undo.Length == 0 && history.Undo.Count > 0 ? HistoryUndoStatus.ProtectedHistory : history.UndoStatus } };
    }

    /// <summary>The refusal for a request a campaign attempt cannot accept, if any.</summary>
    internal static EngineResponse? Refusal(StoredCampaign campaign, EngineRequest request)
    {
        if (request.Operation is EngineProtocol.Attach or EngineProtocol.Sync or EngineProtocol.Close
            or EngineProtocol.Invitations or EngineProtocol.Withdraw) return null;
        var attempt = Attempt(campaign, request.GameId);
        if (Sealed(campaign, attempt))
            return request.Operation == EngineProtocol.Resolve
                ? CampaignHost.Failure(request, "campaign_attempt_sealed", "The campaign has already recorded this attempt's result.")
                : Protected(request);
        if (request.Operation is not (EngineProtocol.Undo or EngineProtocol.Redo or EngineProtocol.Reorder)) return null;
        int boundary = Proof(campaign, attempt).Cursor;
        bool allowed = request.Cursor is { } cursor ? cursor >= boundary
            : request.Order is { } order && order.Take(boundary).SequenceEqual(Enumerable.Range(0, boundary));
        return allowed ? null : Protected(request);
    }

    private static EngineResponse Protected(EngineRequest request) =>
        CampaignHost.Failure(request, "campaign_history_protected", "That history crosses a committed campaign consequence.");

    private static SessionSave Attempt(StoredCampaign campaign, string gameId) =>
        campaign.Save.Attempts.Single(item => item.Session.Label == gameId);

    private static bool Sealed(StoredCampaign campaign, SessionSave attempt) =>
        campaign.Save.State.Phase != CampaignPhase.Playing
        || campaign.Save.State.Attempt != attempt.Setup.Campaign!.Attempt;

    private static SessionSave Proof(StoredCampaign campaign, SessionSave attempt)
    {
        int ordinal = attempt.Setup.Campaign!.Attempt;
        return campaign.Save.Journal.Last(entry => entry.Proof?.Setup.Campaign?.Attempt == ordinal).Proof!;
    }
}

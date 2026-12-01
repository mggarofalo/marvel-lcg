using Marvel.Protocol;

namespace Marvel.Client;

/// <summary>What the client can prove about one request to withdraw a pending seat invitation.</summary>
public sealed record ClientWithdrawalResult(ClientMutationDisposition Disposition, ClientStartupError? Error)
{
    /// <summary>Whether the service durably withdrew the invitation.</summary>
    public bool Withdrawn => Disposition == ClientMutationDisposition.Accepted;

    /// <summary>Whether the service holds no pending invitation to the seat: it was redeemed or already withdrawn.</summary>
    public bool NoLongerPending => Disposition == ClientMutationDisposition.Rejected
        && Error?.Code == EngineErrorCodes.InvitationNotPending;
}

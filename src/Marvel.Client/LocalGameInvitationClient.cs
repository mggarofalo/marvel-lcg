using Marvel.Protocol;
using Marvel.Transport;

using static Marvel.Client.ClientResponseValidation;

namespace Marvel.Client;

/// <summary>Owns the table owner's reads and withdrawals of its pending seat invitations.</summary>
internal static class LocalGameInvitationClient
{
    internal const string WithdrawRequestId = "local-withdraw";
    internal const string InvitationsRequestId = "local-invitations";

    /// <summary>Reads the pending seats once; a read changes nothing, so a failure is only reported.</summary>
    internal static async ValueTask<ClientInvitationsResult> ReadPendingAsync(
        this LocalGameClient client, ClientSession session, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (SessionError(session) is { } sessionFailure) return new(null, sessionFailure);
        try
        {
            string requestId = client.NextRequestId(InvitationsRequestId);
            EngineResponse response = await client.transport.ExchangeAsync(
                EngineRequest.ReadInvitations(requestId, session.GameId, session.Capability),
                cancellationToken).ConfigureAwait(false);
            if (EnvelopeError(response, requestId, session.GameId) is { } envelope) return new(null, envelope);
            if (response.Error is { } error)
                return new(null, Complete(error) ? Error(error.Code, error.Message)
                    : Error("invalid_response", "The game service returned an incomplete error."));
            return ValidPendingSeats(response.PendingInvitations)
                ? new(response.PendingInvitations, null)
                : new(null, Error("invalid_response", "The game service did not say which invitations are pending."));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return new(null, Error(ClientErrorCodes.TransportUnavailable,
                "The pending invitations could not be read."));
        }
    }

    // Our choice: a pending list names distinct, non-negative seats in ascending order, as the service sends it.
    internal static bool ValidPendingSeats(IReadOnlyList<int>? seats) =>
        seats is not null && seats.All(seat => seat >= 0) && seats.Zip(seats.Skip(1)).All(pair => pair.First < pair.Second);

    /// <summary>Sends one withdrawal and reports what it established, never repeating it.</summary>
    internal static async ValueTask<ClientWithdrawalResult> WithdrawAsync(
        this LocalGameClient client, ClientSession session, int seat, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentOutOfRangeException.ThrowIfNegative(seat);
        if (SessionError(session) is { } sessionFailure)
            return new(ClientMutationDisposition.NotSent, sessionFailure);

        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            string requestId = client.NextRequestId(WithdrawRequestId);
            EngineResponse response = await client.transport.ExchangeAsync(
                EngineRequest.WithdrawInvitation(requestId, session.GameId, session.Capability, seat),
                cancellationToken).ConfigureAwait(false);
            return Interpret(response, requestId, session.GameId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (EngineTransportException failure) when (!failure.RequestMayHaveCommitted)
        {
            return new(ClientMutationDisposition.NotSent, Error(ClientErrorCodes.TransportUnavailable,
                "The withdrawal was not sent. Try it again when the game service is available."));
        }
        catch (Exception)
        {
            return Lost();
        }
    }

    private static ClientWithdrawalResult Interpret(EngineResponse response, string requestId, string gameId)
    {
        if (EnvelopeError(response, requestId, gameId) is { } envelope)
            return new(ClientMutationDisposition.Uncertain, envelope);
        if (response.Error is null) return new(ClientMutationDisposition.Accepted, null);
        if (!Complete(response.Error) || response.Error.Disposition == EngineFailureDisposition.CommitUncertain)
            return Lost();
        return new(ClientMutationDisposition.Rejected, Error(response.Error.Code, response.Error.Message));
    }

    // Withdrawing again is safe: a second request either withdraws the invitation or reports none pending.
    private static ClientWithdrawalResult Lost() => new(ClientMutationDisposition.Uncertain, Error(
        ClientErrorCodes.TransportUnavailable,
        "The withdrawal response was lost. Withdraw again to learn whether the invitation is still pending."));
}

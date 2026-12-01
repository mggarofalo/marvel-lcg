using Marvel.Protocol;
using Marvel.Transport;

using static Marvel.Client.ClientResponseValidation;

namespace Marvel.Client;

/// <summary>Owns the table owner's request to withdraw a pending seat invitation.</summary>
internal static class LocalGameInvitationClient
{
    internal const string WithdrawRequestId = "local-withdraw";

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

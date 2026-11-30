namespace Marvel.Client;

/// <summary>
/// The error codes this client originates and later tells apart, spelled once for the place that
/// raises each and the presentation that explains it.
/// </summary>
/// <remarks>Our choice of spelling; codes the service sends are spelled in <see cref="Marvel.Protocol.EngineErrorCodes"/>.</remarks>
public static class ClientErrorCodes
{
    /// <summary>The configured game service could not be reached, or its answer was lost.</summary>
    public const string TransportUnavailable = "transport_unavailable";

    /// <summary>The service established that the held session can no longer be used.</summary>
    public const string SessionUnavailable = "session_unavailable";

    /// <summary>The service no longer recognises the seat invitation this client presented.</summary>
    public const string InvitationUnavailable = "invitation_unavailable";
}

namespace Marvel.Protocol;

/// <summary>
/// The error codes the host and the client share beyond <see cref="EngineError.Disposition"/>, spelled
/// once for the host that sends them and the client that reads them.
/// </summary>
/// <remarks>
/// The spellings are protocol choices of this project; the rulebook is silent on wire formats.
/// A recovery decision reads <see cref="EngineFailureDisposition"/>. A code is listed here when the
/// client distinguishes it within one disposition, for its explanation or its storage lock, or when
/// the host and its observers share it as the one code a disposition is answered with
/// (<see cref="SessionRecoveryRequired"/>, which the client reads only as its disposition). Every
/// other code is diagnostic text the client shows and never compares.
/// </remarks>
public static class EngineErrorCodes
{
    /// <summary>The service could not durably accept the requested change; prior durable state stands.</summary>
    public const string SaveFailed = "save_failed";

    /// <summary>A save written under another runtime identity, which this runtime refuses to load.</summary>
    public const string SaveIncompatible = "save_incompatible";

    /// <summary>The presented capability, entry or invitation identifies no available session.</summary>
    public const string SessionNotFound = "session_not_found";

    /// <summary>The request's protocol version is not the one the service speaks.</summary>
    public const string UnsupportedVersion = "unsupported_version";

    /// <summary>The table holds no pending invitation to the named seat: it was redeemed, withdrawn or never issued.</summary>
    public const string InvitationNotPending = "invitation_not_pending";

    /// <summary>A change may have committed; the table answers nothing until its save is restored.</summary>
    public const string SessionRecoveryRequired = "session_recovery_required";

    /// <summary>The request reached a rule this engine does not implement; the session is as it was before the request.</summary>
    public const string RulesNotImplemented = "rules_not_implemented";
}

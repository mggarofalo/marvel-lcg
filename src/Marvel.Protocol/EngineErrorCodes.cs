namespace Marvel.Protocol;

/// <summary>
/// The error codes a client must tell apart beyond <see cref="EngineError.Disposition"/>, spelled once
/// for the host that sends them and the client that reads them.
/// </summary>
/// <remarks>
/// The spellings are protocol choices of this project; the rulebook is silent on wire formats.
/// A recovery decision reads <see cref="EngineFailureDisposition"/>. A code is listed here only when
/// the client must still distinguish it within one disposition, for its explanation or its storage
/// lock. Every other code is diagnostic text the client shows and never compares.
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

    /// <summary>A change may have committed; the table answers nothing until its save is restored.</summary>
    public const string SessionRecoveryRequired = "session_recovery_required";
}

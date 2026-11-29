namespace Marvel.Server;

/// <summary>Whether a hosted session's live game may still be read and changed.</summary>
internal enum HostedSessionState
{
    /// <summary>The live game reproduces the save the store last confirmed.</summary>
    Live,

    /// <summary>
    /// The live game or the durable save can no longer be trusted to agree: a
    /// publication may have reached disk, or the live game could not be
    /// restored after a failed change. Only a restart, which reads the save
    /// the manifest names, makes the session live again.
    /// </summary>
    RecoveryRequired,
}

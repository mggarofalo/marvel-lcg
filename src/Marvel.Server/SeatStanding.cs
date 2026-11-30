namespace Marvel.Server;

/// <summary>What one verifier currently grants at its table.</summary>
/// <remarks>
/// A retired verifier has no standing here: an owner close removes the whole table, and
/// <see cref="HeldEntryClaims"/> keeps its entry claims from opening anything again.
/// </remarks>
internal enum SeatStanding
{
    /// <summary>A one-time invitation that attach may redeem for its seat.</summary>
    Invited,

    /// <summary>An authenticated capability that reads and acts for its seats.</summary>
    Attached,

    /// <summary>A capability whose holder left the table; its entry claim is never answered again.</summary>
    Revoked,
}

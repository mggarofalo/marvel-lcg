namespace Marvel.Client;

/// <summary>The seats whose invitation the service reports still pending, or why it could not say.</summary>
/// <param name="Pending">The pending seats in seat order; null when the read failed.</param>
/// <param name="Error">Why the read failed; null when it succeeded.</param>
public sealed record ClientInvitationsResult(IReadOnlyList<int>? Pending, ClientStartupError? Error);

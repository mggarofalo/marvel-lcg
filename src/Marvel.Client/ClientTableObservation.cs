using Marvel.Protocol;

namespace Marvel.Client;

/// <summary>
/// What <see cref="ClientGameLifecycle"/> displayed when a slower request began: its entry or
/// table lifetime and the table itself. Any newer entry, detach or accepted change differs.
/// </summary>
public readonly record struct ClientTableObservation(long Lifetime, EngineResponse? Table);

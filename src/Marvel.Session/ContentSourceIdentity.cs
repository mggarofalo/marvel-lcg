using System.Text.Json.Serialization;

namespace Marvel.Session;

/// <summary>One content source a game was dealt from, and a fingerprint of each dataset file it has.</summary>
/// <remarks>
/// The fingerprint is save identity and nothing else: it tells a save whether the
/// files its game was dealt from are still the files on disk. It is the SHA-256
/// of the raw bytes of each file, and a file the source does not have is null.
/// The shape is the engine's choice; no rule decides it.
/// </remarks>
public sealed record ContentSourceIdentity(
    [property: JsonRequired] string Source,
    [property: JsonRequired] string? CardsSha256,
    [property: JsonRequired] string? SetupSha256,
    [property: JsonRequired] string? AbilitiesSha256)
{
    /// <summary>The id of the source every game is dealt from: the datasets the runtime ships with.</summary>
    public const string Shipped = "shipped";
}

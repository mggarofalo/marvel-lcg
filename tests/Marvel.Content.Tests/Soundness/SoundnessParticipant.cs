using Marvel.Rules.State;

namespace Marvel.Content.Tests.Soundness;

/// <summary>What the harness itself read of one card on the board.</summary>
internal sealed record SoundnessParticipant(
    int Card, CardKind Kind, int Owner, int Controller, string Title, IReadOnlyList<string> Traits);

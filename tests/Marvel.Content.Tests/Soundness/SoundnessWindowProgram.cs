using Marvel.Rules.Timing;

namespace Marvel.Content.Tests.Soundness;

/// <summary>One generated ability that answers an occurrence a producer makes on a scene.</summary>
/// <param name="Program">Its name in the allowlist and its effect.</param>
/// <param name="Producer">Which <see cref="SoundnessProducers"/> recipe makes the occurrence.</param>
/// <param name="Bearer">Which card carries the ability: <see cref="SoundnessWindowBook.OnMover"/> or <see cref="SoundnessWindowBook.OnIdentity"/>.</param>
/// <param name="Event">The triggering condition.</param>
/// <param name="Timing">Interrupt, Response, ForcedInterrupt or ForcedResponse.</param>
internal sealed record SoundnessWindowProgram(
    SoundnessProgram Program, string Producer, string Bearer, string Event, AbilityType Timing)
{
    /// <summary>The roles the trigger constrains; a role not listed is absent from the trigger.</summary>
    internal IReadOnlyList<SoundnessRole> Roles { get; init; } = [];

    /// <summary>Whether the effect can always resolve, so the roles alone decide the offer.</summary>
    internal bool AlwaysAdmitted { get; init; }

    /// <summary>An effect the bearer resolves in the occurrence's interrupt window before the ability is asked about, or null.</summary>
    internal string? Prelude { get; init; }

    /// <summary>Whether the ability resolves without a choice.</summary>
    internal bool Forced => Timing is AbilityType.ForcedInterrupt or AbilityType.ForcedResponse;

    /// <summary>The window the ability waits in.</summary>
    internal WindowKind Kind => AbilityTypes.IsInterrupt(Timing) ? WindowKind.Interrupt : WindowKind.Response;
}

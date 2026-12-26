namespace Marvel.Content.Tests.Soundness;

/// <summary>How far one program got on one scene, every property it broke there, and the words it drew.</summary>
internal sealed record SoundnessCell(string Scene, SoundnessProgram Program, SoundnessOutcome Outcome,
    IReadOnlyList<SoundnessFailure> Failures, long Drawn = 0)
{
    /// <summary>The allowlist's spelling of each failure: property, scene, program.</summary>
    internal IEnumerable<string> Keys => Failures.Select(failure => $"{failure.Property} {Scene} {Program.Name}");
}

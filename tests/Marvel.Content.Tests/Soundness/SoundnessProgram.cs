namespace Marvel.Content.Tests.Soundness;

/// <summary>One generated effect: its name in the allowlist, its DSL text, its depth and the cost before its arrow, if it has one.</summary>
internal sealed record SoundnessProgram(string Name, string Effect, int Depth, string? Cost = null);

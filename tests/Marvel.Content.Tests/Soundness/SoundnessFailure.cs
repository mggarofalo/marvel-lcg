namespace Marvel.Content.Tests.Soundness;

/// <summary>One broken property, with what the harness saw.</summary>
internal sealed record SoundnessFailure(string Property, string Detail);

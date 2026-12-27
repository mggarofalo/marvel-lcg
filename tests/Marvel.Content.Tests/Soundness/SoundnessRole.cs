namespace Marvel.Content.Tests.Soundness;

/// <summary>What a generated trigger writes for one role of its occurrence.</summary>
/// <param name="Name">The role: <c>subject</c>, <c>actor</c> or <c>target</c>.</param>
/// <param name="Form">The form's name in the program's name.</param>
/// <param name="Json">The DSL text: a word that names one card, or a map of criteria.</param>
internal sealed record SoundnessRole(string Name, string Form, string Json);

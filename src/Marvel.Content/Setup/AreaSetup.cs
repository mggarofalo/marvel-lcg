using Marvel.Rules.State;

namespace Marvel.Content.Setup;

/// <summary>One declared area, exactly as <c>datasets/setup/setup.json</c> records it.</summary>
/// <param name="Declaration">The place as the engine holds it.</param>
/// <param name="Rule">The id of the Rules Reference or rules-pack entry that defines the place.</param>
public sealed record AreaSetup(AreaDeclaration Declaration, string Rule);

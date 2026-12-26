namespace Marvel.Cards.Dsl;

/// <summary>Which macro produced a node of the lowered book, kept for captions and diagnostics.</summary>
/// <remarks>
/// Execution and legality never read this: they see only the kernel nodes the
/// macro expanded to. The canonical lowered text leaves it out, so moving a row
/// to a macro that expands to the same words changes no face's digest.
/// </remarks>
/// <param name="Macro">The macro's name.</param>
/// <param name="Caption">Its caption with the use's arguments filled in, or null.</param>
public sealed record AbilityExpansion(string Macro, string? Caption);

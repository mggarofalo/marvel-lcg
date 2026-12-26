using System.Collections.Immutable;

namespace Marvel.Cards.Dsl;

/// <summary>A named, parameterised composition of DSL words, defined in book data.</summary>
/// <param name="Name">The name a call site gives after <c>use</c>.</param>
/// <param name="Parameters">Each parameter's name and sort, sorted by name.</param>
/// <param name="Caption">
/// A label template for the composite, with <c>{parameter}</c> placeholders, or null.
/// </param>
/// <param name="Body">The parsed tree a use expands to, with <c>{"$": name}</c> holes.</param>
public sealed record AbilityMacro(
    string Name,
    ImmutableSortedDictionary<string, AbilityMacroSort> Parameters,
    string? Caption,
    AbilityValue Body);

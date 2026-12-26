namespace Marvel.Architecture.Tests;

/// <summary>A structure word: the shape of a row, or an argument slot of a sort, rather than a mechanic.</summary>
/// <param name="Home">One of <see cref="DslVocabularySorts.Homes"/>: the envelope or sort the word belongs to.</param>
/// <param name="Justification">One line naming what the word is the shape or slot of.</param>
internal sealed record DslStructureWord(string Home, string Justification);

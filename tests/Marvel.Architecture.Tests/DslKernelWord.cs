namespace Marvel.Architecture.Tests;

/// <summary>A kernel word's sort, and its authority: the rule that makes it a distinct mechanic, and why.</summary>
/// <param name="Sort">One of <see cref="DslVocabularySorts.Kernel"/>: what kind of term the word is.</param>
/// <param name="Rule">The <c>rr:</c> or <c>pack:</c> rule id, or <see cref="DslVocabularyGate.Ours"/>.</param>
/// <param name="Justification">One line saying which mechanic the word is.</param>
internal sealed record DslKernelWord(string Sort, string Rule, string Justification);

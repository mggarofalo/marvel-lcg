namespace Marvel.Architecture.Tests;

/// <summary>The most legacy words, fixed-instruction members and engine-chosen kernel words the ledger may hold.</summary>
/// <param name="Legacy">Legacy words.</param>
/// <param name="Instructions">Fixed-instruction members.</param>
/// <param name="Ours">Kernel words that cite <see cref="DslVocabularyGate.Ours"/> rather than a rule.</param>
internal sealed record DslVocabularyCeilings(int Legacy, int Instructions, int Ours);

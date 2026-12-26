namespace Marvel.Architecture.Tests;

/// <summary>The most words of each counted class the ledger may hold.</summary>
/// <param name="Legacy">Legacy words.</param>
/// <param name="Instructions">Fixed-instruction members.</param>
/// <param name="Ours">Kernel words that cite <see cref="DslVocabularyGate.Ours"/> rather than a rule.</param>
/// <param name="Structure">Structure words: envelope fields and argument slots.</param>
internal sealed record DslVocabularyCeilings(int Legacy, int Instructions, int Ours, int Structure);

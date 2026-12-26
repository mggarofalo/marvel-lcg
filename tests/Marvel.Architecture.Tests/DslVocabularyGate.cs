namespace Marvel.Architecture.Tests;

/// <summary>Compares the lowering's vocabulary with the reviewed ledger, and says what to do.</summary>
internal static class DslVocabularyGate
{
    private const string Ledger = "tests/Marvel.Architecture.Tests/dsl-vocabulary.txt";

    internal static string[] Failures(
        DslVocabularyLedger ledger, IReadOnlySet<string> words, IReadOnlySet<string> instructions,
        IReadOnlySet<string> citable, DslVocabularyCeilings ceilings)
    {
        var failures = new List<string>();
        failures.AddRange(ledger.Malformed.Select(line =>
            $"{Ledger}: '{line}' is not 'kernel <word> <rr:|pack: rule id> <justification>', "
            + "'legacy <word>' or 'instruction <member>', or it repeats a word."));
        failures.AddRange(words.Where(word => !ledger.Kernel.ContainsKey(word) && !ledger.Legacy.Contains(word))
            .Select(word => $"'{word}' is a new card DSL word. Write the card with kernel words. If it is "
                + $"a distinct mechanic, add 'kernel {word} <rr:|pack: rule id> <one-line justification>' "
                + $"to {Ledger}. The legacy list may only shrink."));
        failures.AddRange(ledger.Kernel.Keys.Concat(ledger.Legacy).Where(word => !words.Contains(word))
            .Select(word => $"'{word}' is no longer a word the lowering matches. Delete its line from {Ledger}."));
        failures.AddRange(ledger.Kernel.Where(entry => !IsRule(entry.Value.Rule, citable))
            .Select(entry => $"kernel '{entry.Key}' cites '{entry.Value.Rule}', which is no rr: or pack: "
                + "rule in datasets/rules-reference or datasets/rules-packs."));
        failures.AddRange(Ratchet("legacy words", ledger.Legacy.Count, ceilings.Legacy));
        failures.AddRange(Ratchet("instruction members", ledger.Instructions.Count, ceilings.Instructions));
        failures.AddRange(instructions.Except(ledger.Instructions, StringComparer.Ordinal)
            .Select(member => $"AbilityFixedInstruction.{member} is new. Fixed instructions may only "
                + "go away: compose the effect from kernel words instead."));
        failures.AddRange(ledger.Instructions.Except(instructions, StringComparer.Ordinal)
            .Select(member => $"AbilityFixedInstruction.{member} is gone. Delete 'instruction {member}' "
                + $"from {Ledger}."));
        return failures.Order(StringComparer.Ordinal).ToArray();
    }

    /// <summary>A count that may only go down, and whose ceiling follows it down.</summary>
    internal static IEnumerable<string> Ratchet(string what, int count, int ceiling)
    {
        if (count > ceiling)
            yield return $"{count} {what}, and the ceiling is {ceiling}. It may only go down: "
                + "express the behaviour with kernel words in card data instead.";
        else if (count < ceiling)
            yield return $"{count} {what}, below the ceiling of {ceiling}. Lower the ceiling to {count} "
                + "in DslVocabularyGateTests, so it cannot grow back.";
    }

    private static bool IsRule(string id, IReadOnlySet<string> citable) =>
        (id.StartsWith("rr:", StringComparison.Ordinal) || id.StartsWith("pack:", StringComparison.Ordinal))
        && citable.Contains(id);
}

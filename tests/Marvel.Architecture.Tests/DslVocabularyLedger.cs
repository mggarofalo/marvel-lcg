using System.Text.RegularExpressions;

namespace Marvel.Architecture.Tests;

/// <summary>The reviewed card DSL vocabulary, split into kernel, structure and legacy words.</summary>
/// <remarks>
/// One line per entry, in <c>dsl-vocabulary.txt</c>:
/// <c>kernel &lt;word&gt; &lt;sort&gt; &lt;rule id&gt; &lt;one-line mechanic justification&gt;</c>,
/// <c>structure &lt;word&gt; &lt;envelope or sort&gt; &lt;one-line justification&gt;</c>,
/// <c>legacy &lt;word&gt;</c>, or <c>instruction &lt;AbilityFixedInstruction member&gt;</c>.
/// Blank lines and lines starting with <c>#</c> are ignored. A word appears in one class only.
/// </remarks>
internal sealed record DslVocabularyLedger(
    IReadOnlyDictionary<string, DslKernelWord> Kernel,
    IReadOnlyDictionary<string, DslStructureWord> Structure,
    IReadOnlySet<string> Legacy,
    IReadOnlySet<string> Instructions,
    IReadOnlyList<string> Malformed)
{
    private static readonly Regex KernelEntry = new(
        @"^kernel (?<word>\S+) (?<sort>\S+) (?<rule>\S+) (?<why>.+)$", RegexOptions.CultureInvariant);

    private static readonly Regex StructureEntry = new(
        @"^structure (?<word>\S+) (?<home>\S+) (?<why>.+)$", RegexOptions.CultureInvariant);

    private static readonly Regex BareEntry = new(
        @"^(?<tag>legacy|instruction) (?<word>\S+)$", RegexOptions.CultureInvariant);

    internal static DslVocabularyLedger Parse(IEnumerable<string> lines)
    {
        var kernel = new Dictionary<string, DslKernelWord>(StringComparer.Ordinal);
        var structure = new Dictionary<string, DslStructureWord>(StringComparer.Ordinal);
        var legacy = new HashSet<string>(StringComparer.Ordinal);
        var instructions = new HashSet<string>(StringComparer.Ordinal);
        var words = new HashSet<string>(StringComparer.Ordinal);
        var malformed = new List<string>();
        foreach (string line in lines.Select(line => line.TrimEnd()).Where(line => line.Length > 0 && line[0] != '#'))
        {
            bool added = Read(line) switch
            {
                (string word, DslKernelWord entry) => words.Add(word) && kernel.TryAdd(word, entry),
                (string word, DslStructureWord entry) => words.Add(word) && structure.TryAdd(word, entry),
                (string word, "legacy") => words.Add(word) && legacy.Add(word),
                (string word, "instruction") => instructions.Add(word),
                _ => false,
            };
            if (!added) malformed.Add(line);
        }
        return new(kernel, structure, legacy, instructions, malformed);
    }

    /// <summary>One line's word and entry: a kernel or structure word, or the tag of a bare line; null if malformed.</summary>
    private static (string Word, object Entry)? Read(string line)
    {
        if (KernelEntry.Match(line) is { Success: true } kernel)
            return DslVocabularySorts.Kernel.Contains(kernel.Groups["sort"].Value)
                ? (kernel.Groups["word"].Value, new DslKernelWord(
                    kernel.Groups["sort"].Value, kernel.Groups["rule"].Value, kernel.Groups["why"].Value))
                : null;
        if (StructureEntry.Match(line) is { Success: true } structure)
            return DslVocabularySorts.Homes.Contains(structure.Groups["home"].Value)
                ? (structure.Groups["word"].Value,
                    new DslStructureWord(structure.Groups["home"].Value, structure.Groups["why"].Value))
                : null;
        return BareEntry.Match(line) is { Success: true } bare
            ? (bare.Groups["word"].Value, bare.Groups["tag"].Value)
            : null;
    }
}

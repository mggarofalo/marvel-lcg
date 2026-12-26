using System.Text.RegularExpressions;

namespace Marvel.Architecture.Tests;

/// <summary>The reviewed card DSL vocabulary, split into kernel and legacy words.</summary>
/// <remarks>
/// One line per entry, in <c>dsl-vocabulary.txt</c>:
/// <c>kernel &lt;word&gt; &lt;rule id&gt; &lt;one-line mechanic justification&gt;</c>,
/// <c>legacy &lt;word&gt;</c>, or <c>instruction &lt;AbilityFixedInstruction member&gt;</c>.
/// Blank lines and lines starting with <c>#</c> are ignored.
/// </remarks>
internal sealed record DslVocabularyLedger(
    IReadOnlyDictionary<string, DslKernelWord> Kernel,
    IReadOnlySet<string> Legacy,
    IReadOnlySet<string> Instructions,
    IReadOnlyList<string> Malformed)
{
    private static readonly Regex Entry = new(
        @"^(?<tag>kernel|legacy|instruction) (?<word>\S+)(?: (?<rule>\S+)(?: (?<why>.+))?)?$",
        RegexOptions.CultureInvariant);

    internal static DslVocabularyLedger Parse(IEnumerable<string> lines)
    {
        var kernel = new Dictionary<string, DslKernelWord>(StringComparer.Ordinal);
        var legacy = new HashSet<string>(StringComparer.Ordinal);
        var instructions = new HashSet<string>(StringComparer.Ordinal);
        var malformed = new List<string>();
        foreach (string line in lines.Select(line => line.TrimEnd()))
        {
            if (line.Length == 0 || line.StartsWith('#')) continue;
            Match match = Entry.Match(line);
            string word = match.Groups["word"].Value;
            bool added = match.Success && match.Groups["tag"].Value switch
            {
                "kernel" => match.Groups["why"].Success && !legacy.Contains(word)
                    && kernel.TryAdd(word, new(match.Groups["rule"].Value, match.Groups["why"].Value)),
                "legacy" => !match.Groups["rule"].Success && !kernel.ContainsKey(word) && legacy.Add(word),
                _ => !match.Groups["rule"].Success && instructions.Add(word),
            };
            if (!added) malformed.Add(line);
        }
        return new(kernel, legacy, instructions, malformed);
    }
}

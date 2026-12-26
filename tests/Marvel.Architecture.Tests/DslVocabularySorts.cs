namespace Marvel.Architecture.Tests;

/// <summary>The closed sets a ledger line's sort or home must come from.</summary>
/// <remarks>
/// Both sets are ours: no rule names the sorts of a card DSL. A cost is a position an
/// effect stands in, not a sort of its own, so no kernel word is of sort cost.
/// </remarks>
internal static class DslVocabularySorts
{
    /// <summary>The sorts a kernel word may be.</summary>
    internal static readonly IReadOnlySet<string> Kernel = new HashSet<string>(StringComparer.Ordinal)
        { "effect", "amount", "condition", "selector", "binding", "area", "duration", "trigger" };

    /// <summary>The envelopes a row is built from: the row, one ability in it, its trigger, and a macro.</summary>
    internal static readonly IReadOnlySet<string> Envelopes = new HashSet<string>(StringComparer.Ordinal)
        { "row", "ability", "trigger", "macro" };

    /// <summary>Where a structure word may belong: an envelope, or a sort whose argument slot it is.</summary>
    internal static readonly IReadOnlySet<string> Homes =
        new HashSet<string>(Kernel.Concat(Envelopes), StringComparer.Ordinal);
}

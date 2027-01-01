namespace Marvel.Architecture.Tests;

/// <summary>The closed sets a ledger line's sort or home must come from.</summary>
/// <remarks>
/// Both sets are ours: no rule names the sorts of a card DSL. A cost is a position an
/// effect stands in, not a sort of its own, so no kernel word is of sort cost.
/// <see cref="Value"/> is the one sort that is not a term: a word of it is a value of a closed
/// set a rule defines, such as a status card type, standing in a slot a kernel word reads. It
/// has no slots of its own, so it is not a home. <see cref="Field"/> is not a term either: a word
/// of it is a field of a row, of one ability or of that ability's trigger, whose name is a mechanic a rule names, such as a
/// printed limit. It states a fact of the card or of the ability, is never written inside an
/// effect, and has a fixed shape, so it is not a home.
/// </remarks>
internal static class DslVocabularySorts
{
    /// <summary>The sort of a value of a rule-defined closed set.</summary>
    internal const string Value = "value";

    /// <summary>The sort of a row or ability field that names a mechanic a rule names.</summary>
    internal const string Field = "field";

    /// <summary>The sorts of term: each may have argument slots.</summary>
    internal static readonly IReadOnlySet<string> Terms = new HashSet<string>(StringComparer.Ordinal)
        { "effect", "amount", "condition", "selector", "binding", "area", "duration", "trigger" };

    /// <summary>The sorts a kernel word may be: a term, a value, or a field.</summary>
    internal static readonly IReadOnlySet<string> Kernel =
        new HashSet<string>(Terms.Append(Value).Append(Field), StringComparer.Ordinal);

    /// <summary>The envelopes a row is built from: the row, one ability in it, its trigger, and a macro.</summary>
    internal static readonly IReadOnlySet<string> Envelopes = new HashSet<string>(StringComparer.Ordinal)
        { "row", "ability", "trigger", "macro" };

    /// <summary>Where a structure word may belong: an envelope, or a sort of term whose argument slot it is.</summary>
    internal static readonly IReadOnlySet<string> Homes =
        new HashSet<string>(Terms.Concat(Envelopes), StringComparer.Ordinal);
}

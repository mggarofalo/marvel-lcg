using System.Collections.Immutable;

namespace Marvel.Rules.Timing;

/// <summary>The keywords one player attack has itself gained.</summary>
/// <remarks>
/// rr:overkill.1, rr:piercing.1 and rr:ranged.1 define each keyword on "this attack", so a
/// keyword an attack gains is a fact of that attack and of no card. The attack's occurrence
/// holds it, so it lasts exactly as long as the attack does and needs no expiry. Holding it on
/// the occurrence, beside the basic use, is our choice.
/// </remarks>
public sealed class AttackGrants
{
    /// <summary>What an attack that has gained nothing holds.</summary>
    public static readonly ImmutableSortedSet<string> None = ImmutableSortedSet.Create<string>(StringComparer.Ordinal);

    /// <summary>The keywords gained so far, in ordinal order.</summary>
    public ImmutableSortedSet<string> Keywords { get; private set; } = None;

    /// <summary>The attack gains a keyword.</summary>
    public void Add(string keyword)
    {
        ArgumentException.ThrowIfNullOrEmpty(keyword);
        Keywords = Keywords.Add(keyword);
    }
}

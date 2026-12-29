using System.Collections.Frozen;
using System.Collections.Immutable;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>What a thwart can be told to ignore — <c>rr:ignore</c>.</summary>
/// <remarks>
/// <para>
/// rr:ignore: "An ability that ignores some ability, icon, or cost treats that ability, icon, or
/// cost as not being in effect or present while that ability is resolving." What is ignored is
/// held by the one thwart that ignores it (<see cref="State.CharacterThwart.Ignores"/>) as a set
/// of names, and each rule that would otherwise bind that thwart asks the set for its own name:
/// rr:patrol.1 where the thwart's target is judged, rr:crisis-icon.1 there and wherever the
/// thwart removes threat.
/// </para>
/// <para>
/// The names are the rulebook's words for the icon and the keyword. Listing them here, by the
/// kind of activity whose rules read them, is our choice: a name no rule of that activity reads
/// would be ignored silently, so the card book refuses it when it loads.
/// </para>
/// </remarks>
public static class Ignorable
{
    /// <summary>The crisis icon — <c>rr:crisis-icon.1</c>: "Player cards cannot remove threat from the main scheme."</summary>
    public const string Crisis = "crisis";

    /// <summary>The patrol keyword — <c>rr:patrol.1</c>: "The engaged player cannot thwart the main scheme."</summary>
    public const string Patrol = "patrol";

    /// <summary>What a thwart that ignores nothing holds.</summary>
    public static readonly ImmutableSortedSet<string> None = ImmutableSortedSet.Create<string>(StringComparer.Ordinal);

    private static readonly FrozenSet<string> Thwart = new[] { Crisis, Patrol }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly FrozenSet<string> Nothing = FrozenSet<string>.Empty;

    /// <summary>The names a rule of this kind of activity reads, so an ability of that kind can ignore them.</summary>
    /// <remarks>
    /// Only a thwart has any. rr:guard.1 binds an attack the same way, and no card whose text the
    /// engine runs has an attack ignore it.
    /// </remarks>
    public static IReadOnlySet<string> During(ActivityKind activity) => activity == ActivityKind.Thwart ? Thwart : Nothing;
}

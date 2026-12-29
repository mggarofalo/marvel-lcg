using System.Collections.Frozen;
using System.Collections.Immutable;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>What a thwart, or a card in everything it performs, can be told to ignore — <c>rr:ignore</c>.</summary>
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
/// <para>
/// A card can also be said to ignore a name in everything it performs ("Shadowcat ignores the
/// guard and patrol keywords, and any crisis icons in play"). That is a grant to the card, held
/// as a continuous effect on it (<see cref="Granted"/>), and <see cref="For"/> is the one place
/// that joins it to what an activity ignores: every judge of rr:guard.1, rr:patrol.1 and
/// rr:crisis-icon.1 is handed the set it returns for whoever performs the attack, thwart or
/// removal (<see cref="LabeledAbilities.Performer"/>). Ruling c68f4ff13afbdcf9 judges a crisis
/// icon by who performs the removal, labelled a thwart or not; rr:you-your.15 and .18 keep an
/// identity's allies and supports out of what the identity performs.
/// </para>
/// </remarks>
public static class Ignorable
{
    /// <summary>The crisis icon — <c>rr:crisis-icon.1</c>: "Player cards cannot remove threat from the main scheme."</summary>
    public const string Crisis = "crisis";

    /// <summary>The patrol keyword — <c>rr:patrol.1</c>: "The engaged player cannot thwart the main scheme."</summary>
    public const string Patrol = "patrol";

    /// <summary>The guard keyword — <c>rr:guard.1</c>: "The engaged player cannot attack any villain."</summary>
    public const string Guard = "guard";

    /// <summary>What a thwart that ignores nothing holds.</summary>
    public static readonly ImmutableSortedSet<string> None = ImmutableSortedSet.Create<string>(StringComparer.Ordinal);

    private static readonly FrozenSet<string> Thwart = new[] { Crisis, Patrol }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly FrozenSet<string> Nothing = FrozenSet<string>.Empty;

    private static readonly FrozenSet<string> Card = new[] { Crisis, Guard, Patrol }.ToFrozenSet(StringComparer.Ordinal);

    // The kind of the continuous effect that holds one name a card ignores. Our spelling; never a state field.
    private const string GrantedPrefix = "ignores:";

    /// <summary>The names a card can be granted to ignore in everything it performs.</summary>
    public static IReadOnlySet<string> ByCard => Card;

    /// <summary>The kind of the continuous effect under which a card is granted to ignore <paramref name="name"/>.</summary>
    public static string Granted(string name) => GrantedPrefix + name;

    /// <summary>The name a continuous effect of this kind has its card ignore, or null when the kind is no such grant.</summary>
    public static string? NameOf(string kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        return kind.StartsWith(GrantedPrefix, StringComparison.Ordinal) ? kind[GrantedPrefix.Length..] : null;
    }

    /// <summary>What <paramref name="performer"/> ignores in everything it performs, as the board stands.</summary>
    /// <param name="world">The board.</param>
    /// <param name="performer">The character or card performing, or null when nothing a player controls performs.</param>
    public static ImmutableSortedSet<string> By(World world, Card? performer)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (performer is null) return None;
        var held = None;
        foreach (var effect in world.Effects.Active())
            if (NameOf(effect.Kind) is { } name && effect.AppliesTo(world, performer)) held = held.Add(name);
        return held;
    }

    /// <summary>What is ignored in one attack, thwart or removal: what the activity ignores and what its performer does.</summary>
    /// <param name="world">The board.</param>
    /// <param name="performer">Who performs it, or null.</param>
    /// <param name="activity">What the activity itself ignores.</param>
    public static ImmutableSortedSet<string> For(World world, Card? performer, IReadOnlySet<string> activity)
    {
        ArgumentNullException.ThrowIfNull(activity);
        var by = By(world, performer);
        return activity.Count == 0 ? by : by.Union(activity);
    }

    /// <summary>The names a rule of this kind of activity reads, so an ability of that kind can ignore them.</summary>
    /// <remarks>
    /// Only a thwart has any. rr:guard.1 binds an attack the same way, and no card whose text the
    /// engine runs has an attack ignore it.
    /// </remarks>
    public static IReadOnlySet<string> During(ActivityKind activity) => activity == ActivityKind.Thwart ? Thwart : Nothing;
}

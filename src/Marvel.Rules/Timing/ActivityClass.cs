using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Rules.Timing;

/// <summary>Every attack, or every thwart, that meets stated criteria.</summary>
/// <remarks>
/// <para>
/// A constant ability may speak of a class of activities and not of the one in progress:
/// "Black Knight's basic attack gains piercing", "each of your Arrow attacks gain ranged". The
/// class is judged each time it is read, against the facts of the activity being asked about,
/// so it answers before that activity exists (an offer's preview) as it does while it resolves.
/// </para>
/// <para>
/// Who performs the activity is not held here: the effect carrying the class already says which
/// cards it applies to. Stating a class as a kind, a source and a target is our choice.
/// </para>
/// </remarks>
/// <param name="Kind">Attack or thwart.</param>
/// <param name="Source">What the activity must be made with, or null for any source.</param>
public sealed record ActivityClass(ActivityKind Kind, ActivitySource? Source)
{
    /// <summary>What the enemy or scheme attacked or thwarted must be, or null for any.</summary>
    /// <remarks>
    /// "after he attacks the villain": judged of the card as it is when the class is read.
    /// Reading it then, and not when the attack began, is our choice.
    /// </remarks>
    public ICardTest? Target { get; init; }

    /// <summary>Whether an activity of this kind is in the class.</summary>
    /// <param name="world">The board.</param>
    /// <param name="source">The card the activity is made with: the character itself for a basic power. Null when not recorded.</param>
    /// <param name="basic">Whether the activity is its character's basic power.</param>
    /// <param name="target">The enemy or scheme attacked or thwarted. Null when not recorded.</param>
    /// <exception cref="RulesNotImplementedException">The class states a criterion on a fact the caller does not hold.</exception>
    public bool Admits(World world, Card? source, bool basic, Card? target = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (Target is { } aimed && !aimed.Meets(world, target
            ?? throw new RulesNotImplementedException("a class of activities stated by its target, read where no target is recorded")))
            return false;
        return Source switch
        {
            null => true,
            ActivitySource.BasicPower => basic,
            // A basic power is made with no card (rr:attack-player-ability-type.1), so it meets no card criteria.
            ActivitySource.Meeting meeting => !basic && meeting.Test.Meets(world, source
                ?? throw new RulesNotImplementedException("a class of activities stated by its source, read where no source is recorded")),
            _ => throw new InvalidOperationException("Unknown activity source"),
        };
    }
}

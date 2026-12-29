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
/// cards it applies to. Stating a class as a kind and a source is our choice.
/// </para>
/// </remarks>
/// <param name="Kind">Attack or thwart.</param>
/// <param name="Source">What the activity must be made with, or null for any source.</param>
public sealed record ActivityClass(ActivityKind Kind, ActivitySource? Source)
{
    /// <summary>Whether an activity of this kind made with <paramref name="source"/> is in the class.</summary>
    /// <param name="world">The board.</param>
    /// <param name="source">The card the activity is made with: the character itself for a basic power.</param>
    /// <param name="basic">Whether the activity is its character's basic power.</param>
    public bool Admits(World world, Card source, bool basic)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(source);
        return Source switch
        {
            null => true,
            ActivitySource.BasicPower => basic,
            // A basic power is made with no card (rr:attack-player-ability-type.1), so it meets no card criteria.
            ActivitySource.Meeting meeting => !basic && meeting.Test.Meets(world, source),
            _ => throw new InvalidOperationException("Unknown activity source"),
        };
    }
}

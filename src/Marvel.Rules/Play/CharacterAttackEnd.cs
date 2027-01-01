using Marvel.Rules.Events;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>Ends a hero's or ally's attack or thwart, and what lasted for it.</summary>
/// <remarks>
/// rr:lasting-effects.5: an effect lasting "until the end of this attack" expires when that
/// attack ends, and rr:delayed-effect.1: delayed effects "resolve automatically and immediately
/// after their specified timing point". Last Stand (15029) bounds its ATK bonus by "that attack"
/// and delays its discard until "that attack resolves". The attack is the one the effect was
/// begun for (<see cref="Activities"/>): an attack made while an enemy attacks, or while another
/// player attack resolves, ends its own effects and leaves the enclosing attack's in force.
/// </remarks>
public static class CharacterAttackEnd
{
    internal static void Complete(World world, Occurrence occurrence, List<GameEvent> events)
    {
        occurrence.Also(Steps.AttackEnds);
        Activities.EndOf(world, occurrence, Steps.AttackEnds, events);
    }

    /// <summary>A labelled attack or thwart whose effect stopped part-way has finished it.</summary>
    /// <remarks>
    /// rr:attack-player-ability-type.2 and rr:thwart.2: "resolving that ability is considered to"
    /// attack or thwart, and .2.1 of each: it is a single attack or thwart however many
    /// instances it has. Its end is the end of that effect, so what lasts for it
    /// (rr:lasting-effects.5) is in force through a choice or a window inside the effect.
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="occurrence">The occurrence of the attack or thwart.</param>
    /// <param name="attack">Whether it is an attack; otherwise a thwart.</param>
    /// <param name="events">Where to record what happened.</param>
    public static void CompleteResumed(World world, Occurrence occurrence, bool attack, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(occurrence);
        ArgumentNullException.ThrowIfNull(events);
        if (attack) Complete(world, occurrence, events);
        else CompleteThwart(world, occurrence, basic: false, events);
    }

    /// <summary>The attack or thwart stopped before it resolved.</summary>
    /// <remarks>
    /// rr:consequential-damage.2.1: the performer "is not considered to have attacked or
    /// thwarted for the purpose of other abilities". The period an effect lasted for is over
    /// all the same (rr:lasting-effects.5), so its lasting effects end here. A delayed effect
    /// waiting for that attack to resolve is dropped unresolved: the attack never resolves, and
    /// reading "after that attack resolves" as never coming true is our choice.
    /// </remarks>
    internal static void Abort(World world, Occurrence? occurrence, List<GameEvent> events)
    {
        if (occurrence is not null) Activities.EndOf(world, occurrence, ended: null, events);
    }

    /// <summary>A thwart removed its threat.</summary>
    /// <remarks>
    /// rr:thwart.2.1: a labelled thwart "is considered a single thwart", so what lasts for this
    /// thwart ends here, as an attack's does at its end.
    /// </remarks>
    internal static void CompleteThwart(World world, Occurrence occurrence, bool basic, List<GameEvent> events)
    {
        occurrence.Also(CharacterPowerTiming.ThwartEnds);
        if (basic) occurrence.Also(BasicPowerTiming.ThwartEnds);
        Activities.EndOf(world, occurrence, CharacterPowerTiming.ThwartEnds, events);
    }
}

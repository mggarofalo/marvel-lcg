using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>An ally that takes no consequential damage for one use of its basic power.</summary>
/// <remarks>
/// <para>
/// rr:consequential-damage.2 uses the phrase for a step that does not happen: "the ally does not
/// take consequential damage (but still exhausts)". An ability that says so of one use
/// ("That ally does not take consequential damage for this use") cannot be a modifier lasting
/// for the use: the damage is dealt "after resolving abilities that are triggered by the ally
/// attacking or thwarting" (rr:consequential-damage.1), when the use and everything lasting for
/// it has ended. So it is written onto the step that use has queued.
/// </para>
/// <para>
/// The marked step deals nothing: no damage is dealt, so nothing is prevented and a Tough status
/// card is kept. Reading "does not take" as not dealt and not as a prevention is our choice; no
/// rule or ruling decides it.
/// </para>
/// </remarks>
public static class ConsequentialDamageWaiver
{
    /// <summary>The name a grant for one use of a basic power gives the waiver. The spelling is ours.</summary>
    public const string Field = "takes_no_consequential_damage";

    /// <summary>Marks the consequential-damage step queued for the use <paramref name="occurrence"/> carries.</summary>
    /// <remarks>
    /// A card that is not making the use takes no consequential damage for it, and neither does
    /// a hero (rr:ally.3 deals it to allies), so there is no step and nothing changes. The same
    /// holds once the use has aborted and its step is gone (rr:consequential-damage.2).
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="occurrence">The occurrence that carries the use of a basic power.</param>
    /// <param name="character">The character said not to take the damage.</param>
    public static void Waive(World world, Occurrence occurrence, Card character)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(occurrence);
        ArgumentNullException.ThrowIfNull(character);
        if (occurrence.BasicUse is not { } use)
            throw new RulesNotImplementedException(
                "taking no consequential damage for a use of a basic power was granted outside one");
        var agenda = world.Agenda;
        int at = Step(world, use, occurrence, character);
        if (at < 0) return;
        var (step, stage, owner) = agenda.items[at];
        agenda.items[at] = (step with
        {
            Operation = step.Require<ConsequentialDamageOperation>() with { Waived = true },
        }, stage, owner);
    }

    /// <summary>Whether marking the step would change what happens: the use has queued damage above 0 that is not yet waived.</summary>
    /// <remarks>
    /// ruling:5bbba476a198a90c: "The game state rule only applies to abilities and not to character
    /// powers", so an ability that would mark a use dealing no such damage does nothing and is
    /// not offered for it. The amount is read on the board as it stands (<see cref="ConsequentialDamageAmount"/>).
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="occurrence">The occurrence that carries the use of a basic power.</param>
    /// <param name="character">The character said not to take the damage.</param>
    public static bool Changes(World world, Occurrence occurrence, Card character)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(occurrence);
        ArgumentNullException.ThrowIfNull(character);
        if (occurrence.BasicUse is not { } use) return false;
        int at = Step(world, use, occurrence, character);
        if (at < 0) return false;
        var step = world.Agenda.items[at].Step;
        return !step.Require<ConsequentialDamageOperation>().Waived
            && ConsequentialDamageAmount.Of(world, world.Facts, ConsequentialDamageSteps.Made(world, world.Facts, step)) > 0;
    }

    private static int Step(World world, BasicUse use, Occurrence occurrence, Card character) =>
        use.Actor != character.ObjectId || !use.IsCurrent(world) ? -1 : ConsequentialDamageSteps.Find(world.Agenda, occurrence);
}

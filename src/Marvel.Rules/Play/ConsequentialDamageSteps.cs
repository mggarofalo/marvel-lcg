using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>Finds the consequential-damage step an ally's attack or thwart has queued.</summary>
/// <remarks>
/// rr:consequential-damage.1 deals the damage after the attack or thwart and what it triggered,
/// so the step waits on the agenda behind its power. It follows this power and its responses:
/// the first matching step after the power belongs to it, not to a later use of the ally.
/// </remarks>
internal static class ConsequentialDamageSteps
{
    /// <summary>The index of the step queued for the basic attack or thwart <paramref name="occurrence"/> owns, or -1.</summary>
    internal static int Find(Agenda agenda, Occurrence occurrence)
    {
        for (int index = 0; index < agenda.items.Count; index++)
        {
            var (step, _, owner) = agenda.items[index];
            if (!ReferenceEquals(owner, occurrence)) continue;
            if (step.Operation is CharacterAttackOperation { Attack: var attack })
                return Find(agenda, index + 1, attack.Attacker, attack.Enemy, ConsequentialDamageKind.AllyConsequentialDamage);
            if (step.Operation is CharacterThwartOperation { Thwart: var thwart })
                return Find(agenda, index + 1, thwart.Thwarter, thwart.Scheme, ConsequentialDamageKind.AllyThwartConsequentialDamage);
        }
        return -1;
    }

    /// <summary>What the ally did that <paramref name="step"/> deals it consequential damage for.</summary>
    internal static ConsequentialDamageFacts Made(World world, ICardFacts facts, PhaseStep step)
    {
        var operation = step.Require<ConsequentialDamageOperation>();
        bool attacked = string.Equals(step.What, Steps.AllyConsequentialDamage, StringComparison.Ordinal);
        var target = operation.Character >= 0 ? world.Cards[operation.Character] : null;
        return new(world.Cards[step.Subject], attacked,
            ByAttack: attacked || operation.UsesAttack || target is not null && BasicPowerStatus.Assaulted(world, facts, target),
            operation.Basic, target, operation.Source is { } source ? world.Cards[source] : null);
    }

    /// <summary>The index of the first step from <paramref name="start"/> for this ally, target and kind, or -1.</summary>
    internal static int Find(Agenda agenda, int start, int ally, int target, ConsequentialDamageKind kind)
    {
        for (int index = start; index < agenda.items.Count; index++)
        {
            var step = agenda.items[index].Step;
            if (step.Subject == ally && step.Operation is ConsequentialDamageOperation damage
                && damage.Kind == kind && damage.Character == target) return index;
        }
        return -1;
    }
}

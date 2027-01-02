using Marvel.Rules.Events;
using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>Owns simultaneous side-scheme defeat abilities and their final departures.</summary>
internal static class SideSchemeDefeats
{
    internal static bool Resolve(World world, IReadOnlyList<ThreatRemovalRequest> requests, List<GameEvent> events)
    {
        if (requests.Count == 0) return false;
        var first = requests[0];
        if (requests.Count == 1)
            return Defeat.Scheme(world, world.Facts, first, events) == Damage.Outcome.Suspended;

        // rr:simultaneous-resolution: the first player orders effects with the same bold timing trigger.
        // Derived timing: one interrupt window for the simultaneous conditions (rr:triggering-condition.2)
        // finishes before departures, which occur after When Defeated abilities (rr:when-defeated-abilities.2.1).
        var defeats = requests.Select(request => Defeat.Record(world, request.Scheme, request.By,
            BasicPowers.ThwartVerb, request.RecordDefeatOn, request.ResponsiblePlayer)).ToArray();
        var owner = world.Agenda.Current;
        var containing = world.Agenda.Occurrence;
        var result = world.DamageAbilities.ExecuteDefeats(world, defeats, first.Trigger);
        ActivityBatches.Append(events, result.Events);
        int scheduled = 0;
        foreach (var request in requests)
        {
            if (result.IsComplete)
            {
                if (Defeat.FinalizeScheme(world, world.Facts, request.Scheme, request.Trigger, events)) scheduled++;
            }
            else
                DefeatScheduling.Finalize(world, owner, containing, request.Scheme,
                    new DefeatCompletionOperation(DefeatCompletionKind.FinalizeSchemeDefeat,
                        request.Trigger, request.Scheme.Incarnation), result.Invocation);
        }
        // rr:discard.3 lets several cards reach the pile "in any order" and names
        // nobody to choose it; with a window in front of each, the order can matter.
        if (scheduled > 1)
            throw new RulesNotImplementedException(
                "several side schemes defeated together each wait for a would-be-discarded window, and who orders them is not implemented");
        return !result.IsComplete || scheduled > 0;
    }
}

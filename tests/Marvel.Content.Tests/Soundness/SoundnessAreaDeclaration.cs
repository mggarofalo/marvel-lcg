using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Content.Tests.Soundness;

/// <summary>The areas the engine says an ability's cost and effect may change, asked before either is paid or resolves.</summary>
/// <remarks>
/// This is the engine's own area-mutation query, the one admission uses to decide whether
/// an earlier step can change what a later one reads. The harness asks it about each area
/// type on the board as the mover would initiate the Action, the same scope the engine
/// builds for an offer.
/// </remarks>
internal static class SoundnessAreaDeclaration
{
    internal static IReadOnlySet<DeckType>? Declared(CanonicalCoreScene scene, AbilityProgram program,
        AbilityRunner runner, AbilityEffect effect, List<SoundnessFailure> failures, ImmutableArray<AbilityEffect> cost = default)
    {
        var mover = scene.Find(new SceneCard(SoundnessBook.Mover));
        var occurrence = new Occurrence(0, [Steps.TurnAction], Subject: mover.ObjectId, Player: 0);
        return Declared(new AbilityQueryContext(scene.World, mover, occurrence, 0, mover.Incarnation, null, null, null, []),
            program, runner, (effect, cost), failures);
    }

    /// <summary>The areas an ability may change as its source would resolve it for the occurrence the query names.</summary>
    internal static IReadOnlySet<DeckType>? Declared(AbilityQueryContext query, AbilityProgram program,
        AbilityRunner runner, (AbilityEffect Effect, ImmutableArray<AbilityEffect> Cost) ability, List<SoundnessFailure> failures)
    {
        var (effect, cost) = ability;
        var expressions = new AbilityExpressionContext(query, ImmutableDictionary<string, long>.Empty, [], string.Empty,
            -1, false, null);
        var context = new AbilityAdmissionContext(program, runner, expressions, new AbilityReachabilityContext(), Power: null);
        var declared = new HashSet<DeckType>();
        try
        {
            foreach (var type in Enum.GetValues<DeckType>())
            {
                var asked = new HashSet<DeckType> { type };
                if (AbilityRuntimeQueries.MayChangeAnyArea(effect, asked, context)
                    || !cost.IsDefaultOrEmpty && AbilityRuntimeQueries.CostMayChangeAnyArea(cost, asked, context))
                    declared.Add(type);
            }
            return declared;
        }
        catch (Exception error)
        {
            failures.Add(new("areas", "the area query raised " + error.GetType().Name + ": " + error.Message));
            return null;
        }
    }
}

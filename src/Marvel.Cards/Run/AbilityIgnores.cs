using System.Collections.Frozen;
using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using static Marvel.Cards.Run.AbilityAdmission;

namespace Marvel.Cards.Run;

/// <summary>What the thwart an ability makes ignores, for everything that asks.</summary>
/// <remarks>
/// <para>
/// rr:ignore: "An ability that ignores some ability, icon, or cost treats that ability, icon, or
/// cost as not being in effect or present while that ability is resolving." A thwart's own
/// effect says what it ignores (<see cref="AbilityActivityEffect.Ignore"/>, carried by the thwart
/// as <see cref="AbilityEffect.Power.Grants"/>), alone or under the test its text states.
/// </para>
/// <para>
/// There is one set and three moments it is read. Before the thwart is scheduled, whoever judges
/// its target or previews its effect reads the tests on the board in front of them
/// (<see cref="Held(AbilityEffect.Power, Func{AbilityCondition, bool})"/>), which for an event is
/// the board under each payment that could be made. When the thwart is scheduled the tests are
/// read once more, after its costs, and the thwart holds the answer
/// (<see cref="Marvel.Rules.State.CharacterThwart.Ignores"/>). While its effect resolves,
/// everything in that effect reads what the thwart holds and no test is read again. Reading the
/// tests then and never afterwards is our choice; rr:ignore does not say when.
/// </para>
/// <para>
/// Only the thwart's own effect reads the set: another ability resolving in a window the thwart
/// opens is not "that ability".
/// </para>
/// <para>
/// A card may also ignore something in everything it performs (<see cref="Ignorable.By"/>). That
/// is a constant fact of the performer, read on the board whenever a rule is judged and never
/// held by the thwart; <see cref="Performed"/> joins the two for every judge in this assembly.
/// </para>
/// </remarks>
internal static class AbilityIgnores
{
    /// <summary>What a thwart's own effect has it ignore, under the answers <paramref name="test"/> gives.</summary>
    internal static ImmutableSortedSet<string> Held(AbilityEffect.Power power, Func<AbilityCondition, bool> test)
    {
        var held = Ignorable.None;
        foreach (var (ignore, when) in Parts(power))
            if (when is null || test(when)) held = held.Union(ignore.Things);
        return held;
    }

    /// <summary>What is ignored in something <paramref name="source"/>'s ability performs for <paramref name="player"/>: what the activity ignores and what its performer does.</summary>
    /// <remarks>A source no player resolves has no performer, so only the activity's own set answers.</remarks>
    internal static ImmutableSortedSet<string> Performed(Marvel.Rules.State.World world, int player, Marvel.Rules.State.Card source, IReadOnlySet<string> activity) =>
        Ignorable.For(world, player < 0 || player >= world.Players ? null
            : LabeledAbilities.Performer(world, world.Facts, player, source), activity);

    /// <summary>What a thwart's own effect has it ignore on the board an admission stands on.</summary>
    internal static ImmutableSortedSet<string> Held(AbilityEffect.Power power, AbilityAdmissionScope cast) =>
        power.Grants.IsEmpty ? Ignorable.None : Held(power, condition => AbilityInitiationPrimitives.Test(condition, cast));

    /// <summary>What is ignored where <paramref name="node"/> stands: by the thwart resolving, else by the thwart whose effect holds it.</summary>
    /// <remarks>
    /// While a thwart's effect resolves, that thwart's held set answers. Before then the node is
    /// found in the effect of the thwart that would run it, and that thwart's tests are read on
    /// this board. A node no thwart's effect holds ignores only what its performer does.
    /// </remarks>
    internal static ImmutableSortedSet<string> At(AbilityEffect node, AbilityAdmissionScope cast)
    {
        var activity = cast.Context.PowerOccurrence is not null ? cast.Context.Expressions.Ignored
            : cast.Context.Program.EnclosingThwarts.TryGetValue(node, out var power) ? Held(power, cast) : Ignorable.None;
        return Performed(cast.World, AbilityInitiationPrimitives.Resolver(cast), cast.Source, activity);
    }

    /// <summary>", ignoring crisis and patrol if a mental resource was spent": what a thwart ignores, after the thwart is named. The wording is ours.</summary>
    internal static string Suffix(AbilityEffect.Power power) => string.Concat(Parts(power).Select(part =>
        $", ignoring {Named(part.Ignore)}" + (part.When is { } when ? $" if {AbilityConditionPhrase.Of(when)}" : "")));

    /// <summary>"this thwart ignores crisis": the sentence standing alone. The wording is ours.</summary>
    internal static string Phrase(AbilityActivityEffect.Ignore ignore) =>
        $"{AbilityLastingDuration.Name(ignore.Activity)} ignores {Named(ignore)}";

    private static string Named(AbilityActivityEffect.Ignore ignore) => string.Join(" and ", ignore.Things);

    // The two shapes the lowering lifts: what is ignored alone, or under an if with no else.
    private static IEnumerable<(AbilityActivityEffect.Ignore Ignore, AbilityCondition? When)> Parts(AbilityEffect.Power power)
    {
        foreach (var step in power.Grants)
        {
            if (step is AbilityActivityEffect.Ignore ignore) yield return (ignore, null);
            else if (step is AbilityEffect.Conditional { Then: AbilityActivityEffect.Ignore conditional, Else: null } when)
                yield return (conditional, when.Test);
        }
    }

    // Every effect node standing in a thwart's effect, with that thwart. Nodes are told apart
    // by identity: two sentences that read alike in different thwarts are different nodes.
    internal static FrozenDictionary<AbilityEffect, AbilityEffect.Power> Index(ImmutableArray<CompiledCardAbility> abilities)
    {
        var found = new Dictionary<AbilityEffect, AbilityEffect.Power>(ReferenceEqualityComparer.Instance);
        foreach (var ability in abilities) Walk(ability.Effect, null, found);
        return found.ToFrozenDictionary(ReferenceEqualityComparer.Instance);
    }

    private static void Walk(AbilityEffect node, AbilityEffect.Power? within, Dictionary<AbilityEffect, AbilityEffect.Power> found)
    {
        if (within is not null) found[node] = within;
        var inner = node is AbilityEffect.Power { Kind: AbilityPowerKind.Thwart } thwart ? thwart : within;
        foreach (var child in AbilityEffectStructure.AllEffectChildren(node)) Walk(child, inner, found);
    }
}

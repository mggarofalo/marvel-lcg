using System.Collections.Immutable;
using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers <c>{"area": id}</c> where a selection's <c>in</c> names a declared area.</summary>
/// <remarks>
/// rr:in-play-and-out-of-play.4: a selection reaches a declared area by naming it. It reads an
/// open one, a pile or a discard pile; the binder refuses a deck. One declared area is named
/// alone, which is ours: no card prints a list that mixes one with another area.
/// </remarks>
internal static class AbilityDeclaredAreaLowering
{
    /// <summary>Whether a selection's <c>in</c> is written as a declared area rather than the engine's own areas.</summary>
    internal static bool Names(AbilityValue value, AbilityLocation location)
    {
        if (value is AbilityValue.List { Values: var listed } && listed.Any(item => item is AbilityValue.Map))
            throw location.Error("a declared area is selected alone, as {\"area\": id}");
        if (value is not AbilityValue.Map) return false;
        var node = Operation(value, location);
        return node.Kind switch
        {
            "area" => true,
            var name => throw location.Child(name).Error($"'{name}' is not an area a selection reads"),
        };
    }

    /// <summary>The declared area a selection's <c>in</c> names, or null when its areas are the engine's own.</summary>
    /// <param name="fields">The selection's fields.</param>
    /// <param name="areas">The areas the selection's <c>in</c> lowered to.</param>
    /// <param name="location">Where the selection is written.</param>
    internal static AbilityDeclaredArea? In(
        IReadOnlyDictionary<string, AbilityValue> fields, ImmutableArray<AbilitySearchArea> areas, AbilityLocation location)
    {
        if (areas is not [AbilitySearchArea.Declared]) return null;
        var at = location.Child("in");
        var node = Operation(fields["in"], at);
        var child = at.Child(node.Kind);
        return at.Areas.Resolve(Text(node.Argument, child), Binding.AbilityAreaUse.Open, child);
    }
}

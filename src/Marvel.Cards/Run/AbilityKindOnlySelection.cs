using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Reads a selector that names cards by kind alone.</summary>
internal static class AbilityKindOnlySelection
{
    /// <summary>The kinds a selector selects by when it has no other criterion; null for any other selector.</summary>
    internal static ImmutableArray<CardKind>? Kinds(AbilityCardSelection selection) =>
        selection is AbilityCardSelection.Filtered { Filter: var filter }
        && filter with { Kinds = [] } == new AbilityCardFilter([])
            ? filter.Kinds : null;
}

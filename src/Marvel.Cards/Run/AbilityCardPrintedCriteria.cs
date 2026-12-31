using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The filter's criteria on what a face prints beside its kind, title and set.</summary>
internal static class AbilityCardPrintedCriteria
{
    /// <summary>Whether a face prints one of the filter's classifications and its resource type.</summary>
    /// <remarks>
    /// rr:wild-resource.3: a wild icon is not another type outside a cost being paid, so a
    /// resource criterion is met only by that printed icon.
    /// </remarks>
    internal static bool ClassAndResource(AbilityCardFilter filter, string face, ICardFacts facts) =>
        (filter.Classes.IsEmpty || filter.Classes.Any(kept => CardClassification.Is(facts, face, kept)))
        && (filter.Resource is not { } resource || Resources.GeneratedBy(face, facts).Contains(resource));
}

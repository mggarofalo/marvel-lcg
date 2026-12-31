namespace Marvel.Cards.Dsl;

/// <summary>A filter's one test of a value: the card prints at least a written number of one statistic.</summary>
/// <remarks>
/// rr:printed: "The word 'printed' refers to the text, characteristic, icon, or value that is
/// physically printed on the card." A printed value is a fact of the face, so it reads the same
/// in a deck, a hand, in play and on a captured occurrence, and no projection is needed to
/// answer it. That the filter compares one with a written integer, and nothing else, is ours.
/// </remarks>
/// <param name="Field">The printed statistic: a cost, the printed resources, or a characteristic's base value.</param>
/// <param name="Matching">The one resource type counted, when the statistic is the printed resources.</param>
/// <param name="AtLeast">The written number the value must reach.</param>
public sealed record AbilityCardValueCriterion(AbilityStatistic Field, string? Matching, long AtLeast);

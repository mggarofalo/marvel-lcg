namespace Marvel.Cards.Dsl;

/// <summary>One relation of the general card selector: a test of a candidate against the cards a reference names.</summary>
/// <remarks>
/// The reference is evaluated before, and independently of, the candidate, and the candidate is
/// then tested for membership against what it named. So the filter stays a conjunction of
/// one-card tests: a relation adds no join and no predicate. That shape is ours.
/// </remarks>
/// <param name="Kind">What is asked of the candidate.</param>
/// <param name="Reference">The cards it is asked against: none, one or several.</param>
public sealed record AbilityCardRelation(AbilityCardRelationKind Kind, AbilityCardSelection Reference);

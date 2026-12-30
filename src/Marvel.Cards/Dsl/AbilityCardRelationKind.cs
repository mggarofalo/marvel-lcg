namespace Marvel.Cards.Dsl;

/// <summary>What a relation of the general card selector asks of a candidate against the cards its reference names.</summary>
/// <remarks>The set is closed and ours; the characteristic each member compares is a rule's.</remarks>
public enum AbilityCardRelationKind
{
    /// <summary>Keep a card that is a copy of none of the referenced cards (rr:copy).</summary>
    NotSameCopy,
}

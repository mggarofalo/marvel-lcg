namespace Marvel.Cards.Dsl;

/// <summary>Which card may fill one role of the occurrence a trigger answers: its subject, actor or target.</summary>
/// <remarks>
/// <para>
/// rr:triggering-condition: "A triggering condition is a specific occurrence that takes place in
/// the game." An occurrence has participants, and printed text narrows them in one of two ways:
/// it names one card ("when <b>this card</b> attacks", "when <b>the villain</b> attacks") or it
/// states what the participant is ("after <b>a minion</b> schemes", "after you play <b>a Guardian
/// ally</b>"). Exactly one of <see cref="Reference"/> and <see cref="Filter"/> is set.
/// </para>
/// <para>
/// A reference is resolved when the window asks. A filter is the general card selector's
/// criteria, tested against the facts the occurrence holds of that participant and never by
/// searching the board: a defeated ally is no longer in play to be selected, and rr:leaves-play.1
/// makes the card in the discard pile "a new copy". That split is ours.
/// </para>
/// </remarks>
/// <param name="Reference">The one card the role must be, or null.</param>
/// <param name="Filter">The criteria the role's card must meet, or null.</param>
public sealed record AbilityTriggerRole(AbilityTriggerReference? Reference, AbilityCardFilter? Filter)
{
    /// <summary>A role that must be one named card.</summary>
    public static AbilityTriggerRole Of(AbilityTriggerReference reference) => new(reference, null);

    /// <summary>A role whose card must meet a filter.</summary>
    public static AbilityTriggerRole Meeting(AbilityCardFilter filter) => new(null, filter);

    /// <summary>Whether the role must be the card carrying the ability.</summary>
    public bool IsThis => Reference == AbilityTriggerReference.This;

    /// <summary>Whether the role must be the card this ability's card is attached to.</summary>
    public bool IsAttachedTo => Reference == AbilityTriggerReference.AttachedTo;

    /// <summary>Whether the role is stated by its relation to the player the ability is offered to.</summary>
    public bool ReadsYou => Reference == AbilityTriggerReference.You || Filter is { ControlledByYou: true } or { OwnedByYou: true };
}

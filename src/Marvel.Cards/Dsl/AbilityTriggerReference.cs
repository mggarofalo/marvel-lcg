namespace Marvel.Cards.Dsl;

/// <summary>The one card a trigger role may name: the bindings a trigger can read before its ability resolves.</summary>
public enum AbilityTriggerReference
{
    /// <summary>The card carrying the ability (rr:this).</summary>
    This,

    /// <summary>The card this ability's card is attached to (rr:attach-to).</summary>
    AttachedTo,

    /// <summary>The identity of the player the ability is offered to (rr:you-your).</summary>
    You,

    /// <summary>The villain a card's text means by "the villain" (pack:mc03:new-rules).</summary>
    TheVillain,
}

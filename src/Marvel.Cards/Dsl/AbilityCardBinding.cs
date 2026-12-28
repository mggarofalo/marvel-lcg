using System.Collections.Immutable;
using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

/// <summary>Card bindings implemented by the ability resolver.</summary>
public enum AbilityCardBinding
{
    /// <summary>The authored this binding.</summary>
    This,
    /// <summary>The authored that binding.</summary>
    That,
    /// <summary>The authored trigger.actor binding.</summary>
    TriggerActor,
    /// <summary>The authored trigger.target binding.</summary>
    TriggerTarget,
    /// <summary>The authored chosen binding.</summary>
    Chosen,
    /// <summary>The resolving player's identity, only while that player is in the form the reference states.</summary>
    /// <remarks>
    /// rr:form-change-form.4 and .5: while a player is in one form, "card abilities that interact
    /// with" their identity's other form "do not interact with their identity". The form is data
    /// on the reference (<see cref="AbilityCardSelection.Bound.Form"/>), never a binding of its own.
    /// </remarks>
    IdentityInForm,
    /// <summary>The authored defeater binding.</summary>
    Defeater,
    /// <summary>The authored activatingEnemy binding.</summary>
    ActivatingEnemy,
    /// <summary>The authored defeated binding.</summary>
    Defeated,
    /// <summary>The authored you binding.</summary>
    You,
    /// <summary>The authored attachedTo binding.</summary>
    AttachedTo,
    /// <summary>The authored trigger.subject binding.</summary>
    TriggerSubject,
    /// <summary>The live defending character of the current enemy attack, if any.</summary>
    DefendingCharacter,
    /// <summary>The played physical event, while in its playing owner's discard pile.</summary>
    DiscardedEvent,
    /// <summary>The card this ability invocation most recently revealed.</summary>
    Revealed,
    /// <summary>This physical card after this ability has attached it.</summary>
    AttachedThis,
}

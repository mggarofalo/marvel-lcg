namespace Marvel.Rules.State;

/// <summary>One form a player is in, and the card whose faceup face grants it.</summary>
/// <remarks>
/// <c>rr:form-change-form.6</c>: "Cards with the '[type] form' keyword grant an
/// identity unique forms." Nothing stores a grant: it is read off the faceup
/// faces in play each time it is asked for.
/// </remarks>
/// <param name="Card">The identity, or the card carrying the form keyword.</param>
/// <param name="Type">hero, alter-ego, or the keyword's type in lower case.</param>
/// <param name="Title">The granting face's printed title, which names the form: "Dense" of "Dense mass form".</param>
public sealed record FormGrant(Card Card, string Type, string Title);

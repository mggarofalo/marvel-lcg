namespace Marvel.Cards.Dsl;

/// <summary>A form a player can be in, as a row names it.</summary>
/// <remarks>
/// rr:form-change-form: "A player can be in either hero or alter-ego form", and .6: "Cards with
/// the '[type] form' keyword grant an identity unique forms." Printed text names a keyword form by
/// the title of the face granting it and the keyword's type: "Dense mass form" is type
/// <c>mass</c>, title <c>Dense</c>. Both are card data the engine compares, never words of the DSL.
/// </remarks>
/// <param name="Type">hero, alter-ego, or a form keyword's type in lower case.</param>
/// <param name="Title">The title of the face granting the form, or null for any face granting the type.</param>
public sealed record AbilityFormName(string Type, string? Title = null);

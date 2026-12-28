using System.Collections.Immutable;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers the criteria of <c>select</c> that read the side a card shows and the way it lies: <c>form</c> and <c>faceUp</c>.</summary>
internal static class AbilityCardFaceCriteria
{
    // A form's type is card data in lower case. Only a faceup card in play grants a form
    // (rr:form-change-form.6), so a selection outside play cannot ask for one.
    internal static string? Form(IReadOnlyDictionary<string, AbilityValue> fields, ImmutableArray<AbilitySearchArea> areas, AbilityLocation location)
    {
        if (AbilityCardFilterLowering.Named(fields, "form", location) is not { } form) return null;
        if (!areas.IsEmpty) throw location.Child("form").Error("a card grants a form only in play");
        return AbilityConditionLowering.FormType(form, location.Child("form"));
    }

    // Which way a card lies is asked of the cards in play. Outside play an area is faceup or
    // facedown as a whole, except beneath a card; that no selection there asks is our refusal,
    // since no admitted row needs it.
    internal static bool? Facing(IReadOnlyDictionary<string, AbilityValue> fields, ImmutableArray<AbilitySearchArea> areas, AbilityLocation location)
    {
        if (!fields.ContainsKey("faceUp")) return null;
        if (!areas.IsEmpty) throw location.Child("faceUp").Error("'faceUp' is asked only of the cards in play");
        return AbilityEffectLowering.Boolean(fields, "faceUp", location);
    }
}

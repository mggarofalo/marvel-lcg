using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Whether a player is in the form a row names, on the live board, a projection and a trace.</summary>
/// <remarks>
/// Every reading asks <see cref="Forms"/>, which reads the faceup faces in play
/// (rr:identity, rr:form-change-form.6). A form's type and title are data compared here and
/// nowhere else, so no reading is written for one form.
/// </remarks>
internal static class AbilityFormNames
{
    /// <summary>Whether the seat is in the form on the board as it stands.</summary>
    internal static bool In(World world, int seat, AbilityFormName form) =>
        Forms.In(world, world.Seats[seat], world.Facts, form.Type, form.Title);

    /// <summary>Whether the seat is in the form once its identity shows <paramref name="identityFace"/>.</summary>
    /// <remarks>
    /// A projected step turns only the identity: a form card's own movement is refused before
    /// this is asked. So a form the identity face gives is read off that face, and a keyword
    /// form off the cards as they lie.
    /// </remarks>
    internal static bool InWithIdentityFace(World world, int seat, AbilityFormName form, string identityFace)
    {
        if (!GivenByIdentityFace(form)) return In(world, seat, form);
        return Forms.OfFace(identityFace, world.Facts) == form.Type
            && (form.Title is null || string.Equals(world.Facts.Title(identityFace), form.Title, StringComparison.Ordinal));
    }

    /// <summary>The answer a trace gives when the seat's identity may have turned to its other face.</summary>
    /// <remarks>
    /// rr:form-change-form: "A player can be in either hero or alter-ego form", so an identity
    /// that turned is in the other of the two. That says nothing of which face a titled form
    /// names once an identity has more than two, and a trace refuses to guess it.
    /// </remarks>
    internal static bool Traced(World world, int seat, AbilityFormName form, bool identityMayHaveTurned)
    {
        bool live = In(world, seat, form);
        if (!identityMayHaveTurned || !GivenByIdentityFace(form)) return live;
        if (form.Title is not null)
            throw new RulesNotImplementedException("tracing a titled identity form across a form change is not implemented");
        return !live;
    }

    /// <summary>Whether the identity's own face gives the form, so that turning the identity can change it.</summary>
    internal static bool GivenByIdentityFace(AbilityFormName form) => form.Type is Forms.Hero or Forms.AlterEgo;

    /// <summary>The form as printed text names it: "hero form", "Dense mass form".</summary>
    internal static string Phrase(AbilityFormName form) =>
        (form.Title is null ? "" : form.Title + " ") + form.Type + " form";

    /// <summary>The identity in the form, as printed text names it: "your hero", "your alter-ego".</summary>
    /// <remarks>Printed text has a noun for the two forms an identity face gives and none for a keyword form; the second wording is ours.</remarks>
    internal static string Identity(AbilityFormName form) =>
        GivenByIdentityFace(form) && form.Title is null ? "your " + form.Type : "your identity in " + Phrase(form);
}

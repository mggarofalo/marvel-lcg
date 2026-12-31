using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>What the general selector keeps of the cards a projected step turned to another face.</summary>
/// <remarks>
/// rr:form-change-form: an identity that changes form turns to its other face, and its kind and
/// title are then that face's. A projection records the face and leaves the card as it lies, so a
/// filter on kind, title, form or a printed value is asked of the projected face. The filter's other criteria do not
/// change with a face.
/// </remarks>
internal static class AbilityProjectedFaces
{
    /// <summary>The live selection, less turned cards whose projected face fails the filter, with those whose face now meets it.</summary>
    internal static IEnumerable<Card> Turned(
        AbilityCardFilter filter, AreaProjectionState state, AbilityAdmissionContext context, IEnumerable<Card> selected)
    {
        var turned = state.Faces.Keys.Where(id => state.Faces[id] != context.World.Cards[id].FaceId).ToHashSet();
        if (turned.Count == 0 || !ReadsFace(filter)) return selected;
        // The criteria a face does not decide: control, ownership, the excluded card and reach.
        var others = filter with { Kinds = [], Title = null, Form = null, EngagedWith = null, Value = null };
        return selected.Where(card => !turned.Contains(card.ObjectId))
            .Concat(AbilityCardFilters.Board(others, context.Query)
                .Where(card => turned.Contains(card.ObjectId) && !state.Departed.Contains(card.ObjectId)
                    && card.FaceUp && filter.FaceUp is not false && Meets(filter, state.Faces[card.ObjectId], context.World)));
    }

    private static bool ReadsFace(AbilityCardFilter filter) =>
        !filter.Kinds.IsEmpty || filter.Title is not null || filter.Form is not null || filter.Value is not null;

    // The criteria the projected face decides: the form it grants, its kind and title, and a value it prints.
    private static bool Meets(AbilityCardFilter filter, string face, World world) =>
        AbilityCardFilters.GrantsForm(filter, face, world.Facts)
        && AbilityCardFilters.Printed(filter, world.Facts.Kind(face), world.Facts.Title(face))
        && AbilityCardFilters.PrintedOn(new AbilityCardFilter([]) { Value = filter.Value }, face, world);
}

using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>What the general selector keeps of the cards a projected step turned to another face.</summary>
/// <remarks>
/// rr:form-change-form: an identity that changes form turns to its other face, and its kind and
/// title are then that face's. A projection records the face and leaves the card as it lies, so a
/// filter on kind, title or form is asked of the projected face. The filter's other criteria do not
/// change with a face.
/// </remarks>
internal static class AbilityProjectedFaces
{
    /// <summary>The live selection, less turned cards whose projected face fails the filter, with those whose face now meets it.</summary>
    internal static IEnumerable<Card> Turned(
        AbilityCardFilter filter, AreaProjectionState state, AbilityAdmissionContext context, IEnumerable<Card> selected)
    {
        var turned = state.Faces.Keys.Where(id => state.Faces[id] != context.World.Cards[id].FaceId).ToHashSet();
        if (turned.Count == 0 || (filter.Kinds.IsEmpty && filter.Title is null && filter.Form is null)) return selected;
        var facts = context.World.Facts;
        // The criteria a face does not decide: control, ownership, the excluded card and reach.
        var others = filter with { Kinds = [], Title = null, Form = null, EngagedWith = null };
        return selected.Where(card => !turned.Contains(card.ObjectId))
            .Concat(AbilityCardFilters.Board(others, context.Query)
                .Where(card => turned.Contains(card.ObjectId) && !state.Departed.Contains(card.ObjectId)
                    && card.FaceUp && filter.FaceUp is not false && AbilityCardFilters.GrantsForm(filter, state.Faces[card.ObjectId], facts)
                    && AbilityCardFilters.Printed(filter, facts.Kind(state.Faces[card.ObjectId]), facts.Title(state.Faces[card.ObjectId]))));
    }
}

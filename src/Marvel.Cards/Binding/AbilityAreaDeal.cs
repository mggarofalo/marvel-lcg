using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Binding;

/// <summary>Holds the cards dealt into one game to the declared areas that game brings.</summary>
/// <remarks>
/// A declared area belongs to the scenario row, encounter set or identity that brings it.
/// A card whose row names an area nothing in this game brings would reach a place this
/// game does not have, so creating the game raises rather than deal it; no rule covers
/// a card played outside the product that defines its place, and the refusal is ours.
/// </remarks>
public static class AbilityAreaDeal
{
    /// <summary>Raises unless every declared area the dealt faces name is brought, and bound.</summary>
    /// <param name="program">The lowered book.</param>
    /// <param name="faces">Every printed face dealt into the game.</param>
    /// <param name="brought">The declared areas the game brings.</param>
    /// <exception cref="RulesNotImplementedException">A dealt face names an area the game does not bring.</exception>
    public static void Require(AbilityProgram program, IEnumerable<string> faces, AreaDeclarations brought)
    {
        ArgumentNullException.ThrowIfNull(program);
        ArgumentNullException.ThrowIfNull(faces);
        ArgumentNullException.ThrowIfNull(brought);
        foreach (string face in faces.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            if (!program.AreasNamed.TryGetValue(face, out var ids)) continue;
            if (!program.AreasBound)
                throw new InvalidOperationException(
                    $"'{face}' names the declared area '{ids[0]}', and the book was lowered without the setup dataset's declarations");
            foreach (string id in ids)
            {
                if (brought.Find(id) is null)
                    throw new RulesNotImplementedException(
                        $"'{face}' names the declared area '{id}', which no scenario, encounter set or identity of this game brings");
            }
        }
    }
}

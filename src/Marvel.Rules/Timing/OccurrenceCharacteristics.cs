using System.Collections.Immutable;

namespace Marvel.Rules.Timing;

/// <summary>What a participant of an occurrence looked like when its facts were last captured.</summary>
/// <remarks>
/// A trigger that filters a participant by title, trait, set or classification reads these, not
/// the board. rr:leaves-play.1: "When a card leaves play, there is no memory of its previous
/// state and it is considered to be a new copy of the card", so the card lying in a discard pile
/// is not the participant, and what the participant was is kept here. Keeping it on the
/// occurrence, and when it is captured (<see cref="OccurrenceRoleCapture"/>), are the engine's choices.
/// </remarks>
/// <param name="FaceId">The face the card showed, which its printed set and classification follow.</param>
/// <param name="Title">The card's current title.</param>
/// <param name="Traits">The card's current traits, printed and granted (rr:traits.1).</param>
/// <param name="InPlay">Whether the card was in play.</param>
/// <param name="Incarnation">Which copy of the card this was.</param>
public sealed record OccurrenceCharacteristics(
    string FaceId, string Title, ImmutableArray<string> Traits, bool InPlay, int Incarnation);

using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>A support or an upgrade an effect puts into play, and the player who puts it.</summary>
/// <param name="Card">The card entering.</param>
/// <param name="EntrySeat">The player putting it into play, who makes any choice of place.</param>
/// <param name="Stated">The controller the effect itself names, if it names one.</param>
/// <param name="Trigger">What caused the entry, for the events.</param>
/// <param name="Binding">Captures the entered incarnation for an ability that goes on to refer to the card.</param>
internal sealed record PlacedEntryRequest(Card Card, int EntrySeat, int? Stated, string Trigger, AllyEntryBinding? Binding = null);

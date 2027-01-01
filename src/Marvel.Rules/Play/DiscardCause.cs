namespace Marvel.Rules.Play;

/// <summary>Why a card is being discarded, as the event stream reports it.</summary>
/// <param name="Trigger">What caused the discard.</param>
/// <param name="Verb">The semantic reason the card moves.</param>
/// <param name="Subject">The card's effective public name before it moves, when a reader needs it.</param>
internal readonly record struct DiscardCause(string Trigger, string Verb, string? Subject);

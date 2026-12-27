namespace Marvel.Cards.Dsl;

/// <summary>The cards an earlier part of the same ability acted on "this way".</summary>
/// <remarks>
/// rr:non-numerical-variable: a card ability may assign a value to X; a
/// receipt is the part of the ability whose cards define it. A receipt is a
/// list that only grows while its ability resolves: each cost and each effect
/// of the ability adds the cards it acted on, where a choice replaces the card
/// <c>chosen</c> names. A measure reads every card of the list; a card position
/// reads the cards of it that are still those cards. That a receipt accumulates
/// and a choice replaces is ours.
/// </remarks>
public enum AbilityReceipt
{
    /// <summary>Physical cards this ability discarded, as costs or effects, in resolution order.</summary>
    Discarded,
    /// <summary>Physical cards this ability exhausted, to pay its chosen-exhaustion cost or by an effect, each once.</summary>
    Exhausted,
}

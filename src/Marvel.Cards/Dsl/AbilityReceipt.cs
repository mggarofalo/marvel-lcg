namespace Marvel.Cards.Dsl;

/// <summary>The cards an earlier part of the same ability acted on "this way".</summary>
/// <remarks>
/// rr:non-numerical-variable: a card ability may assign a value to X; a
/// receipt is the part of the ability whose cards define it.
/// </remarks>
public enum AbilityReceipt
{
    /// <summary>Physical cards this ability discarded, as costs or effects, in resolution order.</summary>
    Discarded,
    /// <summary>Physical cards selected and exhausted to pay this ability's chosen-exhaustion cost.</summary>
    Exhausted,
}

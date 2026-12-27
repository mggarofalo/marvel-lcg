namespace Marvel.Cards.Dsl;

/// <summary>Where the cards an effect record acts on may be.</summary>
internal enum AbilitySubjectArea
{
    /// <summary>Only in play (rr:in-play-and-out-of-play.4).</summary>
    Play,

    /// <summary>In play or outside it: the record's instruction itself refers to where the card is.</summary>
    AnyArea,
}

namespace Marvel.Rules.Play;

/// <summary>The parts of leaving play that one way of moving a card carries out.</summary>
[Flags]
public enum DepartureParts
{
    /// <summary>Only the move itself.</summary>
    None = 0,

    /// <summary>The card's constant abilities end, and what they held in force is settled.</summary>
    Constants = 1,

    /// <summary><c>rr:leaves-play.2</c>: "Discard each card attached to or tucked under that card."</summary>
    Attachments = 2,

    /// <summary>Lasting effects on the card end and an acceleration token on it is removed.</summary>
    LeavingState = 4,

    /// <summary>Every part.</summary>
    All = Constants | Attachments | LeavingState,
}

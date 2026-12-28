namespace Marvel.Rules.Play;

/// <summary>Which of a card's two stored facts a flip changes, and to what.</summary>
/// <remarks>
/// A card stores the side that shows and whether it lies faceup; <c>rr:flip</c>
/// changes one of them. That a flip is spelt as one of two destinations is ours.
/// </remarks>
public abstract record CardTurn
{
    private CardTurn() { }

    /// <summary>The card shows another of its printed sides.</summary>
    /// <param name="Face">The printed id of the side that will show.</param>
    public sealed record Side(string Face) : CardTurn;

    /// <summary>The card lies faceup or facedown where it is, showing the same side.</summary>
    /// <param name="FaceUp">How it will lie.</param>
    public sealed record Facing(bool FaceUp) : CardTurn;
}

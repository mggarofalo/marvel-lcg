using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>The committed original price of one physical card entering play.</summary>
/// <remarks>The engine chooses an occurrence-owned receipt, reconstructed by command replay.
/// It describes the card play, never an interrupt or response ability cost.</remarks>
public sealed record PlayedCardPayment(int Card, int Incarnation, int Player, string Paid)
{
    /// <summary>How many resources of one type this receipt records for the card's current entry by this player.</summary>
    public int Count(Card source, int player, char resource) =>
        source.ObjectId == Card && source.Incarnation == Incarnation && player == Player
            ? Paid.Count(paid => paid == resource) : 0;
}

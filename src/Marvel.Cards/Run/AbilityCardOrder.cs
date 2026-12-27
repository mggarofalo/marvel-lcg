using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The one order in which the general card selector yields the cards in play.</summary>
/// <remarks>
/// <para>
/// The identities come first, in player order: rr:in-player-order, "the first player performs
/// their part of the sequence first, followed by the other players in clockwise order." Every
/// other card follows as the board holds it: area by area as the world made them, each from its
/// first card to its last.
/// </para>
/// <para>
/// The order is ours. No rule orders the cards one effect affects or the options a choice offers:
/// rr:each-player.1 gives the first player the order in which players resolve an effect, and
/// rr:first-player.3 the order of simultaneous effects, and the engine asks neither. A choice
/// offers its candidates in this order and a recorded game holds it, so it is one order with one
/// owner, and a function of the world's state alone.
/// </para>
/// </remarks>
internal static class AbilityCardOrder
{
    /// <summary>Puts <paramref name="cards"/>, given as the board holds them, into the selector's order.</summary>
    internal static IEnumerable<Card> InPlay(World world, IEnumerable<Card> cards)
    {
        var turns = new Dictionary<int, int>();
        foreach (int seat in world.PlayerOrder)
            if (world.Seats[seat].IdentityCard is { } identity) turns[identity.ObjectId] = turns.Count;
        // The sort is stable: every card that is not a playing identity keeps its place after them.
        return cards.OrderBy(card => turns.GetValueOrDefault(card.ObjectId, int.MaxValue));
    }

    /// <summary>Whether <paramref name="card"/> is the identity of a player who is out of the game.</summary>
    /// <remarks>
    /// rr:player-elimination.6: "effects that refer to the players in the game ignore eliminated
    /// players", and an identity stands for its player. Step 5 of the same rule removes the
    /// identity from the game; an elimination under way has marked the seat and not yet removed it.
    /// </remarks>
    internal static bool IsEliminatedIdentity(World world, Card card) =>
        world.Seats.Any(seat => seat.Eliminated && seat.IdentityCard?.ObjectId == card.ObjectId);
}

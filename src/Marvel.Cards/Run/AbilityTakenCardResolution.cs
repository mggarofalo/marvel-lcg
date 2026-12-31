using Marvel.Cards.Dsl;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityResolutionAdmission;

namespace Marvel.Cards.Run;

/// <summary>How completely cards taken at random from a hand are taken: a count against how many it holds.</summary>
/// <remarks>
/// Which cards are taken is not known until they are, but how many a hand holds is public,
/// and that alone says whether every card asked for is there. Reading only the count is ours.
/// </remarks>
internal static class AbilityTakenCardResolution
{
    /// <summary>A random discard from hand: the other cards each hand holds against the count; null for any other instruction.</summary>
    /// <remarks>The card resolving is not one of the cards in its player's hand, wherever the board still shows it.</remarks>
    internal static AdmissionResolution? AtRandom(AbilityEffect node, AbilityAdmissionScope cast) =>
        node is AbilityEffect.CardAction
        {
            Instruction: AbilityCardInstruction.Discard, Selection: AbilityCardSelection.AtRandom random,
        }
            ? CombinedOutcomes(Seats(random.Players, cast).Select(seat => ResolutionOfAmount(
                seat >= 0 ? cast.World.Seats[seat].Hand.Cards.Count(card => card != cast.Source) : 0,
                Amount(random.Count, cast))))
            : null;
}

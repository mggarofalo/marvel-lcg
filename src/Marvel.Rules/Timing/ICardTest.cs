using Marvel.Rules.State;

namespace Marvel.Rules.Timing;

/// <summary>Criteria one card either meets or does not, stated by whoever made the effect that carries them.</summary>
/// <remarks>
/// The rules layer asks; it does not know how the criteria were written. That the criteria
/// arrive as an object to ask, and not as a list of fields this layer reads, is our choice.
/// </remarks>
public interface ICardTest
{
    /// <summary>Whether the card meets the criteria on the board as it stands.</summary>
    bool Meets(World world, Card card);
}

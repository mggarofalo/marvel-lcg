using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Rules.Timing;
/// <summary>
/// One entry in the continuous effect list.
/// </summary>
/// <remarks>
/// <para>
/// <b>Data, not a closure.</b> A lasting effect outlives the card that made it
/// and has to survive a save, so an entry has to be something that can be
/// written down. Anything holding a delegate could not be. What an entry
/// <i>does</i> is decided by reading <see cref="Kind"/> and
/// <see cref="Amount"/>, which is a small price for a game that can be put down
/// and picked up.
/// </para>
/// </remarks>
/// <param name="Source">How it got here, and therefore how it leaves.</param>
/// <param name="Kind">What it does — a stat name for a modifier, an ability id otherwise.</param>
/// <param name="Amount">Its magnitude, where it has one.</param>
/// <param name="Card">
/// The card whose text created it. For a constant ability this is the card that
/// must stay in play; for a lasting effect it is provenance only, and may name a
/// card that has already gone to the discard.
/// </param>
/// <param name="Affects">The object id this applies to, or <c>null</c> for a board-wide effect.</param>
/// <param name="Scope">
/// A live affected-set rule, or empty when <paramref name="Affects"/> names
/// the affected object directly. Kept as data so the rule can be re-evaluated
/// after a save and when another card enters play.
/// </param>
/// <param name="Lasts">
/// How long, as the card states it. <see cref="Duration.WhileInPlay"/> for a
/// constant ability, which states no duration of its own.
/// </param>
public sealed record ContinuousEffect(
    EffectSource Source,
    string Kind,
    long Amount = 0,
    int? Card = null,
    int? Affects = null,
    Duration? Lasts = null,
    string Scope = "")
{
    /// <summary>A live magnitude; null means the fixed Amount applies.</summary>
    public ContinuousAmount? LiveAmount { get; init; }

    /// <summary>Only matching played cards may consume this cost reduction.</summary>
    public CardCostFilter? CostFilter { get; init; }

    /// <summary>The class of activities this effect holds for; null when it holds whatever its card does.</summary>
    public ActivityClass? Class { get; init; }

    /// <summary>Whether this modifies whichever statistic its activity, a use of a basic power, is made with.</summary>
    /// <remarks>
    /// "+2 to that power for this use": <see cref="Kind"/> is the statistic in use when the effect
    /// was made, and the effect moves with the use if an ability then has it made with another
    /// (<see cref="Play.ThwartStatSubstitution"/>). A named statistic, "+2 THW for that thwart",
    /// does not follow (rr:modifiers.6).
    /// </remarks>
    public bool FollowsBasicPower { get; init; }

    /// <summary>The original in-play copy named by a delayed discard.</summary>
    public int? TargetIncarnation { get; init; }

    /// <summary>Whether the numeric amount defines the base or modifies it.</summary>
    public ContinuousValueRole ValueRole { get; init; }

    /// <summary>The attack, thwart or activation whose duration and damage own this effect.</summary>
    public Activity? Activity => Lasts?.Activity;

    /// <summary>An ability occurrence waiting to schedule the activation that will own this effect.</summary>
    public int? AwaitingActivation { get; init; }

    /// <summary>Apply to each qualifying recipient until the owning period ends.</summary>
    public bool RepeatsWithinDuration { get; init; }

    /// <summary>A live set containing the characters one player controls.</summary>
    public const string CharactersControlledBy = "charactersControlledBy";

    /// <summary>A live set of in-play characters with the named effective trait.</summary>
    public const string CharactersWithTrait = "charactersWithTrait:";

    /// <summary>
    /// Always <see cref="TimingPriority.Continuous"/>.
    /// </summary>
    /// <remarks>
    /// All three sources share one tier, and the rules say so separately for
    /// each: <c>rr:ability.step.1</c> lists them together,
    /// <c>rr:delayed-effect.1.1</c> gives delayed effects "the same timing
    /// priority as constant effects", and <c>rr:lasting-effects.2</c> says a
    /// lasting effect "is treated as if it was a constant ability and has the
    /// same timing priority".
    /// </remarks>
    public static TimingPriority Priority => TimingPriority.Continuous;

    /// <summary>Whether this effect modifies the named card right now.</summary>
    public bool AppliesTo(World world, Card card)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(card);

        if (Scope.Length == 0)
        {
            return Affects == card.ObjectId;
        }

        if (Scope.StartsWith(CharactersWithTrait, StringComparison.Ordinal))
            return DeckTypes.IsInPlay(card.Area.Type)
                && CardKinds.IsCharacter(EffectiveCards.Kind(card, world.Facts))
                && Traits.Has(world, card, Scope[CharactersWithTrait.Length..], world.Facts);

        if (!string.Equals(Scope, CharactersControlledBy, StringComparison.Ordinal))
        {
            throw new RulesNotImplementedException(
                $"continuous-effect scope '{Scope}' is not implemented");
        }

        return AppliesToControlledCharacter(world, card);
    }

    private bool AppliesToControlledCharacter(World world, Card card)
    {
        if (Affects is not int identity
            || identity < 0
            || identity >= world.Cards.Count)
        {
            return false;
        }

        var player = world.Seats.FirstOrDefault(seat => seat.IdentityCard.ObjectId == identity);
        return player is not null
            && (card.ObjectId == identity
                || (EffectiveCards.Kind(card, world.Facts) == CardKind.Ally
                    && card.Area.Type == DeckType.AlliesArea
                    && card.Area.PlayArea == PlayArea.Of(player.Index)));
    }
}

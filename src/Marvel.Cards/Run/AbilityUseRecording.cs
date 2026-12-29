using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

// The narrow mutable counterpart to AbilityAvailability: it records one use
// after payment has committed, using the same stable identities availability
// inspected before initiation.
internal static class AbilityUseRecording
{
    internal static void Record(
        World world, AbilityProgram program, Card card, CompiledCardAbility ability,
        Occurrence? occurrence = null)
    {
        int index = AbilityAvailability.IndexOf(program, card, ability);
        if (ability.Limit is not null)
        {
            world.Effects.Register(new ContinuousEffect(
                EffectSource.LastingEffect,
                Kind: AbilityAvailability.Spent(card, ability, index),
                Card: card.ObjectId, Affects: card.ObjectId,
                Lasts: Duration.UntilEndOf(ability.LimitPeriod == AbilityLimitPeriod.Phase
                    ? TimingPoints.EndOfPhase : TimingPoints.EndOfRound)));
        }

        if (ability.Maximum is not { } maximum) return;
        Duration lasts = maximum.Period switch
        {
            MaximumPeriod.Round => Duration.UntilEndOf(TimingPoints.EndOfRound),
            MaximumPeriod.Phase => Duration.UntilEndOf(TimingPoints.EndOfPhase),
            MaximumPeriod.Game or MaximumPeriod.Instance => Duration.WhileInPlay,
            MaximumPeriod.Attack or MaximumPeriod.Activation => During(world,
                AbilityAvailability.MaximumActivity(world, maximum.Period, occurrence)!.Value),
            _ => throw new ArgumentOutOfRangeException(nameof(ability)),
        };
        world.Effects.Register(new ContinuousEffect(
            EffectSource.LastingEffect,
            Kind: AbilityAvailability.MaximumSpent(world, card, maximum.Period, occurrence),
            Card: card.ObjectId, Lasts: lasts));
    }

    // A use is counted against one attack or activation and its record ends with it. A use made
    // in the response window after a player's attack has ended is still counted against that
    // attack, which can no longer end the record; no attack or activation outlasts its phase, so
    // the record ends with the phase. That bound is ours.
    private static Duration During(World world, Activity activity) => Activities.InProgress(world, activity)
        ? Duration.During(activity)
        : Duration.UntilEndOf(TimingPoints.EndOfPhase) with { Activity = activity };
}

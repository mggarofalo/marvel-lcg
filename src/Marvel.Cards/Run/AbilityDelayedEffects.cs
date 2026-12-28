using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

/// <summary>Registers delayed instructions with the attack or activation they wait on.</summary>
internal static class AbilityDelayedEffects
{
    internal static void Register(AbilityEffect.DelayedStun delayed, AbilityImmediateContext context)
    {
        var occurrence = context.Admission.Query.Occurrence;
        // An attack instruction written before its attack exists (Stampede, 01106) waits for
        // the attack its own ability goes on to schedule.
        bool awaits = delayed.During == ActivityKind.Attack && !occurrence.Conditions.Contains(Steps.AttackInitiated);
        Activity? owner = delayed.During is { } kind && !awaits ? AbilityLastingDuration.During(context.Admission, kind) : null;
        if (owner is { Enemy: false })
            throw new RulesNotImplementedException(
                $"'{context.Admission.Source.FaceId}' would stun what a player's attack damages, which is not implemented");
        context.Admission.World.Effects.Register(new ContinuousEffect(
            EffectSource.DelayedEffect,
            Kind: delayed.HeroOnly ? DelayedEffects.StunTheDamagedHero : DelayedEffects.StunTheSubject,
            Card: context.Admission.Source.ObjectId, Affects: null,
            Lasts: new Duration(OnCondition: Steps.DamageDealt, Uses: delayed.During is null ? 1 : null) { Activity = owner })
        {
            RepeatsWithinDuration = delayed.During is not null,
            AwaitingActivation = awaits ? occurrence.Id : null,
        });
    }

    internal static void Register(AbilityEffect.DelayedDiscard delayed, AbilityImmediateContext context,
        Func<AbilityCardSelection, Card?> find)
    {
        var target = find(delayed.Card) ?? throw new RulesNotImplementedException(
            $"'{context.Admission.Source.FaceId}' would delay a discard of a card that is not there");
        // "At the end of this attack": the attack the ability answers, however attacks nest.
        Activity? owner = delayed.Condition == Steps.AttackEnds
            ? AbilityLastingDuration.During(context.Admission, ActivityKind.Attack) : null;
        context.Admission.World.Effects.Register(new ContinuousEffect(
            EffectSource.DelayedEffect, Kind: DelayedEffects.DiscardFromPlay,
            Card: context.Admission.Source.ObjectId, Affects: target.ObjectId,
            Lasts: Duration.NextTime(delayed.Condition) with { Activity = owner }));
    }

}

using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Gives one card a characteristic for the period a grant names.</summary>
/// <remarks>
/// rr:lasting-effects.6: a lasting effect "can only be initiated during that time period", so a
/// grant outside its period raises. Most grants register a continuous effect that ends with the
/// period. Two write elsewhere: blanking ends the card's constants as it registers, and a use
/// that deals its ally no consequential damage marks the step that use queued.
/// </remarks>
internal static class AbilityLastingGrant
{
    internal static void Apply(AbilityCardSelection selection, string kind, AbilityNumber amount, AbilityGrantPeriod until,
        AbilityImmediateContext context, Func<AbilityCardSelection, Card?> find, Func<AbilityNumber, long> resolveAmount)
    {
        World world = context.Admission.World;
        var target = find(selection) ?? throw new RulesNotImplementedException(
            $"'{context.Admission.Source.FaceId}' would grant to a card that is not there");
        if (!AbilityAdmission.LastingPeriodIsOpen(until, context.Admission))
            throw new RulesNotImplementedException(
                $"'{context.Admission.Source.FaceId}' begins a lasting effect outside its named period");
        if (kind == PrintedText.Blanked)
        {
            var ending = world.Effects.PreflightConstantsEnding(target, includeHostedCards: false);
            using var departure = ending.Begin();
            world.Effects.Register(PrintedText.UntilEndOfPhase(world, context.Admission.Source, target));
            ending.Complete(context.Trigger, context.Events);
            return;
        }
        if (kind == ConsequentialDamageWaiver.Field)
        {
            ConsequentialDamageWaiver.Waive(world, context.Admission.Query.Occurrence, target);
            return;
        }
        (kind, bool follows) = BasicUse.Modified(world, context.Admission.Query.Occurrence, kind);
        var liveAmount = AbilityLastingAmount.Capture(amount, context.Admission);
        if (liveAmount is not null && kind is not ("attack" or "scheme" or "boost_const"))
            throw new RulesNotImplementedException($"live lasting field '{kind}' is not implemented");
        world.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect, Kind: kind,
            Amount: liveAmount is null ? resolveAmount(amount) : 0, Card: context.Admission.Source.ObjectId,
            Affects: target.ObjectId, Lasts: AbilityLastingDuration.For(context.Admission, target, until)) { LiveAmount = liveAmount, FollowsBasicPower = follows });
        if (string.Equals(kind, "stalwart", StringComparison.Ordinal))
            Statuses.RemoveAfflictionsIfStalwart(world, world.Facts, target, context.Trigger, context.Events);
    }
}

using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

/// <summary>Turns the period a grant names into the duration its lasting effect carries.</summary>
internal static class AbilityLastingDuration
{
    // The authored next-turn form prohibition always targets the resolving identity.
    internal static Duration For(AbilityAdmissionContext context, Card target, AbilityGrantPeriod period) => period switch
    {
        AbilityGrantPeriod.Until { TimingPoint: TimingPoints.EndOfNextPlayerTurn } =>
            Duration.UntilNextTurnEnds(context.World.Seats.Single(seat => seat.IdentityCard == target).Index),
        AbilityGrantPeriod.Until until => Duration.UntilEndOf(until.TimingPoint),
        AbilityGrantPeriod.During during => Duration.During(During(context, during.Activity)),
        _ => throw new InvalidOperationException("Unknown grant period"),
    };

    /// <summary>The one attack, thwart or activation an effect begun by this ability lasts for.</summary>
    /// <remarks>rr:lasting-effects.6: it "can only be initiated during that time period".</remarks>
    internal static Activity During(AbilityAdmissionContext context, ActivityKind kind) =>
        Find(context, kind)
        ?? throw new RulesNotImplementedException(
            $"'{context.Source.FaceId}' begins an effect lasting for {Name(kind)} outside one");

    /// <summary>The activity of one kind in progress where the effect stands, or null when there is none.</summary>
    /// <remarks>
    /// Decided by position, innermost first. An effect standing in a labelled attack's or
    /// thwart's own effect names that attack or thwart, and nothing once it is over. Elsewhere
    /// it names the activity its ability answers, else the innermost one in progress
    /// (<see cref="Activities.For"/>). The order is ours.
    /// </remarks>
    internal static Activity? Find(AbilityAdmissionContext context, ActivityKind kind) =>
        Activities.For(context.World, Stands(context, kind) ? context.PowerOccurrence : context.Query.Occurrence, kind);

    // Whether the effect stands in the effect of a labelled power of this kind that has begun.
    private static bool Stands(AbilityAdmissionContext context, ActivityKind kind) =>
        context.PowerOccurrence is not null && context.Power == kind switch
        {
            ActivityKind.Attack => BasicPowers.AttackVerb,
            ActivityKind.Thwart => BasicPowers.ThwartVerb,
            _ => null,
        };

    /// <summary>"this attack", "this thwart", "this activation".</summary>
    internal static string Name(ActivityKind kind) => kind switch
    {
        ActivityKind.Attack => "this attack",
        ActivityKind.Thwart => "this thwart",
        ActivityKind.Activation => "this activation",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}

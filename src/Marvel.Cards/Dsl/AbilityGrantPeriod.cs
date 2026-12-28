using Marvel.Rules.Timing;

namespace Marvel.Cards.Dsl;

/// <summary>How long a grant that a resolving ability makes stays in force.</summary>
/// <remarks>
/// rr:lasting-effects: an effect lasts "for a specified duration (such as 'until the end of the
/// phase' or 'until the end of this attack')". The first is a point every game reaches; the
/// second is the end of one particular activity.
/// </remarks>
public abstract record AbilityGrantPeriod
{
    private AbilityGrantPeriod() { }

    /// <summary>Until a timing point of the round (rr:lasting-effects.5).</summary>
    public sealed record Until(string TimingPoint) : AbilityGrantPeriod;

    /// <summary>For the attack, thwart or activation in progress, and no longer.</summary>
    public sealed record During(ActivityKind Activity) : AbilityGrantPeriod;
}

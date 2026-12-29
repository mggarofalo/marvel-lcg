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

    /// <summary>For the use of a basic power the ability answers, an attack or a thwart, and no longer.</summary>
    /// <remarks>
    /// "for this use": rr:basic-power.1 lists the powers, and the use of one is the basic attack
    /// or thwart itself (ruling:cb11e1c1799d63a8: "any 'for this use/thwart' abilities modifying
    /// THW have expired" once the thwart has finished). Which of the two is known only when the
    /// ability answers, so the period names the use and not a kind of activity.
    /// </remarks>
    public sealed record BasicPower : AbilityGrantPeriod;
}

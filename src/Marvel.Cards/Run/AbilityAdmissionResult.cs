using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

// What admission answers. It is returned explicitly and never aliases AbilityResolutionState.
internal sealed record AbilityAdmissionResult(bool IsAdmissible)
{
    internal static AbilityAdmissionResult Rejected => new(false);
    internal static AbilityAdmissionResult Admitted => new(true);
}

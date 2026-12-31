using System.Runtime.CompilerServices;

namespace Marvel.Acceptance.Tests;

/// <summary>Turns on the engine's cost differential for every test in this assembly.</summary>
/// <remarks>
/// With it on, each time the engine asks whether a cost can be paid it also asks each part's
/// effect record, and a difference it cannot explain raises in the test that reached it. The
/// switch name is the engine's <c>AbilityCostDifferential.Switch</c>.
/// </remarks>
internal static class CostDifferentialSwitch
{
    [ModuleInitializer]
    internal static void TurnOn() => AppContext.SetSwitch("Marvel.Cards.CostDifferential", true);
}

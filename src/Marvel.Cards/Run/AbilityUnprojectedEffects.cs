using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>Refuses, before an ability is offered or resolved, the shapes no projection follows.</summary>
/// <remarks>
/// Each shape is one whose effect on the board a later step would have to read and no trace
/// records. Raising here keeps a row that loads from being judged on a board it has changed.
/// </remarks>
internal static class AbilityUnprojectedEffects
{
    internal static void Require(AbilityEffect effect)
    {
        AbilityFormDestinationResolver.RequireStandalone(effect);
        AbilityFlips.RequireLast(effect);
    }
}

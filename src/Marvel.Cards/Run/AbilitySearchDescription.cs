using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>Describes a search without consulting hidden candidates.</summary>
internal static class AbilitySearchDescription
{
    internal static string? Action(AbilityEffect effect) =>
        effect is AbilityEffect.Search search ? AbilityFramePhrases.SearchCaption(search) : null;
}

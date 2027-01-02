using Marvel.Cards.Dsl;
using static Marvel.Cards.Run.AbilitySelectionPhrase;

namespace Marvel.Cards.Run;

/// <summary>The words for an effect that makes enemies activate.</summary>
internal static class AbilityActivationPhrases
{
    internal static string ActivateEnemies(AbilityEffect.ActivateEnemies activate) =>
        $"make {(activate.ChooseOneEnemy ? "one of " : "")}{Of(activate.Enemies)} {ActivationVerb(activate.Kind)}"
        + (activate.Against is { } against ? $" against {Of(against)}"
            : activate.Kind == AbilityActivationKind.ByForm ? " against you" : "")
        + (activate.Kind == AbilityActivationKind.ByForm
            ? ": attack if that player is in hero form, scheme if in alter-ego form" : "");

    private static string ActivationVerb(AbilityActivationKind kind) => kind switch
    {
        AbilityActivationKind.Attack => "attack",
        AbilityActivationKind.Scheme => "scheme",
        AbilityActivationKind.ByForm => "activate",
        _ => throw new InvalidOperationException("Unknown activation kind"),
    };
}

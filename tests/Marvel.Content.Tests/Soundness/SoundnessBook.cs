using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Content.Tests.Cards;

namespace Marvel.Content.Tests.Soundness;

/// <summary>The shipped program with the mover's abilities replaced by one generated Action.</summary>
/// <remarks>
/// The generated row is parsed and lowered on its own, exactly as the shipped book's rows
/// are; only the joining is done here, so the shipped book is lowered once rather than once
/// per program. Every other card keeps its shipped abilities, so a revealed encounter card
/// or a villain's constant still resolves.
/// </remarks>
internal static class SoundnessBook
{
    /// <summary>Black Cat: an ally in Spider-Man's deck, whose own abilities the generated one replaces.</summary>
    internal const string Mover = "01002";

    /// <summary>Lowers the effect as the mover's Action and joins it to the shipped program.</summary>
    /// <exception cref="AbilityException">The loader refuses the program.</exception>
    internal static AbilityProgram Program(string effect)
    {
        var local = AbilityLowering.Book(AbilityCatalog.Parse("{\"cards\":[{\"card\":\"" + Mover + "\",\"abilities\":[{"
            + "\"trigger\":{\"event\":\"WhenActionTriggered\",\"timing\":\"Action\",\"subject\":\"this\"},"
            + "\"effect\":" + effect + "}]}]}"));
        var shipped = AuthoredCards.Program;
        return new AbilityProgram(
            [.. shipped.Abilities.Where(ability => ability.Card != Mover), .. local.Abilities],
            shipped.Authored.Union(local.Authored),
            shipped.AttachTo,
            shipped.ControlledByFirstPlayer,
            shipped.PlacementOnly,
            shipped.CounterPools,
            shipped.Effects.Where(pair => pair.Key.Card != Mover).Concat(local.Effects).ToImmutableDictionary())
        {
            SchemeDestinations = shipped.SchemeDestinations,
            HandResourceForms = shipped.HandResourceForms,
            Expansions = shipped.Expansions.Where(pair => pair.Key.Card != Mover).Concat(local.Expansions).ToImmutableDictionary(),
        };
    }
}

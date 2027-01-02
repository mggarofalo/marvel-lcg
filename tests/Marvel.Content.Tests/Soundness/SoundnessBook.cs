using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Content.Tests.Cards;

namespace Marvel.Content.Tests.Soundness;

/// <summary>The shipped program with some cards' abilities replaced by generated ones.</summary>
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

    /// <summary>Lowers the effect, and the condition if one is given, as the mover's Action and joins it to the shipped program.</summary>
    /// <param name="effect">The effect's DSL text.</param>
    /// <param name="when">The ability's condition, or null.</param>
    /// <param name="macros">A macros section the effect may use, or null.</param>
    /// <param name="cost">The cost before the ability's arrow, or null.</param>
    /// <exception cref="AbilityException">The loader refuses the program.</exception>
    internal static AbilityProgram Program(string effect, string? when = null, string? macros = null, string? cost = null) =>
        Join("{" + (macros is null ? "" : "\"macros\":" + macros + ",")
            + "\"cards\":[{\"card\":\"" + Mover + "\",\"abilities\":[{"
            + "\"trigger\":{\"event\":\"WhenActionTriggered\",\"timing\":\"Action\",\"subject\":\"this\"},"
            + (cost is null ? "" : "\"cost\":" + cost + ",")
            + "\"effect\":" + effect + (when is null ? "" : ",\"when\":" + when) + "}]}]}", [Mover]);

    /// <summary>Lowers a book of generated rows and joins it to the shipped program, whose rows for the replaced cards are dropped.</summary>
    /// <param name="catalog">The generated book's DSL text.</param>
    /// <param name="replaced">The cards whose shipped abilities the generated ones replace.</param>
    /// <exception cref="AbilityException">The loader refuses the book.</exception>
    internal static AbilityProgram Join(string catalog, IReadOnlyCollection<string> replaced)
    {
        // Beside the declared-area family's declarations, so a generated row that names one is bound.
        var local = AbilityLowering.Book(AbilityCatalog.Parse(catalog), SoundnessDeclaredAreas.Declarations);
        var shipped = AuthoredCards.Program;
        return new AbilityProgram(
            [.. shipped.Abilities.Where(ability => !replaced.Contains(ability.Card)), .. local.Abilities],
            shipped.Authored.Union(local.Authored),
            shipped.AttachTo,
            shipped.ControlledByFirstPlayer,
            shipped.PlacementOnly,
            shipped.CounterPools,
            shipped.Effects.Where(pair => !replaced.Contains(pair.Key.Card)).Concat(local.Effects).ToImmutableDictionary())
        {
            SchemeDestinations = shipped.SchemeDestinations,
            HandResourceForms = shipped.HandResourceForms,
            Expansions = shipped.Expansions.Where(pair => !replaced.Contains(pair.Key.Card)).Concat(local.Expansions).ToImmutableDictionary(),
        };
    }
}

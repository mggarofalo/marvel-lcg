using Marvel.Cards.Dsl;
using Marvel.Content.Setup;
using Marvel.Rules.State;

namespace Marvel.Tests;

/// <summary>The areas the shipped setup dataset declares, for a test that builds its own board or runner.</summary>
/// <remarks>
/// A game made by <c>DatasetGameFactory</c> binds the book and brings its areas itself. A test that
/// lowers the shipped book or arranges a world by hand does the same two steps through this.
/// </remarks>
internal static class ShippedAreas
{
    private static readonly Lazy<AreaSetupCatalog> Catalog = new(() => SetupCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"))).Areas);

    /// <summary>Every declaration in the shipped setup dataset, in file order.</summary>
    internal static IReadOnlyList<AreaDeclaration> Declarations =>
        [.. Catalog.Value.All.Select(area => area.Declaration)];

    /// <summary>The shipped book, or another, lowered beside the shipped declarations.</summary>
    internal static AbilityProgram Lower(AbilityBook book) => AbilityLowering.Book(book, Declarations);

    /// <summary>The shipped ability book lowered beside the shipped declarations, as a game's book is.</summary>
    internal static AbilityProgram Program() => Lower(AbilityCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("abilities", "abilities.json"))));

    /// <summary>The areas one scenario's game brings, as game creation works them out.</summary>
    internal static AreaDeclarations For(SetupCatalog setup, Marvel.Content.CardCatalog cards, string scenario, IReadOnlyList<string> heroes) =>
        ScenarioDealer.Prepare(setup, new DealRequest(scenario, heroes), cards).Areas;

    /// <summary>Brings every shipped shared area into a hand-built world, as one scenario bringing them all would.</summary>
    internal static void Bring(World world) => world.BringAreas(
        new AreaDeclarations(Catalog.Value.All.Select(area => new BroughtArea(area.Declaration))));
}

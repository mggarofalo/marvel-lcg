using System.Collections.Immutable;

namespace Marvel.Content.Setup;

/// <summary>One product, exactly as <c>datasets/setup/setup.json</c> records it.</summary>
/// <remarks>
/// A product states what it holds and what it brings; nothing is derived from
/// the rows it names. The schema is the engine's choice:
/// <c>docs/setup-dataset.md</c> states it.
/// </remarks>
/// <param name="Id">The map key.</param>
/// <param name="Name">The printed product name.</param>
/// <param name="Packs">Pack codes: the product holds every face the card catalogue prints with one.</param>
/// <param name="Faces">Faces the product holds by id.</param>
/// <param name="Heroes">The <c>heroes</c> keys the product brings.</param>
/// <param name="Campaigns">The <c>campaigns</c> keys the product brings.</param>
/// <param name="EncounterSets">The <c>encounter_sets</c> keys the product brings.</param>
public sealed record ProductSetup(
    string Id,
    string Name,
    ImmutableArray<string> Packs,
    ImmutableArray<string> Faces,
    ImmutableArray<string> Heroes,
    ImmutableArray<string> Campaigns,
    ImmutableArray<string> EncounterSets);

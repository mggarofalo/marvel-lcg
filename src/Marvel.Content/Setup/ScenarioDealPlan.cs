using Marvel.Rules.State;

namespace Marvel.Content.Setup;

/// <summary>Allocated cards and their optional independent-deck relationships before setup executes.</summary>
/// <param name="Blueprints">Every card to make, in allocation order.</param>
/// <param name="EncounterGroups">Separate encounter decks, when the scenario has them.</param>
/// <param name="Areas">The declared areas this game's scenario, encounter sets and heroes bring.</param>
public sealed record ScenarioDealPlan(
    IReadOnlyList<CardBlueprint> Blueprints, EncounterSetupPlan? EncounterGroups, AreaDeclarations Areas);

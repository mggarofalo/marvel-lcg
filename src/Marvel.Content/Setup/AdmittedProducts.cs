using System.Collections.Immutable;
using Marvel.Rules.Campaign;

namespace Marvel.Content.Setup;

/// <summary>What the declared products offer: the rows they bring and the faces they hold.</summary>
/// <param name="Setup">The setup rows some product brings, in dataset order, validated against <paramref name="Playable"/>.</param>
/// <param name="Playable">Every face some product holds.</param>
/// <param name="Campaign">The compiled campaign, when the products bring all of it.</param>
public sealed record AdmittedProducts(
    SetupCatalog Setup,
    ImmutableHashSet<string> Playable,
    CampaignDefinition? Campaign);

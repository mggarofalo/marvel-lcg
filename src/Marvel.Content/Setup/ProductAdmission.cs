using System.Collections.Immutable;
using Marvel.Rules.Campaign;

namespace Marvel.Content.Setup;

/// <summary>Decides what is offered from the products a setup dataset declares.</summary>
/// <remarks>
/// <para>
/// What is offered is repository policy, not a card rule, and the policy is the
/// dataset's <c>products</c> section: a setup row no product brings is never
/// offered, and a face no product holds is never playable. Nothing here names
/// a pack, a card or a setup key.
/// </para>
/// <para>
/// A declaration that does not hold together is an error, never a quietly
/// smaller offer: a product holding a face with no card row or no ability row,
/// a face held twice, a key brought twice or not defined, and a brought row
/// naming a face no product holds or an encounter set no product brings all
/// raise.
/// </para>
/// </remarks>
public static class ProductAdmission
{
    /// <summary>Resolves the declared products against the cards and the authored ability rows.</summary>
    /// <param name="setup">The parsed setup dataset, with its products.</param>
    /// <param name="cards">The card catalogue the products' pack codes and faces are read against.</param>
    /// <param name="authored">The faces that have an ability row.</param>
    /// <exception cref="ArgumentException">The declaration does not hold together.</exception>
    public static AdmittedProducts Admit(SetupCatalog setup, CardCatalog cards, IReadOnlySet<string> authored)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentNullException.ThrowIfNull(authored);
        var playable = Held(setup.Products, cards, authored);
        var offered = setup.Only(
            Brought(setup.Products, product => product.Campaigns, setup.CampaignNames, "campaign"),
            Brought(setup.Products, product => product.Heroes, setup.HeroNames, "hero"),
            Brought(setup.Products, product => product.EncounterSets, setup.EncounterSetNames, "encounter set"));
        foreach (string scenario in offered.CampaignNames)
        {
            var row = offered.Campaign(scenario);
            foreach (string set in row.EncounterSets.Concat(row.ModularSets)
                .Where(set => !offered.EncounterSetNames.Contains(set, StringComparer.Ordinal)))
            {
                throw new ArgumentException($"campaign '{scenario}' names encounter set '{set}', which no product brings");
            }
        }

        // Every face a brought row names is checked against what the products hold, and
        // every brought scenario is dealt against every brought hero.
        SetupCatalogAdmission.Validate(offered, cards, playable);
        return new(offered, playable, Offered(RiseOfRedSkullCampaign.Definition, offered, playable));
    }

    private static ImmutableHashSet<string> Held(
        ImmutableArray<ProductSetup> products, CardCatalog cards, IReadOnlySet<string> authored)
    {
        var printed = cards.Faces.ToLookup(cards.Pack, StringComparer.Ordinal);
        var holder = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var product in products)
        {
            foreach (string pack in product.Packs.Where(pack => !printed.Contains(pack)))
            {
                throw new ArgumentException($"product '{product.Id}' names pack '{pack}', which prints no card");
            }

            foreach (string face in product.Packs.SelectMany(pack => printed[pack]).Concat(product.Faces))
            {
                if (!cards.Has(face))
                {
                    throw new ArgumentException($"product '{product.Id}' holds card '{face}', which has no card row");
                }

                if (!authored.Contains(face))
                {
                    throw new ArgumentException($"product '{product.Id}' holds card '{face}', which has no ability row");
                }

                if (!holder.TryAdd(face, product.Id))
                {
                    throw new ArgumentException(
                        $"card '{face}' is held twice, by product '{holder[face]}' and product '{product.Id}'");
                }
            }
        }

        return holder.Keys.ToImmutableHashSet(StringComparer.Ordinal);
    }

    private static HashSet<string> Brought(
        ImmutableArray<ProductSetup> products,
        Func<ProductSetup, ImmutableArray<string>> keys,
        IReadOnlyCollection<string> defined,
        string what)
    {
        var bringer = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var product in products)
        {
            foreach (string key in keys(product))
            {
                if (!defined.Contains(key, StringComparer.Ordinal))
                {
                    throw new ArgumentException($"product '{product.Id}' brings {what} '{key}', which the setup dataset does not define");
                }

                if (!bringer.TryAdd(key, product.Id))
                {
                    throw new ArgumentException(
                        $"{what} '{key}' is brought twice, by product '{bringer[key]}' and product '{product.Id}'");
                }
            }
        }

        return [.. bringer.Keys];
    }

    // A compiled campaign is offered when the products bring every scenario it names and
    // hold every face it names. The rule is the engine's choice and names no product.
    private static CampaignDefinition? Offered(
        CampaignDefinition campaign, SetupCatalog offered, ImmutableHashSet<string> playable)
    {
        IEnumerable<string> faces =
        [
            .. campaign.Tech.Select(card => card.Face),
            .. campaign.Conditions.SelectMany(condition => new[] { condition.Basic.Face, condition.ImprovedFace }),
            .. campaign.ObligationFaces, .. campaign.ExperimentalWeaponFaces, .. campaign.CaptiveAllyFaces,
            campaign.HydraPrisonFace,
        ];
        return campaign.Scenarios.All(scenario => offered.CampaignNames.Contains(scenario.Standard, StringComparer.Ordinal)
                && offered.CampaignNames.Contains(scenario.Expert, StringComparer.Ordinal))
            && faces.All(playable.Contains)
            ? campaign
            : null;
    }
}

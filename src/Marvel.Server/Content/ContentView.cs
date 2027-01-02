using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content;
using Marvel.Content.Setup;
using Marvel.Protocol;
using Marvel.Rules.Campaign;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Setup;
using Marvel.Rules.State;

namespace Marvel.Server;

/// <summary>The catalogues one game is dealt from: the shipped datasets and the content sources that game uses.</summary>
/// <remarks>
/// A game sees its own view and nothing else that is loaded, so a source a game
/// does not use cannot change it: the shipped view is built before any other
/// source is read, and a game with no added content is dealt from it. The
/// engine's choice.
/// </remarks>
internal sealed class ContentView
{
    private readonly AbilityProgram abilities;

    private ContentView(AdmittedProducts admitted, CardCatalog cards, AbilityProgram abilities)
    {
        Setup = admitted.Setup;
        Playable = admitted.Playable;
        CampaignDefinition = admitted.Campaign;
        Cards = cards;
        this.abilities = abilities;
    }

    /// <summary>The setup rows the view's products bring.</summary>
    internal SetupCatalog Setup { get; }

    /// <summary>The card catalogue.</summary>
    internal CardCatalog Cards { get; }

    /// <summary>The faces the view's products hold.</summary>
    internal ImmutableHashSet<string> Playable { get; }

    /// <summary>The compiled campaign, when the view's products offer it.</summary>
    internal CampaignDefinition? CampaignDefinition { get; }

    /// <summary>Builds the view of a setup dataset, an ability dataset and the fragments added to each.</summary>
    /// <exception cref="Exception">The content does not parse, lower, bind its areas or hold together as products.</exception>
    /// <param name="shipped">The shipped card catalogue.</param>
    /// <param name="cardFragments">The card rows each source adds to it.</param>
    /// <param name="setup">The shipped setup dataset.</param>
    /// <param name="setupFragments">The setup rows each source adds to it.</param>
    /// <param name="abilities">The shipped ability dataset, then each source's.</param>
    internal static ContentView Build(
        CardCatalog shipped, IReadOnlyList<string> cardFragments,
        string setup, IReadOnlyList<string> setupFragments, IReadOnlyList<string> abilities)
    {
        // A view that adds no card row is dealt from the shipped catalogue itself.
        var cards = shipped.With(cardFragments);
        var catalog = SetupCatalog.Parse(setup, setupFragments);

        // Every {"area": id} a row writes is bound to its declaration here: an id the view's
        // setup does not declare, or a use that does not fit the declared kind, refuses the
        // book when the content loads, before any game is made.
        var program = AbilityLowering.Book(
            AbilityCatalog.Parse(abilities), catalog.Areas.All.Select(area => area.Declaration));
        return new(ProductAdmission.Admit(catalog, cards, program.Authored), cards, program);
    }

    /// <summary>Deals and opens one game from this view.</summary>
    internal OpenedGame Create(GameSpecification specification)
    {
        PlayerCountRules.Validate(specification.Heroes.Count);
        CampaignSetupAdmission.Validate(specification, CampaignDefinition, Cards, Playable);
        if (specification.PlayerDecks is not null)
        {
            if (specification.PlayerDecks.Count != specification.Heroes.Count)
                throw new ArgumentException("an explicit deck is required for every seat", nameof(specification));
            for (int seat = 0; seat < specification.Heroes.Count; seat++)
            {
                var assessment = specification.Campaign is { } campaignSetup
                    ? AssessCampaignDeck(specification.Heroes[seat], specification.PlayerDecks[seat].Cards, campaignSetup.BannedAllyFaces)
                    : AssessDeck(specification.Heroes[seat], specification.PlayerDecks[seat].Cards);
                if (!assessment.IsValid)
                    throw new ArgumentException(string.Join("; ", assessment.Diagnostics.Select(item => item.Message)), nameof(specification));
            }
        }
        var runner = new AbilityRunner(abilities);
        var setupEvents = new List<GameEvent>();
        var campaign = Setup.Campaign(specification.Scenario);
        var scenario = ScenarioDealer.Prepare(Setup,
            new DealRequest(specification.Scenario, specification.Heroes, specification.ModularSets,
                PlayerDecks: specification.PlayerDecks)
            { CampaignExcludedAllies = specification.Campaign?.BannedAllyFaces ?? [] }, Cards);
        var ordinary = scenario.Blueprints;
        var plan = specification.Campaign is { } input
            ? CampaignBlueprints.From(ordinary, input, CampaignDefinition!) : new CampaignDealPlan(ordinary, [], []);
        Marvel.Cards.Binding.AbilityAreaDeal.Require(
            abilities, plan.Blueprints.SelectMany(blueprint => blueprint.Spec.Split(',')), scenario.Areas);
        var world = WorldSetup.DealConfigured(
            Cards, plan.Blueprints,
            [.. specification.Heroes.Select(hero => Setup.Hero(hero).Name)],
            specification.Seed,
            runner,
            new WorldSetupOptions(campaign.Expert, specification.Campaign, plan.Bindings, plan.ExperimentalWeapons,
                scenario.EncounterGroups, scenario.Areas),
            setupEvents);
        return new OpenedGame(Game.Begin(world, Cards, runner), setupEvents);
    }

    /// <summary>Assesses a draft against the content and construction checks used at game creation.</summary>
    internal DeckAssessment AssessDeck(string hero, IReadOnlyList<string> draft) =>
        CoreDeckAssessment.Assess(draft, Setup.Hero(hero), Cards, Playable);

    /// <summary>Assesses a campaign draft, with the allies the campaign has removed.</summary>
    internal DeckAssessment AssessCampaignDeck(string hero, IReadOnlyList<string> draft, IReadOnlyList<string> bannedAllies) =>
        CampaignDecks.Assess(draft, Setup.Hero(hero), Cards, Playable, bannedAllies);

    /// <summary>The quantities of each card a draft may still take.</summary>
    internal IReadOnlyDictionary<string, int[]> DeckQuantities(string hero, IReadOnlyList<string> draft) =>
        CoreDeckQuantities.Assess(draft, Setup.Hero(hero), Cards, Playable);

    /// <summary>The quantities of each card a campaign draft may still take.</summary>
    internal IReadOnlyDictionary<string, int[]> CampaignDeckQuantities(
        string hero, IReadOnlyList<string> draft, IReadOnlyList<string> bannedAllies) =>
        CampaignDecks.Quantities(draft, Setup.Hero(hero), Cards, Playable, bannedAllies);
}

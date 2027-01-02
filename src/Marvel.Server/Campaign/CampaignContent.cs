using Marvel.Session;

namespace Marvel.Server;

/// <summary>Names the content a campaign save records.</summary>
internal static class CampaignContent
{
    /// <summary>
    /// The sources a campaign uses: those of every retained attempt, and those of its roster
    /// dealt against each scenario the campaign names. The union is the engine's choice.
    /// </summary>
    internal static SessionCompatibility Of(ICampaignGameFactory factory, CampaignSave save)
    {
        var roster = save.Configuration.Players;
        IEnumerable<SessionSetup> stages = factory.CampaignDefinition is { } definition
            ? definition.Scenarios.SelectMany(scenario => new[] { scenario.Standard, scenario.Expert })
                .Select(scenario => new SessionSetup(
                    scenario, [.. roster.Select(player => player.Hero)], null, save.Configuration.Seed,
                    [.. roster.Select(player => player.Deck)]))
            : [];
        return factory.CompatibilityOf([.. save.Attempts.Select(attempt => attempt.Setup), .. stages]);
    }
}

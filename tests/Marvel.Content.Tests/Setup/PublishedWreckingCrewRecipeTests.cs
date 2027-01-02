using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

/// <summary>All nineteen Wrecking Crew modes are their published recipes.</summary>
/// <remarks>
/// A gate of the authored setup dataset (<c>AGENTS.md</c> non-negotiable 8). The mc03
/// additional-setup and adjustable-difficulty instructions define four villains, each with
/// an A and a B stage, a side scheme and a fifteen-card deck: Standard is all A, Expert all
/// B, Extreme both stages of each, and Custom each of the sixteen A/B choices.
/// </remarks>
public sealed class PublishedWreckingCrewRecipeTests
{
    private static readonly string SetupText = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly SetupCatalog Setup = SetupCatalog.Parse(SetupText);

    private static readonly string[][] Stages =
        [["07002", "07003"], ["07017", "07018"], ["07032", "07033"], ["07046", "07047"]];

    private static readonly string[] Schemes = ["07004", "07019", "07034", "07048"];

    private static readonly string[][] Decks =
    [
        ["07005", "07006", "07007", "07008", "07009", "07010", "07011", "07012", "07012", "07013", "07014", "07015", "07015", "07016", "07016"],
        ["07020", "07021", "07022", "07023", "07024", "07025", "07026", "07027", "07027", "07028", "07029", "07030", "07030", "07031", "07031"],
        ["07035", "07035", "07036", "07037", "07038", "07039", "07040", "07041", "07042", "07042", "07043", "07043", "07044", "07044", "07045"],
        ["07049", "07050", "07051", "07051", "07052", "07053", "07054", "07055", "07055", "07056", "07057", "07058", "07058", "07059", "07059"],
    ];

    private static readonly string[] Modes =
    [
        "wrecking_crew_standard", "wrecking_crew_expert", "wrecking_crew_extreme",
        .. Enumerable.Range(0, 16).Select(value => "wrecking_crew_custom_"
            + string.Concat(Enumerable.Range(0, 4).Select(index => (value & (1 << (3 - index))) == 0 ? 'a' : 'b'))),
    ];

    public static TheoryData<string> Keys => new(Modes);

    [Theory]
    [MemberData(nameof(Keys))]
    public void TheShippedModeIsItsPublishedRecipe(string key)
    {
        Assert.True(Published(key, Setup.Campaign(key)), $"campaigns.{key} is not the published recipe");
    }

    [Fact]
    public void TheDatasetDefinesNoOtherWreckingCrewMode()
    {
        Assert.Equal(
            Modes.Order(StringComparer.Ordinal),
            Setup.CampaignNames.Where(key => key.StartsWith("wrecking_crew", StringComparison.Ordinal)).Order(StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void AModeWithAChangedGroupIsNotThePublishedRecipe(string key)
    {
        static JsonNode Group(JsonNode row, int index) => row["encounter_groups"]!["groups"]!.AsArray()[index]!;

        Assert.False(Published(key, Edited(key, row => Group(row, 1)["encounters"]!.AsArray().RemoveAt(0))));
        Assert.False(Published(key, Edited(key, row =>
        {
            var cards = Group(row, 2)["encounters"]!.AsArray();
            cards.Add(cards[0]!.GetValue<string>());
        })));
        Assert.False(Published(key, Edited(key, row => Group(row, 0)["scheme"] = "07019")));
        Assert.False(Published(key, Edited(key, row => Group(row, 3)["variant"] = "C")));
        Assert.False(Published(key, Edited(key, row => row["encounter_groups"]!["groups"]!.AsArray().RemoveAt(3))));
        Assert.False(Published(key, Edited(key, row => row["encounter_groups"]!["active_group"] = 1)));
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void AModeWithAChangedHeaderIsNotThePublishedRecipe(string key)
    {
        Assert.False(Published(key, Edited(key, row => row["expert"] = !row["expert"]!.GetValue<bool>())));
        Assert.False(Published(key, Edited(key, row => row["schemes"] = new JsonArray("07004"))));
        Assert.False(Published(key, Edited(key, row => row["encounter_sets"]!.AsArray().Add("standard"))));
        Assert.False(Published(key, Edited(key, row => row["modular_sets"]!.AsArray().Add("bomb_scare"))));
        Assert.False(Published(key, Edited(key, row => row["encounters"]!.AsArray().Add("07005"))));
        Assert.False(Published(key, Edited(key, row => row["villain"]!.AsArray().RemoveAt(0))));
    }

    private static bool Published(string key, CampaignSetup recipe)
    {
        string mode = key["wrecking_crew_".Length..];
        bool custom = mode.StartsWith("custom_", StringComparison.Ordinal);
        string variants = mode == "expert" ? "bbbb" : custom ? mode[^4..] : "aaaa";
        string[][] stages = Enumerable.Range(0, 4).Select(index => mode == "extreme"
            ? Stages[index] : new[] { Stages[index][variants[index] == 'b' ? 1 : 0] }).ToArray();
        return Header(recipe, mode, custom)
            && recipe.Villain.SequenceEqual(stages.SelectMany(group => group))
            && recipe.EncounterGroups is { ActiveGroup: 0, Groups.Count: 4 } groups
            && Enumerable.Range(0, 4).All(index => Group(groups.Groups[index], index, stages[index]));
    }

    private static bool Header(CampaignSetup recipe, string mode, bool custom) =>
        recipe.SetupMode == (custom ? "custom" : mode)
        && recipe.Expert == (mode is "expert" or "extreme")
        && recipe.Schemes.SequenceEqual(["07001a,07001b"])
        && recipe.Challenges.Count == 0 && recipe.SetAside.Count == 0
        && recipe.Encounters.Count == 0 && recipe.EncounterSets.Count == 0 && recipe.ModularSets.Count == 0;

    private static bool Group(EncounterGroupRecipe group, int index, string[] stages) =>
        group.Stages.SequenceEqual(stages)
        && group.Scheme == Schemes[index]
        && group.Encounters.Order(StringComparer.Ordinal).SequenceEqual(Decks[index])
        && group.Variant == (stages.Length == 2 ? "A → B" : stages[0] == Stages[index][0] ? "A" : "B");

    private static CampaignSetup Edited(string key, Action<JsonNode> edit)
    {
        var setup = JsonNode.Parse(SetupText)!;
        edit(setup["campaigns"]![key]!);
        return SetupCatalog.Parse(setup.ToJsonString()).Campaign(key);
    }
}

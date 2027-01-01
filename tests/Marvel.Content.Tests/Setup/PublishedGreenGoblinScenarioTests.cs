using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

/// <summary>Both Green Goblin scenarios, in both modes, are their published recipes.</summary>
/// <remarks>
/// A gate of the authored setup dataset (<c>AGENTS.md</c> non-negotiable 8). The literals
/// transcribe the product's printed Contents and the mc02 insert. Stage and scheme order is
/// significant, because it is the order they advance in; encounter cards are quantities.
/// </remarks>
public sealed class PublishedGreenGoblinScenarioTests
{
    private static readonly string SetupText = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly SetupCatalog Setup = SetupCatalog.Parse(SetupText);

    private static readonly string[] RiskyEncounters =
    [
        "02007", "02007", "02007", "02008", "02008", "02008", "02008", "02009",
        "02010", "02010", "02011", "02011", "02012", "02012", "02012", "02012", "02013", "02013",
    ];

    private static readonly string[] MutagenEncounters =
    [
        "02019", "02020", "02021", "02022", "02023", "02023", "02023", "02023",
        "02024", "02024", "02024", "02024", "02024", "02024", "02025", "02026", "02026",
        "02027", "02028", "02028", "02029", "02029", "02030", "02031", "02032", "02032",
    ];

    private static readonly string[] Scenarios =
        ["risky_business", "risky_business_expert", "mutagen_formula", "mutagen_formula_expert"];

    public static TheoryData<string> Keys => new(Scenarios);

    public static TheoryData<string, string> Lists
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (string key in Scenarios)
            {
                foreach (string list in new[] { "villain", "schemes", "encounters", "encounter_sets", "modular_sets" })
                {
                    data.Add(key, list);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void TheShippedScenarioIsItsPublishedRecipe(string key)
    {
        Assert.True(Published(key, Setup.Campaign(key)), $"campaigns.{key} is not the published recipe");
    }

    [Theory]
    [MemberData(nameof(Lists))]
    public void ARecipeWithOneEntryMoreOrFewerIsNotThePublishedRecipe(string key, string list)
    {
        Assert.False(Published(key, Edited(key, row =>
        {
            var entries = row[list]!.AsArray();
            entries.Add(entries[0]!.GetValue<string>());
        })));
        Assert.False(Published(key, Edited(key, row => row[list]!.AsArray().RemoveAt(0))));
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void StagesAndSchemesAreHeldInPrintedOrder(string key)
    {
        static void Reverse(JsonNode row, string list)
        {
            var entries = row[list]!.AsArray().Select(entry => entry!.DeepClone()).Reverse().ToArray();
            row[list] = new JsonArray(entries);
        }

        Assert.False(Published(key, Edited(key, row => Reverse(row, "villain"))));
        Assert.False(Published(key, Edited(key, row => Reverse(row, "schemes"))));
        Assert.True(Published(key, Edited(key, row => Reverse(row, "encounters"))));
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void ARecipeWithAnotherModeChallengeOrSetAsideCardIsNotThePublishedRecipe(string key)
    {
        Assert.False(Published(key, Edited(key, row => row["expert"] = !row["expert"]!.GetValue<bool>())));
        Assert.False(Published(key, Edited(key, row => row["challenges"]!.AsArray().Add("02006a,02006b"))));
        Assert.False(Published(key, Edited(key, row => row["set_aside"]!.AsArray().Add("02009"))));
    }

    private static bool Published(string key, CampaignSetup recipe)
    {
        bool risky = key.StartsWith("risky_business", StringComparison.Ordinal);
        bool expert = key.EndsWith("_expert", StringComparison.Ordinal);
        return Header(recipe, expert)
            && recipe.Villain.SequenceEqual(Stages(risky, expert))
            && (risky ? Risky(recipe) : Mutagen(recipe));
    }

    private static string[] Stages(bool risky, bool expert) => (risky, expert) switch
    {
        (true, false) => ["02001a,02001b", "02002a,02002b"],
        (true, true) => ["02002a,02002b", "02003a,02003b"],
        (false, false) => ["02014", "02015"],
        (false, true) => ["02015", "02016"],
    };

    private static bool Risky(CampaignSetup recipe) =>
        recipe.SetAside.SequenceEqual(["02006a,02006b"])
        && recipe.Schemes.SequenceEqual(["02004a,02004b", "02005a,02005b"])
        && recipe.Encounters.Order(StringComparer.Ordinal).SequenceEqual(RiskyEncounters);

    private static bool Mutagen(CampaignSetup recipe) =>
        recipe.SetAside.Count == 0
        && recipe.Schemes.SequenceEqual(["02017a,02017b", "02018a,02018b"])
        && recipe.Encounters.Order(StringComparer.Ordinal).SequenceEqual(MutagenEncounters);

    private static bool Header(CampaignSetup recipe, bool expert) =>
        recipe.Expert == expert && recipe.SetupMode is null && recipe.EncounterGroups is null
        && recipe.EncounterSets.SequenceEqual(expert ? ["standard", "expert"] : ["standard"])
        && recipe.ModularSets.SequenceEqual(["goblin_gimmicks"])
        && recipe.Challenges.Count == 0;

    private static CampaignSetup Edited(string key, Action<JsonNode> edit)
    {
        var setup = JsonNode.Parse(SetupText)!;
        edit(setup["campaigns"]![key]!);
        return SetupCatalog.Parse(setup.ToJsonString()).Campaign(key);
    }
}

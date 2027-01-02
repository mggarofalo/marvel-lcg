using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

/// <summary>Every modular set outside the Core Set and Rise of Red Skull is its published composition.</summary>
/// <remarks>
/// A gate of the authored setup dataset (<c>AGENTS.md</c> non-negotiable 8). Each list is a
/// transcription of the product's printed quantities, one entry for each physical copy, and
/// the shipped set must equal it with the modular role.
/// </remarks>
public sealed class PublishedModularSetTests
{
    private static readonly string SetupText = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly SetupCatalog Setup = SetupCatalog.Parse(SetupText);

    // The Green Goblin's printed Contents and mc02 insert quantities. Quantities only: the
    // insert prints no order.
    private static readonly (string Key, string[] Copies)[] Quantities =
    [
        ("goblin_gimmicks", ["02033", "02033", "02034", "02034", "02035", "02035", "02036", "02036"]),
        ("a_mess_of_things", ["02037", "02038", "02039", "02040", "02040"]),
        ("power_drain", ["02041", "02042", "02043", "02044", "02045"]),
        ("running_interference", ["02046", "02047", "02048", "02049", "02049"]),
        // The seven numbered pages of the FFG print-and-play PDF.
        ("kree_fanatic", ["90001", "90002", "90003", "90004", "90004", "90005", "90005"]),
    ];

    // Ruling 408decdf6cd8c4b5 names these among The Galaxy's Most Wanted's modular encounter
    // sets. Physical quantities are the vendored MarvelSDB snapshot's, in the recorded order.
    private static readonly (string Key, string[] Copies)[] Recorded =
    [
        ("power_stone", ["16149"]),
        ("band_of_badoon", ["16117", "16117", "16118", "16118", "16118", "16119", "16120", "16120", "16121", "16121"]),
        ("galactic_artifacts", ["16122", "16123", "16124", "16125", "16126", "16127", "16128", "16129", "16130"]),
        ("kree_militant", ["16131", "16132", "16132", "16132", "16133", "16133", "16134", "16134", "16134"]),
        ("menagerie_medley", ["16135", "16135", "16135", "16135", "16136", "16136", "16136", "16137", "16137"]),
        ("space_pirates", ["16138", "16139", "16139", "16139", "16139", "16140", "16141", "16141"]),
    ];

    public static TheoryData<string> Keys => new(Quantities.Concat(Recorded).Select(set => set.Key));

    [Theory]
    [MemberData(nameof(Keys))]
    public void TheShippedSetIsItsPublishedComposition(string key)
    {
        Assert.True(Published(key, Setup), $"encounter_sets.{key} is not the published set");
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void ASetWithOneCopyMoreOrFewerOrAnotherCardIsNotThePublishedComposition(string key)
    {
        Assert.False(Published(key, Edited(key, set =>
        {
            var cards = set["encounters"]!.AsArray();
            cards.Add(cards[0]!.GetValue<string>());
        })));
        Assert.False(Published(key, Edited(key, set => set["encounters"]!.AsArray().RemoveAt(0))));
        // 01180 is a Core Set card, in none of these sets.
        Assert.False(Published(key, Edited(key, set => set["encounters"]!.AsArray()[0] = "01180")));
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void ASetWithAnotherRoleIsNotThePublishedComposition(string key)
    {
        Assert.False(Published(key, Edited(key, set => set["role"] = "scenario")));
    }

    [Fact]
    public void ARecordedSetIsHeldInItsRecordedOrderAndAQuantitySetIsNot()
    {
        static void Rotate(JsonNode set)
        {
            var cards = set["encounters"]!.AsArray();
            var last = cards[^1]!.DeepClone();
            cards.RemoveAt(cards.Count - 1);
            cards.Insert(0, last);
        }

        Assert.False(Published("band_of_badoon", Edited("band_of_badoon", Rotate)));
        Assert.True(Published("goblin_gimmicks", Edited("goblin_gimmicks", Rotate)));
    }

    [Fact]
    public void EveryModularSetOutsideTheTwoBoxesWithTheirOwnGatesIsPublishedOrWithheld()
    {
        // The Core Set's and Rise of Red Skull's sets are held by their own setup tests; the
        // last four are defined and not offered.
        string[] elsewhere =
        [
            "bomb_scare", "masters_of_evil", "under_attack", "legions_of_hydra", "the_doomsday_chair",
            "hydra_assault", "weapon_master", "hydra_patrol",
            "ship_command", "temporal", "anachronauts", "mot",
        ];

        Assert.Equal(
            Setup.EncounterSetNames.Where(key => Setup.EncounterRole(key) == EncounterSetRole.Modular)
                .Except(elsewhere).Order(StringComparer.Ordinal),
            Quantities.Concat(Recorded).Select(set => set.Key).Order(StringComparer.Ordinal));
    }

    private static bool Published(string key, SetupCatalog setup)
    {
        if (setup.EncounterRole(key) != EncounterSetRole.Modular)
        {
            return false;
        }

        var recorded = Recorded.Where(set => set.Key == key).ToArray();
        return recorded.Length == 1
            ? setup.EncounterSet(key).SequenceEqual(recorded[0].Copies)
            : setup.EncounterSet(key).Order(StringComparer.Ordinal)
                .SequenceEqual(Quantities.Single(set => set.Key == key).Copies);
    }

    private static SetupCatalog Edited(string key, Action<JsonNode> edit)
    {
        var setup = JsonNode.Parse(SetupText)!;
        edit(setup["encounter_sets"]![key]!);
        return SetupCatalog.Parse(setup.ToJsonString());
    }
}

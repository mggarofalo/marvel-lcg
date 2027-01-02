using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

/// <summary>Every hero row outside the Core Set and Rise of Red Skull is its published starter.</summary>
/// <remarks>
/// A gate of the authored setup dataset (<c>AGENTS.md</c> non-negotiable 8). Each starter
/// below is a transcription of the product's divider or deck list, and the shipped row
/// must equal it: a changed quantity, a missing copy or a reordered nemesis set fails here,
/// whatever the runtime then offers.
/// </remarks>
public sealed class PublishedStarterTests
{
    private static readonly string SetupText = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly SetupCatalog Setup = SetupCatalog.Parse(SetupText);

    private static readonly PublishedStarter[] Published =
    [
        // The FFG divider transcribed in datasets/rules-packs/mc04/UPSTREAM.md.
        new("captain_america", "03001a,03001b", ["03026"], ["03027", "03028", "03029", "03029", "03030"],
            "captain_america_nemesis", (2, [1, 2, 3, 2, 2, 1, 1, 1, 2]), (11, [1, 1, 1, 1, 3, 2, 3, 2, 3, 1, 1, 1, 1, 1, 3])),
        // The FFG divider transcribed in datasets/rules-packs/mc05/UPSTREAM.md.
        new("ms_marvel", "05001a,05001b", ["05025"], ["05026", "05027", "05028", "05029", "05029"],
            "ms_marvel_nemesis", (2, [1, 3, 3, 2, 1, 1, 1, 1, 1, 1]), (12, [1, 2, 3, 3, 2, 3, 1, 1, 1, 1, 1, 3, 3])),
        // The FFG divider transcribed in datasets/rules-packs/mc06/UPSTREAM.md. The numbered
        // nemesis components resolve the divider: two Frost Giants, one Trickster.
        new("thor", "06001a,06001b", ["06026"], ["06027", "06028", "06029", "06029", "06030"],
            "thor_nemesis", (2, [1, 3, 1, 3, 2, 1, 2, 1, 1]), (11, [1, 1, 2, 3, 3, 2, 1, 3, 1, 1, 3, 1, 1, 1, 1])),
        // The FFG divider transcribed in datasets/rules-packs/mc07/UPSTREAM.md:
        // 15 signature, 17 Justice and 8 Basic.
        new("black_widow", "08001a,08001b", ["08025"], ["08026", "08027", "08028", "08028", "08029"],
            "black_widow_nemesis", (2, [1, 2, 2, 1, 2, 2, 2, 1, 2]), (11, [1, 1, 3, 2, 2, 2, 3, 3, 1, 1, 1, 1, 1, 3])),
        // datasets/rules-packs/mc08/UPSTREAM.md: 15 signature, 17 Protection, 8 Basic, and
        // five separate Invocations.
        new("doctor_strange", "09001a,09001b", ["09027"], ["09028", "09029", "09030", "09030", "09031"],
            "doctor_strange_nemesis", (2, [1, 2, 2, 2, 1, 2, 1, 1, 2, 1]), (12, [1, 1, 1, 3, 3, 2, 2, 1, 3, 3, 1, 1, 1, 1, 1]))
        { Invocations = ["09032", "09033", "09034", "09035", "09036"] },
        // datasets/rules-packs/mc09/UPSTREAM.md: 15 signature, 17 Aggression and 8 Basic.
        new("hulk", "10001a,10001b", ["10025"], ["10026", "10027", "10028", "10028", "10028"],
            "hulk_nemesis", (2, [2, 2, 2, 2, 2, 2, 1, 1, 1]), (11, [1, 1, 1, 3, 3, 3, 2, 3, 3, 1, 1, 1, 1, 1])),
        // The independently reviewed printed starter: 15 signature, 16 Leadership and 9 Basic.
        new("ant_man", "12001a,12001b,12001c", ["12025"], ["12026", "12027", "12028", "12028", "12029"],
            "ant_nemesis", (2, [1, 2, 1, 2, 2, 3, 1, 2, 1]), (11, [1, 1, 1, 1, 3, 3, 3, 3, 2, 1, 1, 1, 1, 3])),
        // The vendored MarvelSDB starter quantities: 15 signature, 16 Aggression and 9 Basic.
        new("wasp", "13001a,13001b,13001c", ["13026"], ["13027", "13028", "13029", "13030", "13030"],
            "wsp_nemesis", (2, [1, 2, 3, 2, 2, 2, 1, 1, 1]), (11, [1, 1, 3, 3, 2, 3, 3, 1, 1, 1, 1, 1, 1, 2, 1])),
        // The vendored MarvelSDB starter quantities: 15 signature, 15 Protection and 10 Basic.
        new("quicksilver", "14001a,14001b", ["14024"], ["14025", "14026", "14027", "14028", "14028"],
            "qsv_nemesis", (2, [1, 4, 2, 2, 1, 1, 1, 1, 1, 1]), (12, [3, 1, 3, 3, 2, 3, 1, 1, 1, 1, 3, 3])),
        // The vendored MarvelSDB starter quantities: 15 signature, 16 Justice and 9 Basic;
        // two copies of the obligation.
        new("scarlet_witch", "15001a,15001b", ["15023", "15023"], ["15024", "15025", "15026", "15027"],
            "scw_nemesis", (2, [1, 1, 4, 3, 1, 1, 3, 1]), (10, [1, 1, 3, 3, 3, 3, 2, 2, 1, 3, 1, 1, 1])),
        // The vendored MarvelSDB starter quantities: 15 signature, 17 Protection and 8 Basic.
        new("groot", "16001a,16001b", ["16025"], ["16026", "16027", "16028", "16028", "16028"],
            "groot_nemesis", (2, [2, 2, 2, 3, 1, 1, 1, 1, 1, 1]), (12, [1, 3, 3, 2, 3, 3, 2, 1, 1, 1, 1, 1, 3])),
        // The vendored MarvelSDB starter quantities: 15 signature, 17 Aggression and 8 Basic.
        new("rocket_raccoon", "16029a,16029b", ["16053"], ["16054", "16055", "16056", "16057", "16057"],
            "rocket_nemesis", (30, [2, 2, 1, 2, 2, 1, 1, 1, 2, 1]), (40, [1, 2, 3, 3, 2, 3, 3, 1, 1, 1, 1, 1, 3])),
    ];

    public static TheoryData<PublishedStarter> Starters => new(Published);

    public static TheoryData<PublishedStarter, string> StarterLists
    {
        get
        {
            var data = new TheoryData<PublishedStarter, string>();
            foreach (var starter in Published)
            {
                foreach (string list in new[] { "hero_deck", "player_deck", "obligations", "nemesis_set" })
                {
                    data.Add(starter, list);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Starters))]
    public void TheShippedHeroRowIsItsPublishedStarter(PublishedStarter starter)
    {
        var hero = Setup.Hero(starter.Key);

        Assert.True(starter.Matches(hero), $"heroes.{starter.Key} is not the published starter");
        Assert.Equal(15, hero.HeroDeck.Count);
        Assert.Equal(25, hero.PlayerDeck.Count);
    }

    [Fact]
    public void EveryHeroRowOutsideTheTwoBoxesWithTheirOwnGatesHasAPublishedStarter()
    {
        // The Core Set's and Rise of Red Skull's starters are held by their own setup tests.
        string[] boxed = ["spider_man", "captain_marvel", "she_hulk", "iron_man", "black_panther", "hawkeye", "spider_woman"];

        Assert.Equal(
            Setup.HeroNames.Except(boxed).Order(StringComparer.Ordinal),
            Published.Select(starter => starter.Key).Order(StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(StarterLists))]
    public void ARowWithOneCopyMoreIsNotThePublishedStarter(PublishedStarter starter, string list)
    {
        Assert.False(starter.Matches(Edited(starter.Key, hero =>
        {
            var cards = hero[list]!.AsArray();
            cards.Add(cards[0]!.GetValue<string>());
        })));
    }

    [Theory]
    [MemberData(nameof(StarterLists))]
    public void ARowWithOneCopyFewerIsNotThePublishedStarter(PublishedStarter starter, string list)
    {
        Assert.False(starter.Matches(Edited(starter.Key, hero => hero[list]!.AsArray().RemoveAt(0))));
    }

    [Theory]
    [MemberData(nameof(StarterLists))]
    public void ARowWithOneCardSwappedIsNotThePublishedStarter(PublishedStarter starter, string list)
    {
        // 01083 is a Core Set card, in no starter here.
        Assert.False(starter.Matches(Edited(starter.Key, hero => hero[list]!.AsArray()[0] = "01083")));
    }

    [Theory]
    [MemberData(nameof(Starters))]
    public void ARowWithAnotherIdentityIconOrAspectRuleIsNotThePublishedStarter(PublishedStarter starter)
    {
        Assert.False(starter.Matches(Edited(starter.Key, hero => hero["hero"] = new JsonArray("01001a,01001b"))));
        Assert.False(starter.Matches(Edited(starter.Key, hero => hero["nemesis_set_icon"] = "spider_man_nemesis")));
        Assert.False(starter.Matches(Edited(starter.Key, hero => hero["aspect_rule"] = "equal_two_aspects")));
    }

    [Theory]
    [MemberData(nameof(Starters))]
    public void TheNemesisSetIsHeldInPrintedOrder(PublishedStarter starter)
    {
        Assert.False(starter.Matches(Edited(starter.Key, hero =>
        {
            var set = hero["nemesis_set"]!.AsArray();
            var first = set[0]!.DeepClone();
            set.RemoveAt(0);
            set.Add(first);
        })));
    }

    [Theory]
    [MemberData(nameof(Starters))]
    public void OnlyTheIdentityThatPrintsAnInvocationDeckHasOne(PublishedStarter starter)
    {
        // The engine's own recipe type refuses any deck but the five printed Invocations, so
        // the row can differ only by having the deck or not.
        Assert.False(starter.Matches(Edited(starter.Key, hero =>
        {
            if (starter.Invocations is null)
            {
                hero["invocation_deck"] = new JsonArray("09032", "09033", "09034", "09035", "09036");
            }
            else
            {
                hero.AsObject().Remove("invocation_deck");
            }
        })));
    }

    private static HeroSetup Edited(string key, Action<JsonNode> edit)
    {
        var setup = JsonNode.Parse(SetupText)!;
        edit(setup["heroes"]![key]!);
        return SetupCatalog.Parse(setup.ToJsonString()).Hero(key);
    }
}

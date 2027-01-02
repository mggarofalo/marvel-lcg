using System.Text;
using System.Text.Json.Nodes;
using Marvel.Rules.Campaign;
using Marvel.Session;
using Xunit;

namespace Marvel.Session.Tests;

public sealed class CampaignSaveTests
{
    [Fact]
    public void CampaignArchiveRoundTripsItsExactPendingChoiceAndBaseDeck()
    {
        var save = Save();
        byte[] bytes = CampaignSaveJson.Write(save);
        var loaded = CampaignSaveJson.Read(bytes);
        Assert.Equal(bytes, CampaignSaveJson.Write(loaded));
        Assert.Equal("hero", Assert.Single(loaded.State.Players).Hero);
        Assert.Equal("signature", Assert.Single(loaded.State.Players[0].Deck.Cards));
        Assert.Equal(CampaignPhase.Preparing, loaded.State.Phase);
    }

    [Theory]
    [InlineData("duplicate")]
    [InlineData("missing")]
    [InlineData("unknown")]
    [InlineData("future")]
    public void AmbiguousAndUnsupportedArchivesAreRejected(string alteration)
    {
        string json = Encoding.UTF8.GetString(CampaignSaveJson.Write(Save()));
        string modified = alteration switch
        {
            "duplicate" => json.Replace("\"expert\":false", "\"expert\":false,\"expert\":true", StringComparison.Ordinal),
            "missing" => json.Replace("\"expert\":false,", "", StringComparison.Ordinal),
            "unknown" => "{\"unexpected\":0," + json[1..],
            "future" => json.Replace("\"schema\":2", "\"schema\":3", StringComparison.Ordinal),
            _ => throw new InvalidOperationException(),
        };
        Assert.NotEqual(json, modified);
        Assert.Throws<SessionSaveException>(() => CampaignSaveJson.Read(Encoding.UTF8.GetBytes(modified)));
    }

    [Theory]
    [InlineData("journal")]
    [InlineData("attempts")]
    [InlineData("roster")]
    [InlineData("players")]
    public void ExplicitNullRecordsFailAsSaveErrors(string location)
    {
        var root = JsonNode.Parse(CampaignSaveJson.Write(Save()))!;
        if (location == "roster") root["configuration"]!["players"] = new JsonArray((JsonNode?)null);
        else if (location == "players") root["state"]!["players"] = new JsonArray((JsonNode?)null);
        else root[location] = new JsonArray((JsonNode?)null);
        Assert.Throws<SessionSaveException>(() => CampaignSaveJson.Read(Encoding.UTF8.GetBytes(root.ToJsonString())));
    }

    [Fact]
    public void ReplayRejectsAnEditedCampaignEvenWhenJsonAndChecksumsCouldBeValid()
    {
        var save = Save();
        var tampered = save with { State = save.State with { Stage = CampaignStage.RedSkull } };
        Assert.Throws<ReplayDivergenceException>(() => CampaignReplay.Verify(tampered, Definition(),
            save.Compatibility, _ => throw new InvalidOperationException("no attempt should be opened"),
            _ => throw new InvalidOperationException("no game should be inspected")));
        Assert.Equal(CampaignSaveJson.Canonical(save.State), CampaignSaveJson.Canonical(CampaignReplay.Verify(save, Definition(), save.Compatibility,
            _ => throw new InvalidOperationException("no attempt should be opened"),
            _ => throw new InvalidOperationException("no game should be inspected"))));
    }

    [Theory]
    [InlineData("a null source")]
    [InlineData("no source")]
    [InlineData("sources out of order")]
    public void ACampaignWithAMalformedContentListFailsClosed(string fault)
    {
        var root = JsonNode.Parse(CampaignSaveJson.Write(Save()))!;
        var content = root["compatibility"]!["content"]!.AsArray();
        JsonNode Source(string id) => new JsonObject
        {
            ["source"] = id, ["cards_sha256"] = null, ["setup_sha256"] = new string('2', 64), ["abilities_sha256"] = null,
        };
        if (fault == "a null source") content.Add(null);
        else if (fault == "no source") content.Clear();
        else { content.Add(Source("beta")); content.Add(Source("alpha")); }

        var failure = Assert.Throws<SessionSaveException>(() =>
            CampaignSaveJson.Read(Encoding.UTF8.GetBytes(root.ToJsonString())));

        Assert.Equal("campaign save content identity is invalid", failure.Message);
    }

    // The categories are the engine's choice: a campaign whose shipped datasets changed keeps
    // the campaign's own category, and a source it names is refused as a session's would be.
    [Theory]
    [InlineData("shipped", "campaign_compatibility")]
    [InlineData("changed", "content_changed")]
    [InlineData("missing", "content_missing")]
    public void ACampaignIsRefusedOnlyForContentItNames(string change, string category)
    {
        ContentSourceIdentity used = new("alpha", null, new('2', 64), new('3', 64));
        var save = Save();
        save = save with { Compatibility = save.Compatibility with { Content = [save.Compatibility.Shipped, used] } };
        SessionCompatibility loaded = save.Compatibility with
        {
            Content = change switch
            {
                "shipped" => [save.Compatibility.Shipped with { SetupSha256 = new('9', 64) }, used],
                "changed" => [save.Compatibility.Shipped, used with { SetupSha256 = new('9', 64) }],
                _ => [save.Compatibility.Shipped, used with { Source = "beta" }],
            },
        };

        var failure = Assert.Throws<SessionCompatibilityException>(() => CampaignReplay.Verify(save, Definition(), loaded,
            _ => throw new InvalidOperationException("no game"), _ => throw new InvalidOperationException("no game")));

        Assert.Equal(category, failure.Category);
        _ = CampaignReplay.Verify(
            save, Definition(), save.Compatibility with { Content = [.. save.Compatibility.Content, used with { Source = "beta" }] },
            _ => throw new InvalidOperationException("no game"), _ => throw new InvalidOperationException("no game"));
    }

    [Fact]
    public void AcceptedModeAndDeckCommandsReplayWithoutCouplingDifficulty()
    {
        var save = Save();
        var state = CampaignRules.SelectScenarioMode(save.State, true);
        state = CampaignRules.ReplaceDeck(state, 0, new(["changed"]));
        save = save with { State = state, Revision = 2,
            Journal = [new("mode", Expert: true), new("deck", Seat: 0, Deck: new(["changed"]))] };
        var loaded = CampaignSaveJson.Read(CampaignSaveJson.Write(save));
        var verified = CampaignReplay.Verify(loaded, Definition(), save.Compatibility,
            _ => throw new InvalidOperationException("no game"), _ => throw new InvalidOperationException("no game"));
        Assert.True(verified.ExpertScenario);
        Assert.False(verified.Expert);
        Assert.Equal("changed", Assert.Single(verified.Players[0].Deck.Cards));
    }

    private static CampaignDefinition Definition() => new("trors",
        [.. Enumerable.Range(0, 5).Select(index => new CampaignScenario($"s{index}", $"e{index}"))],
        [], [], ["o1", "o2", "o3", "o4"], [], []);

    private static CampaignSave Save() => CampaignSave.Create(
        new("1.0.0", "replay", "rng", "digest",
            [new(ContentSourceIdentity.Shipped, new('a', 64), new('b', 64), new('c', 64))]),
        new(new string('d', 32), "campaign", SessionLifecycle.Active),
        new("trors", false, 42, [new("hero", new(["signature"]), 10)]), Definition());
}

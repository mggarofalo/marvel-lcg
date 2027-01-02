using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Marvel.Session.Tests;

/// <summary>Holds the typed ledger values to the schema 7 spellings that saves already store.</summary>
public sealed class LedgerSpellingTests
{
    [Theory]
    [InlineData(SessionLifecycle.Active, "\"active\"")]
    [InlineData(SessionLifecycle.Retired, "\"retired\"")]
    public void LifecycleKeepsItsStoredSpelling(SessionLifecycle value, string json)
    {
        Assert.Equal(json, JsonSerializer.Serialize(value, SessionSaveJson.Options));
        Assert.Equal(value, JsonSerializer.Deserialize<SessionLifecycle>(json, SessionSaveJson.Options));
    }

    [Theory]
    [InlineData(JournalUnitStatus.Open, "\"open\"")]
    [InlineData(JournalUnitStatus.Complete, "\"complete\"")]
    public void UnitStatusKeepsItsStoredSpelling(JournalUnitStatus value, string json)
    {
        Assert.Equal(json, JsonSerializer.Serialize(value, SessionSaveJson.Options));
        Assert.Equal(value, JsonSerializer.Deserialize<JournalUnitStatus>(json, SessionSaveJson.Options));
    }

    [Theory]
    [InlineData(JournalUnitRole.PhaseStep, "\"phase_step\"")]
    [InlineData(JournalUnitRole.ForcedResolution, "\"forced_resolution\"")]
    [InlineData(JournalUnitRole.TurnControl, "\"turn_control\"")]
    [InlineData(JournalUnitRole.TurnAction, "\"turn_action\"")]
    [InlineData(JournalUnitRole.Terminal, "\"terminal\"")]
    public void UnitRoleKeepsItsStoredSpelling(JournalUnitRole value, string json)
    {
        Assert.Equal(json, JsonSerializer.Serialize(value, SessionSaveJson.Options));
        Assert.Equal(value, JsonSerializer.Deserialize<JournalUnitRole>(json, SessionSaveJson.Options));
    }

    [Fact]
    public void EveryDeclaredValueHasAPinnedSpelling()
    {
        // A new member must be added to the theories above, which pin the save format.
        Assert.Equal(2, Enum.GetValues<SessionLifecycle>().Length);
        Assert.Equal(2, Enum.GetValues<JournalUnitStatus>().Length);
        Assert.Equal(5, Enum.GetValues<JournalUnitRole>().Length);
    }

    [Theory]
    [InlineData("\"Active\"")]
    [InlineData("\"ACTIVE\"")]
    [InlineData("\"active \"")]
    [InlineData("0")]
    [InlineData("null")]
    [InlineData("\"closed\"")]
    public void AStoredLifecycleMustBeAnExactSpelling(string lifecycle)
    {
        JsonObject document = JsonNode.Parse(SessionSaveJson.Write(Save()))!.AsObject();
        document["session"]!["lifecycle"] = JsonNode.Parse(lifecycle);

        Assert.Throws<SessionSaveException>(() => SessionSaveJson.Read(document.ToJsonString()));
    }

    [Fact]
    public void AnUndeclaredLifecycleIsNeverWritten()
    {
        SessionSave save = Save() with
        {
            Session = Save().Session with { Lifecycle = (SessionLifecycle)7 },
        };

        Assert.Throws<SessionSaveException>(() => SessionSaveJson.Write(save));
    }

    [Theory]
    [InlineData("\"Complete\"")]
    [InlineData("\"done\"")]
    [InlineData("1")]
    public void AStoredUnitStatusMustBeAnExactSpelling(string status)
    {
        Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<JournalUnitStatus>(status, SessionSaveJson.Options));
    }

    [Fact]
    public void RetiringIsTheOnlyLifecycleTransitionAndHappensOnce()
    {
        SessionIdentity active = Save().Session;

        SessionIdentity retired = active.Retire();

        Assert.Equal(SessionLifecycle.Retired, retired.Lifecycle);
        Assert.Equal(active.StorageId, retired.StorageId);
        Assert.Throws<InvalidOperationException>(() => retired.Retire());
    }

    private static SessionSave Save() => new(
        SessionSave.FormatName,
        SessionSave.CurrentSchema,
        new SessionCompatibility(
            "1.0.0",
            "engine-replay-v1",
            "mt19937-iso-cxx",
            "state-digest-v2",
            [new(ContentSourceIdentity.Shipped, new string('a', 64), new string('b', 64), new string('c', 64))]),
        new SessionIdentity(new string('d', 32), "table", SessionLifecycle.Active),
        new SessionSetup("rhino", ["spider_man"], [], 7),
        new InitialRecord([], 0, "digest"),
        Revision: 0,
        Cursor: 0,
        EditFrontier: 0,
        CurrentPrompt: null,
        Units: []);
}

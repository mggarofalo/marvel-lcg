using Marvel.Session;
using Xunit;

namespace Marvel.Session.Tests;

/// <summary>
/// Holds a save to the content it names. The list is the engine's choice; no rule decides it:
/// the shipped source first, then each other source once in ordinal order of its id, and a
/// save is refused only for a source it names.
/// </summary>
public sealed class ContentIdentityTests
{
    private static readonly ContentSourceIdentity Shipped =
        new(ContentSourceIdentity.Shipped, Sha('a'), Sha('b'), Sha('c'));

    [Fact]
    public void ASaveNamingTheShippedSourceAndOrderedOthersIsValid()
    {
        SessionSaveJson.Validate(Save(Shipped, Mod("alpha"), Mod("beta") with { CardsSha256 = Sha('1') }));
    }

    public static TheoryData<string, ContentSourceIdentity[]> Malformed => new()
    {
        { "no source", [] },
        { "shipped is not first", [Mod("alpha"), Shipped] },
        { "shipped lacks a file", [Shipped with { CardsSha256 = null }] },
        { "shipped named twice", [Shipped, Shipped] },
        { "a source out of order", [Shipped, Mod("beta"), Mod("alpha")] },
        { "a source named twice", [Shipped, Mod("alpha"), Mod("alpha")] },
        { "a source id with a capital", [Shipped, Mod("Alpha")] },
        { "a source id starting with a digit", [Shipped, Mod("1alpha")] },
        { "an empty source id", [Shipped, Mod("")] },
        { "a source with no file", [Shipped, new("alpha", null, null, null)] },
        { "a fingerprint that is not a SHA-256", [Shipped, Mod("alpha") with { SetupSha256 = "abc" }] },
        { "an uppercase fingerprint", [Shipped, Mod("alpha") with { AbilitiesSha256 = new string('A', 64) }] },
    };

    [Theory]
    [MemberData(nameof(Malformed))]
    public void AMalformedContentListFailsClosed(string reason, ContentSourceIdentity[] content)
    {
        var failure = Assert.Throws<SessionSaveException>(() => SessionSaveJson.Validate(Save(content)));
        Assert.True(failure.Message == "save compatibility identity is invalid", reason);
    }

    [Fact]
    public void ASaveIsNotRefusedForASourceItDoesNotName()
    {
        SessionSave save = Save(Shipped, Mod("alpha"));
        SessionCompatibility loaded = Save(Shipped, Mod("alpha"), Mod("beta")).Compatibility;

        // Compatibility passes, so the replay goes on to deal the game.
        Assert.Throws<GameDealt>(() => SessionReplay.Verify(save, loaded, _ => throw new GameDealt()));
    }

    [Fact]
    public void ASaveNamingASourceThatIsNotLoadedIsRefusedAsMissing()
    {
        SessionSave save = Save(Shipped, Mod("alpha"));

        var failure = Assert.Throws<SessionCompatibilityException>(() =>
            SessionReplay.Verify(save, Save(Shipped, Mod("beta")).Compatibility, _ => throw new GameDealt()));

        Assert.Equal("content_missing", failure.Category);
    }

    [Theory]
    [InlineData("cards")]
    [InlineData("setup")]
    [InlineData("abilities")]
    [InlineData("a file added")]
    [InlineData("a file removed")]
    public void ASaveNamingASourceWhoseFilesChangedIsRefusedAsChanged(string change)
    {
        ContentSourceIdentity saved = new("alpha", Sha('1'), Sha('2'), null);
        ContentSourceIdentity now = change switch
        {
            "cards" => saved with { CardsSha256 = Sha('9') },
            "setup" => saved with { SetupSha256 = Sha('9') },
            "abilities" => saved with { AbilitiesSha256 = Sha('9') },
            "a file added" => saved with { AbilitiesSha256 = Sha('3') },
            _ => saved with { CardsSha256 = null },
        };

        var failure = Assert.Throws<SessionCompatibilityException>(() =>
            SessionReplay.Verify(Save(Shipped, saved), Save(Shipped, now).Compatibility, _ => throw new GameDealt()));

        Assert.Equal("content_changed", failure.Category);
    }

    [Theory]
    [InlineData("cards", "cards_dataset_mismatch")]
    [InlineData("setup", "setup_dataset_mismatch")]
    [InlineData("abilities", "abilities_dataset_mismatch")]
    public void AChangedShippedDatasetKeepsItsOwnCategoryAndIsCheckedBeforeAnyOtherSource(string file, string category)
    {
        ContentSourceIdentity now = file switch
        {
            "cards" => Shipped with { CardsSha256 = Sha('9') },
            "setup" => Shipped with { SetupSha256 = Sha('9') },
            _ => Shipped with { AbilitiesSha256 = Sha('9') },
        };

        var failure = Assert.Throws<SessionCompatibilityException>(() =>
            SessionReplay.Verify(Save(Shipped, Mod("alpha")), Save(now).Compatibility, _ => throw new GameDealt()));

        Assert.Equal(category, failure.Category);
    }

    [Fact]
    public void NarrowingKeepsTheShippedSourceAndOnlyTheNamedOthersInOrder()
    {
        SessionCompatibility loaded = Save(Shipped, Mod("alpha"), Mod("beta"), Mod("gamma")).Compatibility;

        Assert.Equal([Shipped], loaded.Using(new HashSet<string>()).Content);
        Assert.Equal([Shipped, Mod("alpha"), Mod("gamma")],
            loaded.Using(new HashSet<string> { "gamma", "alpha", "absent" }).Content);
        Assert.Same(Shipped, loaded.Shipped);
    }

    [Fact]
    public void TheContentListIsWrittenInItsStoredSpelling()
    {
        string json = SessionSaveJson.Write(Save(Shipped, new("alpha", null, Sha('2'), null)));

        Assert.Contains(
            "\"content\":[{\"source\":\"shipped\",\"cards_sha256\":\"" + Sha('a') + "\",\"setup_sha256\":\"" + Sha('b')
            + "\",\"abilities_sha256\":\"" + Sha('c') + "\"},{\"source\":\"alpha\",\"cards_sha256\":null,\"setup_sha256\":\""
            + Sha('2') + "\",\"abilities_sha256\":null}]",
            json, StringComparison.Ordinal);
        Assert.Equal(json, SessionSaveJson.Write(SessionSaveJson.Read(json)));
    }

    private static ContentSourceIdentity Mod(string id) => new(id, null, Sha('2'), Sha('3'));

    private static string Sha(char digit) => new(digit, 64);

    private static SessionSave Save(params ContentSourceIdentity[] content) => new(
        SessionSave.FormatName,
        SessionSave.CurrentSchema,
        new SessionCompatibility("1.0.0", "engine-replay-v1", "mt19937-iso-cxx", "state-digest-v2", content),
        new SessionIdentity(new string('d', 32), "table", SessionLifecycle.Active),
        new SessionSetup("rhino", ["spider_man"], [], 7),
        new InitialRecord([], 0, "digest"),
        Revision: 0,
        Cursor: 0,
        EditFrontier: 0,
        CurrentPrompt: null,
        Units: []);

    private sealed class GameDealt : Exception;
}

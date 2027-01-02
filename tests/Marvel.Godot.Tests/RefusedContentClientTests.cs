using Marvel.Client;
using Marvel.Desktop;
using Marvel.Protocol;
using Marvel.Tests;
using Xunit;

namespace Marvel.Godot.Tests;

/// <summary>
/// Holds how the desktop reads added content and how the client takes and words the list of
/// folders the game service refused. The folder's location, the protocol bounds and every word
/// shown are choices of this project.
/// </summary>
public sealed class RefusedContentClientTests : LocalGameClientTestBase
{
    [Fact]
    public async Task AClientTakesABoundedListAndRefusesASetupAnswerOutsideTheBounds()
    {
        RefusedContent[] refused = [new("broken", "card 'tide_02' has unknown key 'cost'")];

        var taken = await Read(Choices() with { RefusedContent = refused });
        var longReason = await Read(Choices() with { RefusedContent = [new("broken", new string('r', 241))] });
        var twoLines = await Read(Choices() with { RefusedContent = [new("broken", "one\ntwo")] });
        var missing = await Read(Choices() with { RefusedContent = null! });

        Assert.Equal(refused, taken.Choices!.RefusedContent);
        Assert.Equal("invalid_response", longReason.Error!.Code);
        Assert.Equal("invalid_response", twoLines.Error!.Code);
        Assert.Equal("invalid_response", missing.Error!.Code);
    }

    [Fact]
    public void TheNoticeSaysHowManyFoldersWhichOnesWhyAndWhatFollows()
    {
        Assert.Equal("1 content folder was not loaded", RefusedContentWording.Heading(1));
        Assert.Equal("3 content folders were not loaded", RefusedContentWording.Heading(3));
        Assert.Equal(
            "broken: card 'tide_02' has unknown key 'cost'",
            RefusedContentWording.Line(new("broken", "card 'tide_02' has unknown key 'cost'")));
        Assert.StartsWith("Nothing from this folder is offered; everything else is available.",
            RefusedContentWording.Consequence(1), StringComparison.Ordinal);
        Assert.StartsWith("Nothing from these folders is offered; everything else is available.",
            RefusedContentWording.Consequence(2), StringComparison.Ordinal);
        Assert.EndsWith("restart after fixing one.", RefusedContentWording.Consequence(2), StringComparison.Ordinal);
    }

    [Fact]
    public void TheTestProcessReadsNoDevelopersContentAndTheDefaultIsBesideTheSaves()
    {
        string configured = Assert.IsType<string>(Environment.GetEnvironmentVariable("MARVEL_CONTENT_DIRECTORY"));
        Assert.StartsWith(Path.Combine(Path.GetTempPath(), "marvel-desktop-tests"), configured, StringComparison.Ordinal);
        Assert.False(Directory.Exists(configured));
        Assert.Equal(Path.GetFullPath(configured), DesktopContentDirectory.Resolve());
        Assert.Equal(Path.GetFullPath(Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData), "MarvelLCG", "Content")), DesktopContentDirectory.Resolve(""));
        Assert.Throws<DesktopStorageException>(() => DesktopContentDirectory.Resolve("invalid\0content"));
    }

    [Fact]
    public async Task TheEmbeddedGameOffersWhatItsContentFolderAddsAndListsTheFolderItRefused()
    {
        string saves = Path.Combine(Path.GetTempPath(), "marvel-content-desktop", Guid.NewGuid().ToString("N"));
        string content = Path.Combine(saves, "content");
        string fixture = Path.Combine(RepositoryPaths.Root, "tests", "Marvel.Server.Tests", "Fixtures", "Mods", "tide");
        Directory.CreateDirectory(Path.Combine(content, "tide"));
        Directory.CreateDirectory(Path.Combine(content, "empty_folder"));
        foreach (string file in Directory.GetFiles(fixture))
            File.Copy(file, Path.Combine(content, "tide", Path.GetFileName(file)));
        using var hosts = new DesktopPersistentHosts();

        var endpoint = hosts.Get(RepositoryPaths.Root, ClientComposition.ProcessLog, saves, content);
        using var client = new LocalGameClient(new Marvel.Transport.InProcessTransport(endpoint));
        var setup = await client.ReadSetupAsync(TestContext.Current.CancellationToken);

        Assert.True(setup.Succeeded, setup.Error?.Message);
        Assert.Contains(setup.Choices!.Heroes, hero => hero.Key == "tide");
        Assert.Equal(
            [new RefusedContent("empty_folder", "the folder has none of cards.json, setup.json and abilities.json")],
            setup.Choices.RefusedContent);
        Assert.Same(endpoint, hosts.Get(RepositoryPaths.Root, ClientComposition.ProcessLog, saves, content));
        Assert.NotSame(endpoint, hosts.Get(
            RepositoryPaths.Root, ClientComposition.ProcessLog, Path.Combine(saves, "other"), Path.Combine(saves, "none")));
    }

    private static ValueTask<ClientSetupResult> Read(SetupChoices choices) =>
        new LocalGameClient(new FixedTransport(new EngineResponse(
            EngineProtocol.Version, "local-setup", "", null, null, [], Setup: choices)))
            .ReadSetupAsync(TestContext.Current.CancellationToken);
}

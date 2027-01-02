using Marvel.Protocol;
using Marvel.Tests;
using Xunit;

namespace Marvel.Server.Tests;

/// <summary>
/// Holds what a setup answer says of the content sources the host did not load. The field and
/// its bounds are protocol choices of this project: a client is told which folders were left
/// out and why, in one bounded line each, and is never told where on the host they are.
/// </summary>
public sealed class RefusedContentTests : IDisposable
{
    private static readonly string Fixtures =
        Path.Combine(RepositoryPaths.Root, "tests", "Marvel.Server.Tests", "Fixtures", "Mods");

    private readonly string root = Path.Combine(Path.GetTempPath(), "marvel-content-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }

    [Fact]
    public void AHostWithNoContentRootOrNoRefusedSourceSendsAnEmptyList()
    {
        Assert.Empty(Setup(DatasetGameFactory.Load(RepositoryPaths.Root)).RefusedContent);
        Copy("tide");

        Assert.Empty(Setup(DatasetGameFactory.Load(RepositoryPaths.Root, root)).RefusedContent);
    }

    [Fact]
    public void TheSetupAnswerNamesEachRefusedFolderAndItsReasonInOrdinalOrder()
    {
        Copy("tide");
        Copy("tide", "zz_no_files");
        foreach (string file in Directory.GetFiles(Path.Combine(root, "zz_no_files"))) File.Delete(file);
        Copy("tide", "Not A Source");

        var setup = Setup(DatasetGameFactory.Load(RepositoryPaths.Root, root));

        Assert.Equal(
            [
                new("Not A Source", "the folder's name is not a source id: a lower-case letter followed by lower-case letters, "
                    + "digits or '_', at most 64 characters, and not 'shipped'"),
                new RefusedContent("zz_no_files", "the folder has none of cards.json, setup.json and abilities.json"),
            ],
            setup.RefusedContent);
        Assert.Contains(setup.Heroes, hero => hero.Key == "tide");
        byte[] wire = EngineJson.Write(new EngineResponse(EngineProtocol.Version, "setup", "", null, null, [], Setup: setup));
        Assert.Contains(
            "\"refused_content\":[{\"source\":\"Not A Source\",\"reason\":", System.Text.Encoding.UTF8.GetString(wire),
            StringComparison.Ordinal);
        Assert.Equal(setup.RefusedContent, EngineJson.ReadResponse(wire).Setup!.RefusedContent);
    }

    [Fact]
    public void AFolderTheSystemCannotReadIsReportedInFixedWordsThatNameNoPath()
    {
        Copy("tide", "locked");
        string file = Path.Combine(root, "locked", "cards.json");
        DatasetGameFactory factory;
        using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            factory = DatasetGameFactory.Load(RepositoryPaths.Root, root);
        }

        var refused = Assert.Single(Setup(factory).RefusedContent);
        Assert.Equal(new RefusedContent("locked", "the folder could not be read"), refused);
        Assert.Equal("the folder could not be read", Assert.Single(factory.RefusedSources).Reason);
    }

    [Fact]
    public void AReasonIsOneBoundedLineAndNeverCarriesTheContentRoot()
    {
        string contentRoot = Path.Combine(Path.GetTempPath(), "Players Content");
        string longName = new('n', 200);
        RefusedContentSource[] refused =
        [
            new("paths", $"could not open {contentRoot}{Path.DirectorySeparatorChar}paths{Path.DirectorySeparatorChar}setup.json"),
            new("lines", "first line\r\nsecond\tline\u0007"),
            new("long", new string('r', 500)),
            new(longName, "short"),
            new("blank", " \n "),
        ];

        var listed = RefusedContentProjection.From(refused, contentRoot);

        Assert.Equal(
            $"could not open the content folder{Path.DirectorySeparatorChar}paths{Path.DirectorySeparatorChar}setup.json",
            listed[0].Reason);
        Assert.Equal("first line  second line", listed[1].Reason);
        Assert.Equal(new string('r', 237) + "...", listed[2].Reason);
        Assert.Equal(new string('n', 61) + "...", listed[3].Source);
        Assert.Equal("?", listed[4].Reason);
        Assert.True(RefusedContent.Bounded(listed));
        Assert.All(listed, item => Assert.DoesNotContain(contentRoot, item.Reason, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(refused[0].Reason, RefusedContentProjection.From(refused, contentRoot: null)[0].Reason);
    }

    [Fact]
    public void AtMostSixtyFourFoldersAreListed()
    {
        RefusedContentSource[] refused =
            [.. Enumerable.Range(0, 70).Select(index => new RefusedContentSource($"source_{index:D2}", "broken"))];

        var listed = RefusedContentProjection.From(refused, contentRoot: null);

        Assert.Equal(refused.Take(64).Select(item => item.Source), listed.Select(item => item.Source));
        Assert.True(RefusedContent.Bounded(listed));
    }

    [Theory]
    [InlineData("", "reason", false)]
    [InlineData("source", "", false)]
    [InlineData("source", "two\nlines", false)]
    [InlineData("so\u0000urce", "reason", false)]
    [InlineData("source", "reason", true)]
    public void TheProtocolBoundsAdmitOnlyOneNonEmptyLineForEachNameAndReason(string source, string reason, bool bounded)
    {
        Assert.Equal(bounded, RefusedContent.Bounded([new(source, reason)]));
    }

    [Fact]
    public void TheProtocolBoundsRefuseALongNameALongReasonAMissingListAndTooManyFolders()
    {
        Assert.True(RefusedContent.Bounded([]));
        Assert.True(RefusedContent.Bounded([new(new string('s', 64), new string('r', 240))]));
        Assert.False(RefusedContent.Bounded([new(new string('s', 65), "reason")]));
        Assert.False(RefusedContent.Bounded([new("source", new string('r', 241))]));
        Assert.False(RefusedContent.Bounded(null));
        Assert.False(RefusedContent.Bounded([null!]));
        Assert.True(RefusedContent.Bounded([.. Enumerable.Repeat(new RefusedContent("source", "reason"), 64)]));
        Assert.False(RefusedContent.Bounded([.. Enumerable.Repeat(new RefusedContent("source", "reason"), 65)]));
    }

    private static SetupChoices Setup(DatasetGameFactory factory)
    {
        var response = new EngineHost(factory).Exchange(EngineRequest.ReadSetup("setup-1"));
        Assert.Null(response.Error);
        return Assert.IsType<SetupChoices>(response.Setup);
    }

    private void Copy(string fixture, string? id = null)
    {
        string target = Path.Combine(root, id ?? fixture);
        Directory.CreateDirectory(target);
        foreach (string file in Directory.GetFiles(Path.Combine(Fixtures, fixture)))
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
    }
}

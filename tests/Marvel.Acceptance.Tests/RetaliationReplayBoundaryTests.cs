using System.IO.Compression;
using System.Security.Cryptography;
using Marvel.Rules.Play;
using Marvel.Session;
using Marvel.Sim;
using Marvel.Tests;
using Xunit;

namespace Marvel.Acceptance.Tests;

public sealed class RetaliationReplayBoundaryTests
{
    [Fact]
    public void StrictReplayRejectsTheRecordingAtItsInitialDigest()
    {
        // Replay acceptance is an engine contract: a recording written under
        // another digest version cannot be accepted as current history.
        var failure = Assert.Throws<ReplayDivergenceException>(() =>
            SimulationReplayHarness.Replay(new ReplayConfig(FixturePath(), RepositoryPaths.Root), TextWriter.Null));
        Assert.Contains("game 0 initial digest diverged: expected '{\"v\":3,", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRecordingDivergesAtTheChangedRetaliationOutcome()
    {
        // A corrected outcome cannot silently replace the history that the player
        // actually committed. Read in its own digest spelling, every recorded prompt,
        // event and state agrees through step 8, and step 9 adds the retaliation.
        string[] lines = [.. SimulationRecordFiles.ReadLines(FixturePath())];
        var header = SimulationRecordContract.Read<HeaderRecord>(lines[0], "header");
        var start = SimulationRecordContract.Read<StartRecord>(lines[1], "start");
        var config = new SimulationConfig(header.Scenario, header.Difficulty, header.Heroes,
            header.ModularSets, 1, [start.Seed], null, null, header.PolicySeed,
            header.DecisionLimit, null, RepositoryPaths.Root);
        var game = OpenedGame.Open(SimulationData.Load(RepositoryPaths.Root), config, start.Seed).Game;
        Assert.Equal(start.InitialDigest, FrozenDigestCompatibility.Canonical(game.State));
        for (int index = 0; index < 9; index++)
        {
            var step = ReadStep(lines, index);
            JournalReplay.RequirePrompt(step.Prompt, game.Pending!, $"step {index}");
            var result = game.Resolve(DecisionFor(game, step).Resolve(game.Pending!));
            JournalReplay.RequireEvents(step.Events, result.Events, $"step {index}");
            JournalReplay.RequireFingerprint(step.Digest, FrozenDigestCompatibility.Fingerprint(game.State), $"step {index}");
        }

        var boundary = ReadStep(lines, 9);
        JournalReplay.RequirePrompt(boundary.Prompt, game.Pending!, "step 9");
        var changed = game.Resolve(DecisionFor(game, boundary).Resolve(game.Pending!));
        var failure = Assert.Throws<ReplayDivergenceException>(() =>
            JournalReplay.RequireEvents(boundary.Events, changed.Events, "step 9 events"));
        Assert.Contains("step 9 events diverged: expected 18, got 19", failure.Message, StringComparison.Ordinal);
    }

    private static string FixturePath()
    {
        string path = RepositoryPaths.Repository("tests", "Marvel.Acceptance.Tests",
            "Fixtures", "retaliate-predecessor-91098022.jsonl.gz");
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        Assert.Equal("F9107037687344F2CFDE00005E3ACC2A5494894B1F905C0EF8E94AAE1B0E7BE1",
            Convert.ToHexString(SHA256.HashData(gzip)));
        return path;
    }

    private static StepRecord ReadStep(string[] lines, int index) =>
        SimulationRecordContract.Read<StepRecord>(lines[index + 2], "step");

    private static DurableDecision DecisionFor(Game game, StepRecord step) => new(
        DurableDecision.SimulationActor(game.Pending!, step.Decision), step.Decision,
        step.Targets, step.Resources, step.Values, step.Allocations);
}

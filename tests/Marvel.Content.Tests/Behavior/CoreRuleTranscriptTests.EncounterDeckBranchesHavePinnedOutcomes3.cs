using Marvel.Behavior.Run;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Behavior;
public sealed class CoreRuleTranscriptEncounterDeckBranchesHavePinnedOutcomesTests
{
    [Fact]
    public void EncounterDeckBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/encounter-deck-empty.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(4, results.Count);
        Assert.Equal("69f151f92c21bc30cdd2a95b8fa31f38f8271aa6bccf5009b9f51e3a7deefa7f", results["behavior:rr:encounter-deck.1:empty-with-discard"].Digest);
        Assert.Equal("69f151f92c21bc30cdd2a95b8fa31f38f8271aa6bccf5009b9f51e3a7deefa7f", results["behavior:rr:encounter-deck.2:published-result"].Digest);
        Assert.Equal("c54e59862ccdd8c2b4c85e862187f6c8b7b7019c7ff5847c8552fda99ec52203", results["behavior:rr:encounter-deck.3:published-result"].Digest);
        Assert.Equal("10d650ed17ac9c169a07b03a0c8c569548da9e5c9f5c3ac4e24d340fbd07f434", results["behavior:rr:encounter-deck.4:published-result"].Digest);
    }

    [Fact]
    public void PlayerDeckBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/player-deck-empty.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(4, results.Count);
        Assert.Equal("1b6769c3e76f362e3ca428b1cb70fa161521c7507283571094a1a23e57f1743b", results["behavior:rr:player-deck.1:empty-with-discard"].Digest);
        Assert.Equal("de8228361bc7464c4243b1a02179fbb82bc0545a8c23016816d5401169e99fed", results["behavior:rr:player-deck.2:published-result"].Digest);
        Assert.Equal("abc05333f8decb59b3d506e88fc7acf1ee64035a2d1022e2e634bc5a05c145d4", results["behavior:rr:player-deck.3:published-result"].Digest);
        Assert.Equal("3fe7ec0ae40e91a5f0ab2ac68572ad26c75237bb4a7d7ae34e3d8d55df52ce4d", results["behavior:rr:player-deck.4:published-result"].Digest);
    }
}

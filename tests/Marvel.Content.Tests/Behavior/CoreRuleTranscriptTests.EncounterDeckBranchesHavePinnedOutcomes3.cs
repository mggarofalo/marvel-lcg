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
        Assert.Equal("5f6feeda3c3d396e190c49b4510dfeaa52454c941e9cf3ff836cb616fd3ff0c3", results["behavior:rr:encounter-deck.1:empty-with-discard"].Digest);
        Assert.Equal("5f6feeda3c3d396e190c49b4510dfeaa52454c941e9cf3ff836cb616fd3ff0c3", results["behavior:rr:encounter-deck.2:published-result"].Digest);
        Assert.Equal("b067e5886de10077432d11f057630ff889ea9da495ae4b6197e3e8eaef5a37fd", results["behavior:rr:encounter-deck.3:published-result"].Digest);
        Assert.Equal("2c5528df7e2e45edc6f5ed4826ce6e676e97fd1eb26cb1d460794f54a1036c59", results["behavior:rr:encounter-deck.4:published-result"].Digest);
    }

    [Fact]
    public void PlayerDeckBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/player-deck-empty.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(4, results.Count);
        Assert.Equal("e4ebfaa5719138e8d0953158e6b13c40acaf1072312eb34605f1600357890348", results["behavior:rr:player-deck.1:empty-with-discard"].Digest);
        Assert.Equal("99f05b47984935dcc57d3bcbed2af4551cd59e3d1d862cc024e1ff355402fd4e", results["behavior:rr:player-deck.2:published-result"].Digest);
        Assert.Equal("ddbfe4b0a16b3d80886d9a75c3ff4c3d4af67028ba8193e32ffb35b94b11e52d", results["behavior:rr:player-deck.3:published-result"].Digest);
        Assert.Equal("73c2d7d5890652326580cf01984d1dac12c8f66d7df2210ff7c236be2385a0fe", results["behavior:rr:player-deck.4:published-result"].Digest);
    }
}

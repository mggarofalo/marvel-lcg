using System.Text.Json;
using Marvel.Behavior.Run;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Behavior;
public sealed class CoreCardFaceTranscriptCoreModularNemesisBranchesHavePinnedOutcomesTests
{
    [Fact]
    public void CoreModularNemesisBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/core-modular-nemesis.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Scenario, StringComparer.Ordinal);
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["specs/behavior/core/core-modular-nemesis.feature::The first player breaks an encounter attachment target tie"] = "41135588523337f73ab2e9ecef0b3aec76131ecbbee4f19a218e3f3a93572962",
            ["specs/behavior/core/core-modular-nemesis.feature::Legions of Hydra finds Madame Hydra before counting Hydra enemies"] = "0fdefc9d67619be3ee188112af689e4d4de1bd00d313f31589ec5c516c2d8e92",
            ["specs/behavior/core/core-modular-nemesis.feature::Legions of Hydra counts every Hydra enemy already in play"] = "e9fd4f1e47fc1c113da9b9a982cf51739c9f30e495dedbd0517be9a27a80bed0",
            ["specs/behavior/core/core-modular-nemesis.feature::Madame Hydra places threat after attacking"] = "b81429d12b6ee56618005c5565786267c46c93976588df818000883691e1a654",
            ["specs/behavior/core/core-modular-nemesis.feature::Madame Hydra chooses one of two Legions schemes for her threat"] = "5e2960035281616a02dc8ef2fa8951acb0d03652e54627e4aa55f0bd5f171039",
            ["specs/behavior/core/core-modular-nemesis.feature::Madame Hydra places threat after scheming"] = "5be6b057221310ccf1d847fd754f168f00472ae03e949095642507cf498bd9dd",
            ["specs/behavior/core/core-modular-nemesis.feature::The Doomsday Chair finds M.O.D.O.K. outside play"] = "94ef6716dc0cbfc650014a0bbf312a08845bfa5a3eed9d5b190dd0c33791db9a",
            ["specs/behavior/core/core-modular-nemesis.feature::The Doomsday Chair does not search when M.O.D.O.K. is in play"] = "9ec6cfbf81fb3564ccaac0fc4d7f474029dba9fadf50051c8f58daba2fa6f85d",
            ["specs/behavior/core/core-modular-nemesis.feature::M.O.D.O.K. retaliates against an attacking hero"] = "b9f4ba1b88f56a997e693da6dce0328eb77d5bb9257fded5f32b599584bd6715",
            ["specs/behavior/core/core-modular-nemesis.feature::Biomechanical Upgrades attaches to the highest printed hit points and surges"] = "ad33f9c5f60d1e6787d5f1afaa88a91a0d3142ba86b8e14e5cf82a58d2faee16",
            ["specs/behavior/core/core-modular-nemesis.feature::Biomechanical Upgrades can attach to a facedown Drone"] = "1ae2c9dfe79e3f5837de63dc744eda4ba3642bb3e47890ca49dd69ea10288ac9",
        };
        Assert.Equal(expected.Count, results.Count);
        foreach ((string scenario, string digest)in expected)
        {
            Assert.Equal(digest, results[scenario].Digest);
        }
    }
}

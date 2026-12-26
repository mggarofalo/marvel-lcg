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
            ["specs/behavior/core/core-modular-nemesis.feature::The first player breaks an encounter attachment target tie"] = "9eb286ad8b314dc38746fc0918ae2a4acb0759e360a43f441f915f468347a271",
            ["specs/behavior/core/core-modular-nemesis.feature::Legions of Hydra finds Madame Hydra before counting Hydra enemies"] = "3fb4cb96cc06c829fa98f543539041d9dd168b785841908c9b9b439f1e0dcdb8",
            ["specs/behavior/core/core-modular-nemesis.feature::Legions of Hydra counts every Hydra enemy already in play"] = "0dea5f30623575c9356f23eff2e82737fc24f6283aabe1deade3dbb0b615b089",
            ["specs/behavior/core/core-modular-nemesis.feature::Madame Hydra places threat after attacking"] = "11a19cd6667eecb543d83d6237c1dd15001855dd62506557cb446e29e29d2fbd",
            ["specs/behavior/core/core-modular-nemesis.feature::Madame Hydra chooses one of two Legions schemes for her threat"] = "2aea610527855e996d2ca9a5cbc1363810e4348aab5ec5817c50115d251433f9",
            ["specs/behavior/core/core-modular-nemesis.feature::Madame Hydra places threat after scheming"] = "4975470c26c8da1b3cf976464fb67ca28e2ccb2dffb87a485ab5f85511db028f",
            ["specs/behavior/core/core-modular-nemesis.feature::The Doomsday Chair finds M.O.D.O.K. outside play"] = "930181ae8c4017a3d956e048b084f18a63bdcef6debaff64fc23dbcc8396e262",
            ["specs/behavior/core/core-modular-nemesis.feature::The Doomsday Chair does not search when M.O.D.O.K. is in play"] = "b9a85508c78c1ce0da430b978c6f04e66d3f38e9855a334995d50e52bbbb3ee7",
            ["specs/behavior/core/core-modular-nemesis.feature::M.O.D.O.K. retaliates against an attacking hero"] = "556dadda706952b354674acbe2265ccfd4d5a9c8b47ff4074aff810a48e783ac",
            ["specs/behavior/core/core-modular-nemesis.feature::Biomechanical Upgrades attaches to the highest printed hit points and surges"] = "5ec0de97bdc5ff979f406138f5d41b44c80baade91ef5d76e36e933aa320fda9",
            ["specs/behavior/core/core-modular-nemesis.feature::Biomechanical Upgrades can attach to a facedown Drone"] = "d3d7c6744387b08b1bf4c199798ad15270b21eac3f56d8c8c5c40ee2aad39896",
        };
        Assert.Equal(expected.Count, results.Count);
        foreach ((string scenario, string digest)in expected)
        {
            Assert.Equal(digest, results[scenario].Digest);
        }
    }
}

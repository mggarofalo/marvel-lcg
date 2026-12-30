using System.Text.Json;
using Marvel.Behavior.Run;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Behavior;
public sealed class CoreCardFaceTranscriptKlawCardAbilityBranchesHavePinnedOutcomesTests
{
    [Fact]
    public void KlawCardAbilityBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/klaw-card-abilities.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(34, results.Count);
        // Klaw II reveals The Immortal Klaw, including during expert setup.
        // The side scheme's threat, +10 hit points and search shuffle are retained.
        Assert.Equal("9295a6b46e11368801c12e1246482e53ec7021aa67378d2cd85ea0e2a74f3d42", results["behavior:card:01114:search-encounter-deck-and-discard-pile-for"].Digest);
        Assert.Equal("c25738b1337a8ca3bc9960f1abac2d79f12d4f2f267c2d7eb9a855a97c6074df", results["behavior:card:01114:when-klaw-attacks-give-him-1-additional"].Digest);
        Assert.Equal("0c6acbeba8a61cb74328ceafd5af2b0362b590e202a07fd1b78fdd54c8e081da", results["behavior:card:01115:toughness"].Digest);
        Assert.Equal("f3561446bf502ac6daea77d8e84f9ced0eba06a9f2fbb904627824d95d498925", results["behavior:card:01115:when-klaw-attacks-give-him-1-additional"].Digest);
        Assert.Equal("5ad1b58dedf1c0dd9b928bac6440f7af796f02099ad9725d6aef6ef1f8163f00", results["behavior:card:01118:attach-klaw"].Digest);
        Assert.Equal("954da124d0aeeb3ba451c77640c4921eebaefab899e31488798ed4a996d954fc", results["behavior:card:01119:attach-klaw"].Digest);
        Assert.Equal("b7280679eeb5df955c64a6c1796b98853d6629e7e562c278ce7e342cd6063647", results["behavior:card:01125:place-additional-1-per-hero-threat-here"].Digest);
        Assert.Equal("caf1d4aba435e55e9395866ec27be49a1c7b2513b15395f168442913ab5e493c", results["behavior:card:01126:place-additional-1-per-hero-threat-here"].Digest);
        Assert.Equal("55e4c8d8dfc7e242c8f09f96ed3bf1c62c17d5af126be184dbb6fcbf4d999131", results["behavior:card:01127:klaw-gets-10-hit-points"].Digest);
        Assert.Equal("3960c609aefe8474bcd5acd21a250184df6929cdf92abab324a04a86625390ab", results["behavior:card:01122:discard-1-card-at-random-from-your"].Digest);
        Assert.Equal("42860662ec471cc7f2adc064e9b24bef93d0a6c3d2fd5a8358002e7a38e85d10", results["behavior:card:01122:klaw-attacks-you"].Digest);
        Assert.Equal("add3bc3d82485e0bf4957fb77707864eecebf3663903fbcc9eb6671e3fb64a86", results["behavior:card:01122:if-attack-deals-damage-place-1-threat-condition-not-met"].Digest);
        Assert.Equal("fd4f094e512023c89095138cf039a4ceefa7465a8951382f151e35b68d487e39", results["behavior:card:01123:either-spend-energy-mental-physical-resources-or-choice-1"].Digest);
        Assert.Equal("40ae2a8607bbc759cbf62714f0fcb94ae1b9cbef73bf4fe4fb5390ace8b21418", results["behavior:card:01123:either-spend-energy-mental-physical-resources-or-choice-2"].Digest);
        // With every character exhausted and one mental resource, that resource is what is spent.
        Assert.Equal("29ed61dddde5207e3ceed93e3a65afb3fa81534edaed89b8dbfbb325f95241a5", results["behavior:rr:choose-option.1:most-fully-resolved"].Digest);
        Assert.Equal("cd45a525fa4fa1783365528571fe3bb2bd44db3b18c3ab17b09a6581656de48a", results["behavior:card:01124:klaw-heals-4-damage"].Digest);
        Assert.Equal("58bcf4ebe8ea782fa84e0173abd6c797e98bce20a4cf4872c38c2824d66f7fa6", results["behavior:card:01124:if-no-damage-was-healed-way-card-condition-met"].Digest);
        Assert.Equal("aa537ce644769bbf8428090be1f15eb69586411a438893f2e60788a8e96f8097", results["behavior:card:01124:take-2-damage"].Digest);
        Assert.Equal("1f38254b3f5f7d012bceccaff0ec8dc9b3df42daf2f15ef5777395f5e5a3d6a1", results["behavior:card:01123:if-activation-deals-damage-you-exhaust-your-condition-met"].Digest);
        Assert.Equal("5c03dd90f83780094d4815a2141da8feb45c8aaa8dad91a3ede383f6c6fd15ed", results["behavior:card:01123:if-activation-deals-damage-you-exhaust-your-condition-not-met"].Digest);
        Assert.Equal("0afdf34834da235a8fd38e92cdf53cd1c5119088b06668a27bc57f964c96ffc1", results["behavior:card:01128:discard-cards-from-encounter-deck-until-masters"].Digest);
        Assert.Equal("432ee3fbe0d8ce735d87690ac71cfe5e1722bf3a730d88661cf3b995c9aa3fbf", results["behavior:card:01129:after-radioactive-man-attacks-you-discard-1"].Digest);
        Assert.Equal("3f33770182b52f31a4887bfd250ae6ced799166aeddd308bcfc4fcba98d751bd", results["behavior:card:01129:discard-1-card-at-random-from-your"].Digest);
        Assert.Equal("77ddbc98ef34b7fa03f42b9b3c2bf01542f0dddc5846b3fb68417bf2761dca77", results["behavior:card:01130:when-whirlwind-attacks-you-also-resolve-his"].Digest);
        Assert.Equal("b113ae37545cdf29ab297277c88437cc08058165bc6618ee54eb353500c359a1", results["behavior:card:01130:deal-1-damage-each-hero"].Digest);
        Assert.Equal("df8609958e3d16e9279cc573d9d353a4797f5a049ec2e7fe559e36f8ac399a61", results["behavior:card:01131:after-tiger-shark-attacks-give-him-tough"].Digest);
        Assert.Equal("973cc07698e5998feca0ff2bfbbe60daad1e32fa065f3b5a443968c5cc39050a", results["behavior:card:01131:give-villain-tough-status-card"].Digest);
        Assert.Equal("cd9ad4ad964135253cbbbe8f1401264678e1bee37e497adc605f03baa95aef65", results["behavior:card:01132:star-engaged-player-must-defend-against-melter-condition-met"].Digest);
        Assert.Equal("0475ee740c2fbf8d3307dfe44ba720c8d127703a0e765fabae3dfe0f16447e89", results["behavior:card:01132:star-engaged-player-must-defend-against-melter-condition-not-met"].Digest);
        Assert.Equal("b248595d413598f21721c7faf3d3d976699b93b3dce3b40789aae9a01b8ca410", results["behavior:card:01132:exhaust-each-ally-you-control"].Digest);
        Assert.Equal("1e87d6ff982df5e9bf5fd3cd1125662e8b79a28acf05c4dfb352fd22b0cb2d8f", results["behavior:card:01133:each-masters-evil-minion-attacks-hero-it"].Digest);
        Assert.Equal("2a7ef14938b79e4e25d9dcf831be427f64be7c5cf580cd9e5fb778b1edf3b27b", results["behavior:card:01133:if-no-attacks-were-made-way-search-condition-met"].Digest);
    }

    [Fact]
    public void UltronAttachmentBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/ultron-attachments.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(8, results.Count);
        Assert.Equal("c478d998bde55fae26acf16385ec4965c1471de49c0d9b8919e6461777add851", results["behavior:card:01141:attach-ultron"].Digest);
        Assert.Equal("06d075f8df7237a65f24e8bd145ad509371cf43914bd1104b3fde07f045e8e43", results["behavior:card:01141:after-ultron-schemes-place-1-threat-on"].Digest);
        Assert.Equal("38afa10d7f6ca9d5f89681dd9a8a7256e452911c6740d2123555bcdf9af7e929", results["behavior:card:01142:attach-ultron-drones-environment"].Digest);
        Assert.Equal("4dfc607d13c6f459c21e5d43cde6a988f409543bed6b1a234b8c57a6b4d98fed", results["behavior:card:01142:each-facedown-drone-minion-gets-1-atk"].Digest);
        Assert.Equal("97c5f2281afa6c91d48f2bc183036e12ba5b8cf2778c81114bdf9a78712d6f0c", results["behavior:card:01152:attach-villain"].Digest);
        Assert.Equal("99913cb5a3b5472dd3459fd0e0e07c61514c255526869349412c705570914681", results["behavior:card:01152:exhaust-your-hero-and-spend-physical-physical"].Digest);
        Assert.Equal("a00634cc0fee28017109783a5bd03c23d105c1fa02310da42083c78ce58430ad", results["behavior:card:01153:attach-villain"].Digest);
        Assert.Equal("b5e43eda552bf8280815b2be7e42de5a30d36dc040895610078234f349915af6", results["behavior:card:01153:exhaust-your-hero-and-spend-energy-energy"].Digest);
    }

    [Fact]
    public void UltronMainSchemeBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/ultron-main-schemes.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(11, results.Count);
        Assert.Equal("484e055d2a32dacf334a80e6de8f34276d4fa0492a6396be5fda1e33a6c9aecb", results["behavior:card:01137b:each-player-puts-top-card-their-deck-one-player"].Digest);
        Assert.Equal("111b8ba567bb89da3f022aa7566622f4a8a5c7990774352e0afe25118e28c70a", results["behavior:card:01138a:each-player-puts-top-card-their-deck-one-player"].Digest);
        Assert.Equal("22090dbb713477c577c04b4fd198adb12a49353bf452abece7bdb2a87c74c045", results["behavior:card:01138a:each-player-puts-top-card-their-deck-multiple-players"].Digest);
        Assert.Equal("5e6a30fb2a0657fb59acecc62eec84841caf24c5a389e8ad1a054eadff8fd452", results["behavior:card:01138b:after-placing-threat-here-during-step-one-choice-1"].Digest);
        Assert.Equal("faeef2cb8480477958693b9c9db76e5e4b7a83c8889e306bd9b60e74516b8da7", results["behavior:card:01138b:after-placing-threat-here-during-step-one-choice-2"].Digest);
        Assert.Equal("d25880df38a41cb649d08b84cfad28ea05cbed7f34c5fe1774d8775a20fe4bd4", results["behavior:card:01138b:after-placing-threat-here-during-step-one-multiple-players"].Digest);
        Assert.Equal("5bc415b179d40e33dada6db3ea2689ce61b053f7348b6257471848653ab80243", results["behavior:card:01139a:each-player-puts-top-card-their-deck-one-player"].Digest);
        Assert.Equal("f44e6da704c46fb51786753212d2e6fd19859121c2dd1d9002a6c9f64da478cf", results["behavior:card:01139a:each-player-puts-top-card-their-deck-multiple-players"].Digest);
        Assert.Equal("064d3710ffa7717ce5f48f72ff0fd828d8eda7e86d4b1d59cd4fa0d8c4859698", results["behavior:card:01139b:threat-cannot-be-removed-from-scheme"].Digest);
        Assert.Equal("fb7e165f70c6b49f985b39846baa69e17bf15cca6ea19d299a354d2bee913540", results["behavior:card:01139b:if-stage-is-completed-players-lose-game-condition-met"].Digest);
    }

    [Fact]
    public void UltronSideSchemeBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/ultron-side-schemes.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(6, results.Count);
        Assert.Equal("e0dba05c4bfd63a64fc45778bc99a266042f3cb26a4ac6f45ea39ba11dd4cd6d", results["behavior:card:01148:each-player-puts-top-card-their-deck-one-player"].Digest);
        Assert.Equal("13cf55e695164cb0a09c3e202edf5976a2798d7646565104eb7dd177887d3620", results["behavior:card:01148:each-player-puts-top-card-their-deck-multiple-players"].Digest);
        Assert.Equal("6d322232753736562286713940147037055f873b40f02bdafbf8040c55de25eb", results["behavior:card:01150:first-player-puts-top-2-cards-their"].Digest);
        Assert.Equal("be6307228918d31f105da283e4edd56cf0cb866958c4303a38b3e28e722d7b9b", results["behavior:card:01151:each-player-chooses-either-place-2-threat-one-player"].Digest);
        Assert.Equal("e64e6b69b72d1bc3891f6c484db28fdef1c14770112dac6b0f34efdf43d7d3b3", results["behavior:card:01151:each-player-chooses-either-place-2-threat-multiple-players"].Digest);
    }

    [Fact]
    public void UltronVillainAndDroneBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/ultron-villain-and-drones.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(9, results.Count);
        Assert.Equal("ce0b01fc76840bf4213e096f6ae784b32b2ed61e26e328836c7755571b3aa6a5", results["behavior:card:01134:after-ultron-attacks-you-choose-either-place-choice-1"].Digest);
        Assert.Equal("8c4fb26608badf80990a378e83e8e21b88b2cf181953dd53195ca85cb6062b98", results["behavior:card:01134:after-ultron-attacks-you-choose-either-place-choice-2"].Digest);
        Assert.Equal("da90bf739fe5217035148d0cfbd8460b09107e0e8cf00cb9ce62237195e7bfbe", results["behavior:card:01135:when-ultron-attacks-you-put-top-card"].Digest);
        Assert.Equal("e2b6a87574193d119ff37bf80a0e1a72988604f6e608eae4d552672144e86578", results["behavior:card:01135:until-end-his-attack-ultron-gets-1-multiple"].Digest);
        Assert.Equal("e87918607b985b6e512fd3d9cd7952c7b4eb0c06c025002bfffc4c93a9b49526", results["behavior:card:01136:search-encounter-deck-and-discard-pile-for"].Digest);
        Assert.Equal("3c42afe33b20f1961144b11b1674796be097c57554890c7fd6a347850e57f197", results["behavior:card:01140:each-facedown-drone-minion-engaged-with-player"].Digest);
        Assert.Equal("3a7beaa89a499127bd7c5450a1d231a8aedd510575addd8f0cf644cb102128d2", results["behavior:card:01143:guard"].Digest);
    }

    [Fact]
    public void UltronTreacheryBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/ultron-treacheries.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(16, results.Count);
        Assert.Equal("b7773b562f01497f5fb693cdadd274394966e495e99a0bd5f736b23d27d08b58", results["behavior:card:01145:ultron-schemes"].Digest);
        Assert.Equal("290ea4d9cefddf38cc617c41db694f0acef9fb75babd3d60a733f5af069ce2f2", results["behavior:card:01145:discard-top-card-your-deck-for-each-zero"].Digest);
        Assert.Equal("423f9f35d741c86320ab247acdb9a93b6e56bf1b97736d8ca9839c4e2659ade0", results["behavior:card:01145:discard-top-card-your-deck-for-each-multiple"].Digest);
        Assert.Equal("42e1ed87da4cd158d682438f367fa69b338f863e01528c2f08d8844505e79091", results["behavior:card:01145:ultron-attacks-you"].Digest);
        Assert.Equal("d9ffe25e6c4f40178afc8dbbac532d90f5597dc00119627e7dceb28346ad2b96", results["behavior:card:01145:discard-top-card-your-deck-for-each-one-2"].Digest);
        Assert.Equal("87b81e9bc69ca4c7c8acb7cefea07cfa3ed9cf6033e4df4c90cf3aa4a4c5af49", results["behavior:card:01145:discard-top-card-your-deck-for-each-multiple-2"].Digest);
        Assert.Equal("84c02db63f07c423564609c1305530de3f3e15a514597147ba57cf82dcb1f26f", results["behavior:card:01146:ultron-heals-2-damage-for-each-drone-zero"].Digest);
        Assert.Equal("0933720c99d097aa396d6d232b8b64a715e742c30a2f1f88693a98538f977706", results["behavior:card:01146:ultron-heals-2-damage-for-each-drone-one"].Digest);
        Assert.Equal("e98768a4a5e5d56961240631b0c39af3a929aa9b45a2a7c75bccb109e3b6f8cb", results["behavior:card:01146:ultron-heals-2-damage-for-each-drone-multiple"].Digest);
        Assert.Equal("60fbeeb761e270ab36cf6f3ce057f74ca24247002d0efda87d95259a63c86ab2", results["behavior:card:01146:ultron-heals-1-damage-for-each-drone-zero"].Digest);
        Assert.Equal("f7a6e3a826a4c70cb5095e7dd44ebb7ae4242bb067149892a92dcb7ae02624aa", results["behavior:card:01146:ultron-heals-1-damage-for-each-drone-one"].Digest);
        Assert.Equal("17d4fc004fc694d539b0454e1667ca7c2cef5f420fed0c93226df1f41c5e4ea0", results["behavior:card:01146:ultron-heals-1-damage-for-each-drone-multiple"].Digest);
        Assert.Equal("f9e007f42704990be4672fb1fef0af5c61ac6835038d28b69dfc41c036ec06fa", results["behavior:card:01147:each-drone-minion-engaged-with-your-hero"].Digest);
        Assert.Equal("19e46113470f84440ce82121f3bde2d0273ac2c3c10f2bb05df4ac97bc551ec7", results["behavior:card:01147:if-no-attack-was-made-way-put-condition-met"].Digest);
    }
}

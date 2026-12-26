using Marvel.Behavior.Run;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Behavior;
public sealed class CoreRuleTranscriptOwnershipTests
{
    [Fact]
    public void OwnershipAndControlBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/ownership-control.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(4, results.Count);
        Assert.Equal("1fdea8f9392f90011bd2447983e12d9b655b1b5274693289d23704395f38ff9f", results["behavior:rr:ownership-and-control.2.1:published-result"].Digest);
        Assert.Equal("8f49d945c351f4e48058f9cd508a184bd53e47118ad7dc8365af7148baa33617", results["behavior:rr:cost.7:published-result"].Digest);
        Assert.Equal("c348e0eb9f8878a9d46d952ed7841576fea515d9295642098ee7ca2da3a29fe7", results["behavior:rr:ownership-and-control.8:published-result"].Digest);
    }

    [Fact]
    public void ThreatPreventionBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/threat-prevention.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(2, results.Count);
        Assert.Equal("90aa871cd0f4fb79b04e9c7dc76296dab638aac7a6397d9c4afbb7878a91f170", results["behavior:rr:prevent.2:published-result"].Digest);
        Assert.Equal("48574bf29502c3e876257ff6534044c7d6ec1f7c60f862d3ede76f5e02801664", results["behavior:rr:you-your.2:published-result"].Digest);
    }

    [Fact]
    public void TimingWindowBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/timing-windows.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(7, results.Count);
        Assert.Equal("00a63d47e6808236abb329b21cbe0628cec6f03cd404047508e67254769f44e2", results["behavior:rr:interrupt.2:published-result"].Digest);
        Assert.Equal("026a132edee654c6d273058b7033859d2fcb043e84497aef9bcea7dfb895c8dc", results["behavior:rr:interrupt.4:published-result"].Digest);
        Assert.Equal("c5bc2f6315f74945def969c789bbf6153a0f7deb8b100e7ab01f65cf4cd1205b", results["behavior:rr:interrupt.5:published-result"].Digest);
        Assert.Equal("d3c5c3462171b9dedf86375a953644e75c404507550cd8f0e693a4ac936ae87b", results["behavior:rr:response.2:published-result"].Digest);
        Assert.Equal("fda5f591b78cfb87cb8ece26ca496138b5e29a50e0c736a27f0e8804e753e245", results["behavior:rr:triggering-condition.1:published-result"].Digest);
        Assert.Equal("58d3d03294422c78f6c253ffa6e82f9082c0c533a38085f287ecd24b80b3a77d", results["behavior:rr:response.4:published-result"].Digest);
    }

    [Fact]
    public void AllyLimitHasPinnedOutcome()
    {
        TranscriptResult result = Assert.Single(CoreTranscriptCorpus.All, result => result.Scenario.StartsWith("specs/behavior/core/ally-limit.feature::", StringComparison.Ordinal));
        Assert.Equal("behavior:rr:ally-limit:published-result", result.Obligation);
        Assert.Equal("7f01da82195b23fc18f7e485a42757993818c1e2164e2e897e1b36ada2dd54ab", result.Digest);
    }

    [Fact]
    public void AttachmentBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/attachments.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(7, results.Count);
        Assert.Equal("e71dc2c562ede3f4063c2469ce4fd52bad56f055252114399414fdbe3648b0d5", results["behavior:card:01009:attach-enemy"].Digest);
        Assert.Equal("f0518983946e810e41bf28f8d61be59974ad8ed1bc3ca6d5023279bc07cccc56", results["behavior:rr:attach-to:published-result"].Digest);
        Assert.Equal("915f26f4587facfd4ae18f66426941e8bacc5c72f980dc7be244e4b6eb1f3bf5", results["behavior:rr:attach-to.1:published-result"].Digest);
        Assert.Equal("77708b95757b9eaf0db3f504cc79629bc094ee295cb6c16805e0264785b44787", results["behavior:rr:attach-to.3:published-result"].Digest);
        Assert.Equal("350e52adaff20d8b4f921d2759c8693f9233f53daee680a0f907f014e5906d72", results["behavior:rr:max-maximum.4:published-result"].Digest);
        Assert.Equal("5e6c90bc91fc922ce7a6e1f58c6718565c6d97a3cd97dc7f64b0484b54ff2ee2", results["behavior:card:01163:attach-minion-with-highest-printed-hit-points"].Digest);
        Assert.Equal("beb648c969c639577cf26c74d06c42e603017e03f046ff4e5e6aa6f70269c976", results["behavior:card:01163:if-there-are-no-minions-in-play-condition-met"].Digest);
    }

    [Fact]
    public void CharacteristicBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/characteristics.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(5, results.Count);
        Assert.Equal("d568caeda83720ab33e694953327e6557e45feb53d4a873c3240e728f8de26b5", results["behavior:card:01039:you-get-1-hit-point"].Digest);
        Assert.Equal("fa7f3c8a80838caf0c4f4fff04d235cfd025d6586555dfc92781bf2b517c1d56", results["behavior:rr:attachment.1:published-result"].Digest);
        Assert.Equal("ab720a4c0ac87d543eaf411ca7eb6ece36ace870a1f5740fd73bbcff98c24f91", results["behavior:card:01039:exhaust-rocket-boots-and-spend-mental-resource"].Digest);
        Assert.Equal("eb95cab244f7326fa8aa2e6f35cc293402176dfe5d3e50543d4e01be2d98e8a9", results["behavior:rr:modifiers.6.1:published-result"].Digest);
        Assert.Equal("4b94d7f6b4b8cb93c15c8ba64da2b39b7d9ae54b573d514db46af613b89b06d1", results["behavior:rr:lasting-effects.4:published-result"].Digest);
    }

    [Fact]
    public void PlayAreaBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/play-areas.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Single(results);
        Assert.Equal("e1ba3c8d04d98686424a6ab3e2fab607dcd7a34bdbd24d7fb460a4453e92016f", results["behavior:rr:play-area.1:published-result"].Digest);
    }

    [Fact]
    public void MainSchemeBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/main-scheme.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(4, results.Count);
        Assert.Equal("c5dfe771c68cedb338699c609c08258be12056b0deaa702d35f790702a132893", results["behavior:rr:main-scheme-main-scheme-deck.2:published-result"].Digest);
        Assert.Equal("d9ba83e5a03b619b4e19f870b2f5a38a7dd3eca44c01bf60a60a667f6cf44d47", results["behavior:rr:main-scheme-main-scheme-deck.2.1:published-result"].Digest);
        Assert.Equal("432ea836189d2778962534a033934fb98b22509a73c7e9c2e9c951bbb0b5e359", results["behavior:rr:main-scheme-main-scheme-deck.6:published-result"].Digest);
        Assert.Equal("7ea2f7fab7f40530f1024c5157d8d595cf2b83ae457ee2c267461b764464ed97", results["behavior:card:01117b:if-stage-is-completed-players-lose-game-condition-met"].Digest);
    }

    [Fact]
    public void EncounterIconBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/encounter-icons.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(5, results.Count);
        Assert.Equal("3d3f20a7e2b69170c888477c45e6d14541f41bbbddb1016bcad175305eb0eafc", results["behavior:rr:acceleration-icon.1:published-result"].Digest);
        Assert.Equal("aa625c6f4f517806e945f969ab27ea52b5c33a4497a4035170df6a0a59d52446", results["behavior:rr:acceleration-icon.2:published-result"].Digest);
        Assert.Equal("9c0752b6c76ac9e315956f8729eb4a88a787c5006c8beccffd68295c33e86853", results["behavior:rr:acceleration-icon.3:published-result"].Digest);
        Assert.Equal("af3283a373a2d2cb8211ca6d28de2da1affd3b31d5866ddfad2948a641746052", results["behavior:rr:crisis-icon.1:published-result"].Digest);
        Assert.Equal("ed4a9adac4e6d953b0d626a94dd7c0b2ccb91fbd1fffae4f15ede899ecd964b8", results["behavior:rr:hazard-icon:published-result"].Digest);
    }

    [Fact]
    public void EncounterRevealBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/encounter-reveal.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(10, results.Count);
        Assert.Equal("4b7562c3b879ba8dfadbe92d583707349cdfc480606833fce2af60c934dedaf6", results["behavior:rr:reveal.5:published-result"].Digest);
        Assert.Equal("6e78eb830fc2ed0281f66d23fa82a0aa4a6312914d070015ea701a860bcbfcc6", results["behavior:rr:treachery.1:published-result"].Digest);
        Assert.Equal("3c2c60bd5e72978ebed07378c965ac1efa88d35b9c154df8f062b93288850f26", results["behavior:card:01104:if-no-damage-was-healed-way-card-condition-met"].Digest);
        Assert.Equal("d418f514ad8169430eeafc810bdb1b9aca4a0716c381d232fa0dc67a332d5edd", results["behavior:rr:reveal.8:published-result"].Digest);
        Assert.Equal("eef88ca46269dba89e6e4db930061676138e9d2b415c03e68f4311ed56d2ba32", results["behavior:card:01106:rhino-attacks-you"].Digest);
        Assert.Equal("032d321e3e8069bc0b8c369dda82709a61655c6d9d74c62e1274491b1cd63fbc", results["behavior:card:01149:each-player-discards-top-3-cards-their-one-player"].Digest);
        Assert.Equal("44e2ea710459e2cd3515f57ff1d2ef6b251476d5f822172a07635c855be63903", results["behavior:card:01149:each-player-discards-top-3-cards-their-multiple-players"].Digest);
    }

    [Fact]
    public void CoreIdentityObligationBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/legal-work.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(10, results.Count);
        Assert.Equal("7fd229b787e18021a1dcb3c12b8d7cd6b0ce2a56325d6b65ea6c14f9a76e9dd0", results["behavior:card:01160:you-may-flip-alter-ego-form-declined"].Digest);
        Assert.Equal("cf0a97d63c60ce990dc8003510721e1c78386eabfe469035b814ab4359088f44", results["behavior:card:01160:you-may-flip-alter-ego-form-accepted"].Digest);
        Assert.Equal("0b43c7334580c7621b51d821eb18e1998469c70b23add13e63c752445adfb044", results["behavior:card:01155:you-may-flip-alter-ego-form-accepted"].Digest);
        Assert.Equal("4a9290df1676b5bbde293c9ba1859cf1c8a8c94add8fb789c743790633ae93cb", results["behavior:card:01155:you-may-flip-alter-ego-form-declined"].Digest);
        Assert.Equal("88a3f8a170084a200ab2a10160881d3448b3aed703fa1704fdef05022178246d", results["behavior:card:01165:you-may-flip-alter-ego-form-accepted"].Digest);
        Assert.Equal("f1305c10f502f2185e268baa393a2f3352b8afefc6b8898e7cf58ef9fd8e0fdd", results["behavior:card:01165:you-may-flip-alter-ego-form-declined"].Digest);
        Assert.Equal("4793c668d4fd6195fa801f8810dbc867caeb1b083eef2e963cb99bb44b412e96", results["behavior:card:01170:you-may-flip-alter-ego-form-accepted"].Digest);
        Assert.Equal("8498d679d29c3cfca07f22d78706a1edfe609c8a452362644d4182e031507e90", results["behavior:card:01170:you-may-flip-alter-ego-form-declined"].Digest);
        Assert.Equal("1de9238f4c1768eb5dcdc7dbd16e845885bc52cfc605b35e654309bb67abd863", results["behavior:card:01175:you-may-flip-alter-ego-form-accepted"].Digest);
        Assert.Equal("d2e3a2d982814cd799467ac7e31e959fe30d36bac75cb6275de527765689bcfe", results["behavior:card:01175:you-may-flip-alter-ego-form-declined"].Digest);
    }

    [Fact]
    public void BasicPowerBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/basic-powers.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(5, results.Count);
        Assert.Equal("6660f96ec222dde5279536a9ec004e51ae6a73aa583c82f3c8bc2a178c5145d9", results["behavior:rr:attack-player-ability-type.1:published-result"].Digest);
        Assert.Equal("942b3f35ed731a8ae795d8caed292b95f62b12460986c782cad937ccb7c8ed61", results["behavior:rr:ally.2:published-result"].Digest);
        Assert.Equal("ac1415d8c96bce60f51a36ac21f2f65723ff116df2338f9236ed8b695656a881", results["behavior:rr:thwart.1:published-result"].Digest);
        Assert.Equal("e4f1d52609b0ce090709c292ebd6a80c72c9ebcc0d12070159faeabfe02851b3", results["behavior:rr:consequential-damage.1:published-result"].Digest);
        Assert.Equal("dba1e01311905fbce8e7c9b0fc193e2e56e1b434f7e6b254343fbca5623d9127", results["behavior:rr:recover-recovery:published-result"].Digest);
    }

    [Fact]
    public void BasicPowerRestrictionBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/basic-power-restrictions.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(3, results.Count);
        Assert.Equal("a37137c6b2691ee7ea6fe9eb3c1f77b3b0df80a24700f85ae5f96f0cd4b7f536", results["behavior:rr:guard:published-result"].Digest);
        Assert.Equal("b7cf2f9a6729264ef305049fa6cd94d06c3a087c382a8b80007c532d0c2ddace", results["behavior:rr:thwart.1.1:published-result"].Digest);
        Assert.Equal("830780f5daff80704e11a06551aef007227c90f4eb7b4790847301fd3f23f66e", results["behavior:rr:recover-recovery.1:published-result"].Digest);
    }
}

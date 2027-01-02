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
        Assert.Equal("ac01f66821b8e221fe3d1a64baf4af162e0204213ad14aed31c5bdef88a76b25", results["behavior:rr:ownership-and-control.2.1:published-result"].Digest);
        Assert.Equal("449440ad776a66e4374a57b6928e81e5958ff98844c9ffc38c418ae5e079aecb", results["behavior:rr:cost.7:published-result"].Digest);
        Assert.Equal("0b1a9750f06304a55fb216c1ff43b6cf706b59ddc60288a917a64fc22076b78c", results["behavior:rr:ownership-and-control.8:published-result"].Digest);
    }

    [Fact]
    public void ThreatPreventionBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/threat-prevention.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(2, results.Count);
        Assert.Equal("78130582fe1468cac694c95876f7a212f522bab48091b3338f00b56086f84200", results["behavior:rr:prevent.2:published-result"].Digest);
        Assert.Equal("476315b4bf4e08ffe0b646513282d1fe92c2deecb5e5eb9cc604527d11fe28f8", results["behavior:rr:you-your.2:published-result"].Digest);
    }

    [Fact]
    public void TimingWindowBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/timing-windows.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(7, results.Count);
        Assert.Equal("098e38e2f6dee9521111b7c4d8540e6efa5608455e9702fa4164281462a7873d", results["behavior:rr:interrupt.2:published-result"].Digest);
        Assert.Equal("845975f00bb01af998796e96ef160177c01bd09d8e5ed406c31d45e56840982a", results["behavior:rr:interrupt.4:published-result"].Digest);
        Assert.Equal("769871f392299cca0f8ed228bae970ff379d2a0fd4294f9f37bcf4161b6b3b56", results["behavior:rr:interrupt.5:published-result"].Digest);
        Assert.Equal("913937c5e5be83981539fa3a57b60bc99b82eedba52ef052f968124747bcab1f", results["behavior:rr:response.2:published-result"].Digest);
        Assert.Equal("f485c60b98962fb21bfe88f54624b59b08de2ed1c458c1249aeb4b49bb6aa126", results["behavior:rr:triggering-condition.1:published-result"].Digest);
        Assert.Equal("d4b4ce6d8244693298af4f6bfafce9b8d77c75d51d59f0d70be684e7f1b38be7", results["behavior:rr:response.4:published-result"].Digest);
    }

    [Fact]
    public void AllyLimitHasPinnedOutcome()
    {
        TranscriptResult result = Assert.Single(CoreTranscriptCorpus.All, result => result.Scenario.StartsWith("specs/behavior/core/ally-limit.feature::", StringComparison.Ordinal));
        Assert.Equal("behavior:rr:ally-limit:published-result", result.Obligation);
        Assert.Equal("8a62486d70217d5aa9c12f55523b1ac2dcd8b0dfd3989ad7da8f1bfcb0ee4be0", result.Digest);
    }

    [Fact]
    public void AttachmentBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/attachments.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(7, results.Count);
        Assert.Equal("7b2ac2c61285f203288d9d96458a5cb4b7ca559644fe9dbe08d3a9434e90a4e1", results["behavior:card:01009:attach-enemy"].Digest);
        Assert.Equal("492d69e011f08837cacd394ba86dedb39d60b1b6410b6facb1acfef15da82b4f", results["behavior:rr:attach-to:published-result"].Digest);
        Assert.Equal("77fdb857bbc92d6c0bf0fdf1ce558bf603c0999216855dcedbef6135f97f28c4", results["behavior:rr:attach-to.1:published-result"].Digest);
        Assert.Equal("287778f488102e048b3306bdcbfc9803d9097015b4d8af2ba5dfebc8d2cdeb7b", results["behavior:rr:attach-to.3:published-result"].Digest);
        Assert.Equal("2e95e26febef4cb52ad4b6deb745464352f202dec7d8feff624dad0fcb4ee383", results["behavior:rr:max-maximum.4:published-result"].Digest);
        Assert.Equal("71d8a0f3cbf397c36ee9b7d1633929014a3375f5e3335ec27a0465e97a20b797", results["behavior:card:01163:attach-minion-with-highest-printed-hit-points"].Digest);
        Assert.Equal("48da2579d435072b777d21f3cd233e1acfb0375fde32872de3f8dcb3d5976dd2", results["behavior:card:01163:if-there-are-no-minions-in-play-condition-met"].Digest);
    }

    [Fact]
    public void CharacteristicBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/characteristics.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(5, results.Count);
        Assert.Equal("9201744cbf9fa2413a012238bc4fc14e9223bf00445dd58197fd072b94fc0f08", results["behavior:card:01039:you-get-1-hit-point"].Digest);
        Assert.Equal("50e0f20e12f23c6ead2941073587ea2aedc35dcce35a4e3d0a702ae31dffea92", results["behavior:rr:attachment.1:published-result"].Digest);
        Assert.Equal("82eea428cb42d290366b1d011d4b064a4c27e3403e7bda3ecd339c95180caf16", results["behavior:card:01039:exhaust-rocket-boots-and-spend-mental-resource"].Digest);
        Assert.Equal("18514ae33bee56fd4a599f8cc46239416161d24bb4e0e0d0e60671523f3cb537", results["behavior:rr:modifiers.6.1:published-result"].Digest);
        Assert.Equal("da3b557e74ce6e8c007e9d1c4d89a1711a4d9a0c0814aab973feacaa8f9c2e17", results["behavior:rr:lasting-effects.4:published-result"].Digest);
    }

    [Fact]
    public void PlayAreaBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/play-areas.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Single(results);
        Assert.Equal("81c8b05b46ba8a3e24f0cdc207e2065745a43cf1c75dcb8fc16ba278902eb0b9", results["behavior:rr:play-area.1:published-result"].Digest);
    }

    [Fact]
    public void MainSchemeBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/main-scheme.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(4, results.Count);
        Assert.Equal("1a6da06a5f6b298105d1209ae59fc8ac173937e35c01cdccf60eddf8ec57c84b", results["behavior:rr:main-scheme-main-scheme-deck.2:published-result"].Digest);
        Assert.Equal("a048e2f6266000905f0dd6910efd709b569bf602fb080884444d1da1325f3f3d", results["behavior:rr:main-scheme-main-scheme-deck.2.1:published-result"].Digest);
        Assert.Equal("428ba08181bb00700cb17725a4e4c6f71115b768962c15cbd89edad60b1372b5", results["behavior:rr:main-scheme-main-scheme-deck.6:published-result"].Digest);
        Assert.Equal("39915f15f8035a3a14b21c8e44bee554395abc1a9153724cdc409fca33b6333c", results["behavior:card:01117b:if-stage-is-completed-players-lose-game-condition-met"].Digest);
    }

    [Fact]
    public void EncounterIconBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/encounter-icons.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(5, results.Count);
        Assert.Equal("3a3a4352ce86280783c1762203a61e800df855b44c4f818d074966aa51774a31", results["behavior:rr:acceleration-icon.1:published-result"].Digest);
        Assert.Equal("7bd49b806554b77fa37f8ee42c2fe31aad07b931db63b645c4dca18c49fc892e", results["behavior:rr:acceleration-icon.2:published-result"].Digest);
        Assert.Equal("cbc55df227514c546e386d320c5dbdd73c0dd879ac955d13a70bb26491b08f89", results["behavior:rr:acceleration-icon.3:published-result"].Digest);
        Assert.Equal("bcab415476e80e7577ffce97b6bc2e5577c4dfff79bca4b19890a02b48c7f89e", results["behavior:rr:crisis-icon.1:published-result"].Digest);
        Assert.Equal("38b252d556c16bd033b61483da4e048fb0906f1cd8f20a417207e9fa945c852b", results["behavior:rr:hazard-icon:published-result"].Digest);
    }

    [Fact]
    public void EncounterRevealBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/encounter-reveal.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(10, results.Count);
        Assert.Equal("4be6fb0591274975d0a8f04a471599abb3986722b69c9adfa0653ec9ed432a31", results["behavior:rr:reveal.5:published-result"].Digest);
        Assert.Equal("b2a90432e4c90fabeb4582bf9a85f02a2e719a8e30f8e6a45c7eab52a97bf47e", results["behavior:rr:treachery.1:published-result"].Digest);
        Assert.Equal("d4905bd9c4b4458d0011514367b8682208a279357d792ade6db989319c9299d2", results["behavior:card:01104:if-no-damage-was-healed-way-card-condition-met"].Digest);
        Assert.Equal("645d2ff6095a2693cf5b2314db9e839c140c4dae159f7c127ece898fe825c124", results["behavior:rr:reveal.8:published-result"].Digest);
        Assert.Equal("4ec03a02ef1993d1f29b17400b78d36615ad9c37b36480ec378097073157f211", results["behavior:card:01106:rhino-attacks-you"].Digest);
        Assert.Equal("b8abd9604a4ca92f10d6a4aac03cdfa2f49dca732ed38c0f18177f20c04e6055", results["behavior:card:01149:each-player-discards-top-3-cards-their-one-player"].Digest);
        Assert.Equal("f637369fc89a9c112fad7a7b654a18e24cee71220a5fe9c0aa85d01a09ef12e9", results["behavior:card:01149:each-player-discards-top-3-cards-their-multiple-players"].Digest);
    }

    [Fact]
    public void CoreIdentityObligationBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/legal-work.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(10, results.Count);
        Assert.Equal("ed4cb07ece6b30debf9db4e5b179baf78e3c922477cafc81b1553d100dd170ff", results["behavior:card:01160:you-may-flip-alter-ego-form-declined"].Digest);
        Assert.Equal("92814433ce0769567563cf64d50642ca9f1d385a191f1ec6b1396ad2fd0fbec5", results["behavior:card:01160:you-may-flip-alter-ego-form-accepted"].Digest);
        Assert.Equal("ecc1f48afe2616783af60886f9d472f3d98f1b935114cbd4af9c3e80465741e2", results["behavior:card:01155:you-may-flip-alter-ego-form-accepted"].Digest);
        Assert.Equal("8386b18205473fea322f145c4fd8aacf5cd9617f32c6fb1129a625f898289556", results["behavior:card:01155:you-may-flip-alter-ego-form-declined"].Digest);
        Assert.Equal("854676b6dae36c7d1c21f42754438710423f10b04d7e1d7c6bf85e06660ca9c9", results["behavior:card:01165:you-may-flip-alter-ego-form-accepted"].Digest);
        Assert.Equal("3fc91ba7594dff38563e8f437289840fc59950226125778cd376d49c3f7261d7", results["behavior:card:01165:you-may-flip-alter-ego-form-declined"].Digest);
        Assert.Equal("940d894388263c6140818d97cb6cdb001a1c6510d5588632daaa4f389ed52164", results["behavior:card:01170:you-may-flip-alter-ego-form-accepted"].Digest);
        Assert.Equal("796d4e99889b61e9dcf46d0001d0962bb9256e7ca79de76a4c7033068fa4edb1", results["behavior:card:01170:you-may-flip-alter-ego-form-declined"].Digest);
        Assert.Equal("666f8daef81e04a3752ebe422d9ea34b59f7c3d59623444d126a18eafdb59512", results["behavior:card:01175:you-may-flip-alter-ego-form-accepted"].Digest);
        Assert.Equal("8892f86481e03e2a7443549fde759f5e8b2bcca67484bf16c008a7527067ad4c", results["behavior:card:01175:you-may-flip-alter-ego-form-declined"].Digest);
    }

    [Fact]
    public void BasicPowerBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/basic-powers.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(5, results.Count);
        Assert.Equal("d4e983ea0aeb2760c99a18460664931ffa25134f67dfd20cdd941265768daf5a", results["behavior:rr:attack-player-ability-type.1:published-result"].Digest);
        Assert.Equal("ef555d42011b0e51d4ce21a333efa3d5f8cb70daacbef557b4ec6efef1c46afe", results["behavior:rr:ally.2:published-result"].Digest);
        Assert.Equal("4ef664c2bd9c307c0616476f6e21846d8d743b815201f29dd9d06f966b447d91", results["behavior:rr:thwart.1:published-result"].Digest);
        Assert.Equal("8d1b19a6645e22cacce52ef411e0785bc54ddcd7966e6d76ddeb60830a381d2a", results["behavior:rr:consequential-damage.1:published-result"].Digest);
        Assert.Equal("33deeef1a39021c11668ee1943808fb80e958dad09b4afd08b26d88d7c35f0f2", results["behavior:rr:recover-recovery:published-result"].Digest);
    }

    [Fact]
    public void BasicPowerRestrictionBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/basic-power-restrictions.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(3, results.Count);
        Assert.Equal("554255f9a193a0b30bd21d7cbce94776ddb1596b791e62a9d5a9660cddfd740e", results["behavior:rr:guard:published-result"].Digest);
        Assert.Equal("58b0bcc418ddad752fb826777c4724733972aa8039a47abb3dbd81e53add78e9", results["behavior:rr:thwart.1.1:published-result"].Digest);
        Assert.Equal("39a593dc6872b3dfe21c31c31c75409b95985d99d68b47bedac0d7835d80a34a", results["behavior:rr:recover-recovery.1:published-result"].Digest);
    }
}

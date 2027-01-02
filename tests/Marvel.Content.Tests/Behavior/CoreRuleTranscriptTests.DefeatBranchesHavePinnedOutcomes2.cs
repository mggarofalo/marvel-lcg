using Marvel.Behavior.Run;
using Marvel.Rules.Events;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Behavior;
public sealed class CoreRuleTranscriptDefeatBranchesHavePinnedOutcomesTests
{
    [Fact]
    [Rule("rr:winning-the-game")]
    [Rule("rr:event")]
    public void DefeatBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/defeat.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(6, results.Count);
        Assert.Equal("c8219ae054ba77ac53882f77bd931b55394909f8bc0124ac6628abd384776d24", results["behavior:rr:minion.2:published-result"].Digest);
        Assert.Equal("604d718df518c67fc6362cd874a9718b323d756d9cebe3fccc746fa3c66a0069", results["behavior:rr:side-scheme.2:published-result"].Digest);
        Assert.Equal("d05383ed9ff9a775ee19115a45f7b9b64f9ce4d0424cf7cd33f8746f1efc2c1d", results["behavior:rr:villain-defeat:published-result"].Digest);
        // rr:winning-the-game: "If the final villain stage is defeated, the players win the game."
        // rr:event: the card goes to its owner's discard pile "after those effects resolve".
        // The final Uppercut (object 30 in this seeded scene) remains resolving at victory.
        var victory = results["behavior:rr:winning-the-game:published-result"];
        Assert.Equal("20afa0e91c95c794aaf06d18a578a70a4f0f9843bc8dd61f5b10adeb249817f5", victory.Digest);
        Assert.Equal(8, victory.Events.Count);
        var uppercutMove = Assert.Single(victory.Events.OfType<CardsMoved>(), move => move.Cards.Any(card => card.Card == 30));
        Assert.Equal("HandsArea", uppercutMove.From.Zone);
        Assert.Equal("RevealingArea", uppercutMove.To.Zone);
        Assert.False(Assert.IsType<AttackBoundary>(victory.Events[^1]).Started);
    }

    [Fact]
    public void WhenDefeatedBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/when-defeated.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(5, results.Count);
        Assert.Equal("0191e66b331bf3099d7dacdb1d440a0849160b058b2acce66a14559663c1e7cc", results["behavior:rr:when-defeated-abilities.2.1:published-result"].Digest);
        Assert.Equal("6a9201c35ce7d2775753cddf0bfbbefbdab396e23bd3e1ebd2199136864a5ca4", results["behavior:rr:damage.step.6:published-result"].Digest);
        Assert.Equal("4d1b181836d661c50c6d01bb6bb5d538a876ad01877103f141bb05a07332d8e8", results["behavior:rr:damage.step.7:published-result"].Digest);
        Assert.Equal("00e9fc85f783013ce66635b64b0160315a489f9d99b4dbf820b187d993d2286c", results["behavior:rr:damage.step.9:published-result"].Digest);
    }

    [Fact]
    public void VillainPhaseBranchesHavePinnedOutcomes()
    {
        var transcripts = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/villain-phase.feature::", StringComparison.Ordinal)).ToList();
        var results = transcripts.GroupBy(result => result.Obligation, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        Assert.Equal(["89bcaa725feda11d81b33ad44361700fbb670e98263d5bb2763be3ef9ab424e7", "be7475baaca3a1c08463fad15829589b6254cbc2731c322bb4781143c8b1e4f1", ], transcripts.Where(result => result.Obligation == "behavior:ruling:2ea7a5960d1275c8:published-clarification").Select(result => result.Digest).Order(StringComparer.Ordinal));
        Assert.Equal(32, results.Count);
        Assert.Equal("532350c92c3a11b8a089f19a3c7fc0d345ceadaf6aaf3fa3809153ab86910eb8", results["behavior:rr:villain-phase:published-result"].Digest);
        Assert.Equal("4c45f67e671f9d41d9e269af44ed7e23fcad4c3acda245e5531e84a11d0e80f0", results["behavior:rr:villain-phase.step.5:published-result"].Digest);
        Assert.Equal("e013390fc8f40e6c010bb9303d49d0b672713251cc242c3dce56daa3f631fd98", results["behavior:rr:attack-enemy-activation:published-result"].Digest);
        Assert.Equal("1cc92c8e77d3ab6b3291903f2cf77156bdf492c1516b83aa0cb0c18f5e049349", results["behavior:rr:boost-boost-icon.1:published-result"].Digest);
        Assert.Equal("556a1468e93b192a7115ba4138b9a99d6e4fd62da5b7f6fe14723a6c26361dbd", results["behavior:rr:boost-boost-icon.4:published-result"].Digest);
        Assert.Equal("1f363329c80c755745d1e76957fe39392b84f55b387e4aa788ca2ba0a30a51ec", results["behavior:rr:scheme-enemy-activation.step.2.b:published-result"].Digest);
        Assert.Equal("04bc4ba17c9a8f26c9f65368984732322e734cd4a6201a78831b32f44896b167", results["behavior:card:01178:if-villain-is-making-undefended-attack-place-condition-not-met"].Digest);
        Assert.Equal("6a021c57d58900b2ab8798ef6ac85d3c9e93426d053871b24e59a008117f07e5", results["behavior:rr:defend-defense.2:published-result"].Digest);
        Assert.Equal("2381ef9e687b91c602eb1fc5ccf908ae28fdf2fda4526cbaa5b483f6775fdba3", results["behavior:rr:attack-enemy-activation.2.2:published-result"].Digest);
        Assert.Equal("1d55d5b0b29e34e5f1ed92dd09a9a64a9835dae25aa58a27a5923f074656edb1", results["behavior:rr:attack-enemy-activation.1.2:published-result"].Digest);
        Assert.Equal("6597709df5d60ae61282b0219c1720471d07b0f855eb39a020f3d2482cfe94d2", results["behavior:rr:defend-defense.5.2:published-result"].Digest);
        Assert.Equal("148cd9ae86d6b5820c20e47987d7a691d40907fcb8ca1856a6965323f119ef53", results["behavior:card:01001a:when-villain-initiates-attack-against-you-draw"].Digest);
        Assert.Equal("3b298182d31c8323000171d5aed18ec1584bd2a2203ab551fb0a3b0b8b642360", results["behavior:card:01099:when-rhino-attacks-attack-gains-overkill"].Digest);
        Assert.Equal("1836feb8c212263a399792b816a5d366dfff96083a209d5460615f92490fd94f", results["behavior:rr:defend-defense.3:published-result"].Digest);
        Assert.Equal("8269a9ec190174ec33ae45570e820ebea8a4112f48c5ab290ba825629ba477bd", results["behavior:rr:attack-enemy-activation.3.2:published-result"].Digest);
        Assert.Equal("cacbfc5088185aae4712123b91432e880ad4ddf7c79ad51c770b59c10e2dadae", results["behavior:rr:boost-boost-icon.3:published-result"].Digest);
        Assert.Equal("e552af99dc23c1610c96896cb6bf6a52cd4298d85be2494fb79c4cbedbf07fa9", results["behavior:rr:activation.2:minion-attacks-hero"].Digest);
        Assert.Equal("0373b1e76ce7db46108a78ce882b45ba4cc73c2478ea8f4ebcf5b265c5505050", results["behavior:rr:activation.2:minion-schemes-against-alter-ego"].Digest);
        Assert.Equal("ea5699d1c0f84398930cd68e889800321b5126d5c7f2dc71a9f75e1e25079382", results["behavior:card:01003:when-you-would-take-any-amount-damage"].Digest);
        Assert.Equal("8316f6dbc86784af83ec0ffd937f745b191168fa38ca0c023175f5aa68e53cd3", results["behavior:card:01082:after-your-hero-defends-discard-indomitable-ready"].Digest);
        Assert.Equal("1e97b463e6f6744be823214b05ceb2ca847337ebac8b846875ca2e8a3827aee5", results["behavior:card:01077:after-your-hero-defends-against-enemy-attack"].Digest);
        Assert.Equal("87aacb4183534c4620cac3a4302a3fb5393ac37cd7d6db6b0b34b570cbcddc24", results["behavior:card:01004:when-treachery-card-is-revealed-from-encounter"].Digest);
    }

    [Fact]
    public void StatusCardBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/status-cards.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(10, results.Count);
        Assert.Equal("c5e2e9664bd79247fd5352b80d2d2aed26b1012e7a6f5b71fcadf4267ca33d88", results["behavior:rr:stun-stunned.5:published-result"].Digest);
        Assert.Equal("a13ad4e10b06d5af59cc667968f2c0d9ee84450ced9b63cd9a40c5ece8fab532", results["behavior:rr:confuse-confused.5:published-result"].Digest);
        Assert.Equal("ecac230683b1d3b37d7bacf8cc80764791cc410efca44e4b90179bb70bf0c916", results["behavior:rr:stun-stunned.2:published-result"].Digest);
        Assert.Equal("d175cd48890d3efda25cfe974c9b73d42e70d5efa24f491e8f6030112ffedb07", results["behavior:rr:confuse-confused.2:published-result"].Digest);
        Assert.Equal("c92040b4e37314885b0e0bac825618ba4471ddf0f07488e687ccb2769ab35699", results["behavior:rr:confuse-confused.6:published-result"].Digest);
        Assert.Equal("0100c6ac3a29648c7638d6f76c066cdd107f723170f48f45bbf955239c1297cf", results["behavior:rr:stun-stunned.6:published-result"].Digest);
        Assert.Equal("ecac230683b1d3b37d7bacf8cc80764791cc410efca44e4b90179bb70bf0c916", results["behavior:rr:status-cards.1:published-result"].Digest);
        Assert.Equal("627bb43e9acb8596e437f6d0e12e107cf032572a13cdf8e30161978922f763cb", results["behavior:rr:tough.2:published-result"].Digest);
        Assert.Equal("5b5aed0444917d48c9dd5b0a56f778cf99cdab87e0c1b3d853eae27c78e41c84", results["behavior:rr:toughness:published-result"].Digest);
    }

    [Fact]
    public void SetupBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/setup.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(9, results.Count);
        Assert.Equal("d7acb93ea34f11077d5eb7430289f486e0761b0fd5fbe1aea85fe7a058343119", results["behavior:rr:appendix-ii-setup.step.1:published-result"].Digest);
        Assert.Equal("1a42d1f0429fe362b855c6dbc29f2a0fae6ae20440728f6d2aa35ef423302955", results["behavior:rr:modes-of-play.2:published-result"].Digest);
        Assert.Equal("93f14fce0c37816cf0b94d3437a7b2c79a8030032deab1f6c2851672db31af0c", results["behavior:rr:modular-encounter-set.1:published-result"].Digest);
        Assert.Equal("793a5357b8f72142744bd13a5741e8eecf44a19524ceeb7c856cc07ce5cdf09b", results["behavior:rr:appendix-ii-setup.step.15:published-result"].Digest);
        Assert.Equal("a0b8c1766eaffbf6cfa6e7cb4830bcef9a3ce95d1e9d3a7c6cef47511b2b28ea", results["behavior:card:01040b:search-your-deck-for-black-panther-upgrade"].Digest);
        Assert.Equal("0dc63747f404f7f2f40e2bfb789fba485d6fa89c685bc8832655f858dc4e20f8", results["behavior:card:01116a:search-encounter-deck-for-defense-network-side"].Digest);
        Assert.Equal("f8be6d5c843b7536d55fd93ebd304527323aa8b59cad36ae8a8d20c1bfbda6ec", results["behavior:card:01137a:put-ultron-drones-environment-into-play"].Digest);
        // Expert setup reveals The Immortal Klaw through Klaw II's ability.
        Assert.Equal("37737c0ab9465add47dc1c059ad5116d8a0694ee4c9fcc326580262385f8aa68", results["behavior:card:01116a:klaw-ii-and-klaw-iii-instead-for"].Digest);
        Assert.Equal("40bfe033876853265cbe96a225cf5c7608bde7e57edc19dc1737128a559b9245", results["behavior:card:01137a:ultron-ii-and-ultron-iii-instead-for"].Digest);
    }

    [Fact]
    public void DiscardBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/discard.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(3, results.Count);
        Assert.Equal("a5f53840581ec557f0bb0ac006fcc92fa5bfa11f5c372e3b2ef7ebd48386f62a", results["behavior:rr:discard.1:published-result"].Digest);
        Assert.Equal("56269e84c83c43c7e36d203be937744ab66085ef6aba373b54c13127eecd9292", results["behavior:rr:discard.2:published-result"].Digest);
        Assert.Equal("0199538682c14896a51bf41c7f0a1a75a40b86164c48ca0bad7c5982c82d03eb", results["behavior:rr:discard.4:published-result"].Digest);
    }

    [Fact]
    public void FormChangeBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/form-change.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(8, results.Count);
        Assert.Equal("efbd737f33bec6e20f205f375ceb887fa5f260e079304d6f3894cd914fde5d9b", results["behavior:rr:form-change-form.1:flip-identity"].Digest);
        Assert.Equal("378ca57470cb481d1be5c91fe5d6cf787d6675830a0e10de88cbbfef23a8a1c0", results["behavior:rr:form-change-form.1:voluntary-window-and-limit"].Digest);
        Assert.Equal("c93d5cf68ed33a895fec3811c3bd3955db95b91f381490f8ce33200aee9f1cdc", results["behavior:rr:form-change-form.3:published-result"].Digest);
        Assert.Equal("cde1170093b041ca97ec3a7d3f8af9a464f2a378ead6b44d50ea2071f998d7c0", results["behavior:card:01025:then-draw-up-your-printed-hand-size-intermediate"].Digest);
        Assert.Equal("010ef296d2db607c55c19130b44fa5db086f8b9c02f11da26fed6820d1ed6531", results["behavior:card:01025:then-draw-up-your-printed-hand-size-minimum"].Digest);
        Assert.Equal("e9866da6e838f01fd98e723a40190b791d7901db2c17ea3d178dba432fe48d3a", results["behavior:rr:form-change-form.4:published-result"].Digest);
        Assert.Equal("186abfaea1bb05df5ab9b1b07f02e6498bc92cf4f5fef1f72a7aed74349cfb28", results["behavior:rr:form-change-form.5:published-result"].Digest);
        Assert.Equal("56ff8707b6506ebddccb497721de7c83644c51e94b32a27827bbe2b6087f82ad", results["behavior:rr:form-change-form.7:published-result"].Digest);
    }

    [Fact]
    public void PlayerEliminationBranchesHavePinnedOutcomes()
    {
        // Step 4 discards owned hand/deck cards before step 5 removes the area;
        // rr:discard.4 takes deck cards top first. Pins include that RemovedArea
        // order; the audited old/new states differ only in those card indices.
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/player-elimination.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(5, results.Count);
        Assert.Equal("cce47de7118f1c7b9dc0fe161831a4cc4eba4032cbf28afe4aa95df8a2b220fc", results["behavior:rr:player-elimination:published-result"].Digest);
        Assert.Equal("2b5205cef13cfd858d2330fcddbe206828a829051148499a9ffd07f448f4c4a5", results["behavior:rr:player-elimination.3:published-result"].Digest);
        Assert.Equal("5f51db9ac15dfa3889c90e7f9b8dc7c9c610d64e3588d0e5ed427adcf79a4bad", results["behavior:rr:player-elimination.5:published-result"].Digest);
        Assert.Equal("5f9472ccf900985c7e8d71cce9105ea92d4265650c755d3193177d91e99da816", results["behavior:rr:player-elimination.4:published-result"].Digest);
    }

    [Fact]
    public void SimultaneousResolutionHasAPinnedOutcome()
    {
        var result = Assert.Single(CoreTranscriptCorpus.All, result => result.Scenario.StartsWith("specs/behavior/core/simultaneous-resolution.feature::", StringComparison.Ordinal));
        Assert.Equal("behavior:rr:simultaneous-resolution:published-result", result.Obligation);
        Assert.Equal("ab759841b3f05f88599511757fc45c4590512b393fea3448b3ed4da1b3cda8d6", result.Digest);
    }

    [Fact]
    public void EndOfPlayerPhaseBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/end-of-player-phase.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(5, results.Count);
        Assert.Equal("8302bfb29ec64226419142ec8c8c6ee8347fb5fcca1d94984a18cc22f80df79c", results["behavior:rr:end-of-player-phase.step.1:optional-at-or-below"].Digest);
        Assert.Equal("df4e190f70e9639a72270c1dae9f65a7f1c6f3d7f7e4d974f20c4c45d2e87c65", results["behavior:rr:end-of-player-phase.step.1:mandatory-above-limit"].Digest);
        Assert.Equal("014dfa803249f46b881421c81402acf1f42303bc764cab74717d731b4748177f", results["behavior:rr:end-of-player-phase.step.2:below-limit"].Digest);
        Assert.Equal("014dfa803249f46b881421c81402acf1f42303bc764cab74717d731b4748177f", results["behavior:rr:end-of-player-phase.step.2:at-limit"].Digest);
        Assert.Equal("7da99c2e9088c28df7663a124c278628f36df6e5b0d8e060877caf1e8eead84a", results["behavior:rr:end-of-player-phase.step.3:ready-all-in-play"].Digest);
    }

    [Fact]
    public void PlayerPhaseTurnOrderHasPinnedOutcome()
    {
        TranscriptResult result = Assert.Single(CoreTranscriptCorpus.All, result => result.Scenario.StartsWith("specs/behavior/core/player-phase.feature::", StringComparison.Ordinal));
        Assert.Equal("behavior:rr:player-phase:published-result", result.Obligation);
        Assert.Equal("6e9ec668988cfa1853fe82a3e7dafc38810e31df4153a4eaee138598f3c513be", result.Digest);
    }
}

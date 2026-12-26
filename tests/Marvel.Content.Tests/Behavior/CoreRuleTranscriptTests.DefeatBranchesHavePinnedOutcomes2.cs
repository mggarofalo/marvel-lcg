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
        Assert.Equal("aae2c061bd9786f78061e8f22afef1e08393ab1ef3aa8ddf3629c61e24ffbb0c", results["behavior:rr:minion.2:published-result"].Digest);
        Assert.Equal("42fbc14369ea4399e34e7b549c7904ad3bd8954098111f61018a14caa8dc943c", results["behavior:rr:side-scheme.2:published-result"].Digest);
        Assert.Equal("e70165514eed55f6fd00876f8b2d7a6db9c87870b60afa444910f181093ff936", results["behavior:rr:villain-defeat:published-result"].Digest);
        // rr:winning-the-game: "If the final villain stage is defeated, the players win the game."
        // rr:event: the card goes to its owner's discard pile "after those effects resolve".
        // The final Uppercut (object 30 in this seeded scene) remains resolving at victory.
        var victory = results["behavior:rr:winning-the-game:published-result"];
        Assert.Equal("0cef1c04f7ab9fea2ceedb669bf107e072735bb951e1a649b6747f245417f834", victory.Digest);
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
        Assert.Equal("ea39fe0ef9bc4f9d151873194bd93f5efc68bf016dbc7bbb26919b59e5256835", results["behavior:rr:when-defeated-abilities.2.1:published-result"].Digest);
        Assert.Equal("8ccb12a2ad8f816a3b5671991dc4b06c7a0c7a9b2cc49ad8459d3f56c1cca21c", results["behavior:rr:damage.step.6:published-result"].Digest);
        Assert.Equal("b948e07fd8b6bede873719e90a203ef01b661ca754be0ce43d61b1d0e3bc5630", results["behavior:rr:damage.step.7:published-result"].Digest);
        Assert.Equal("f1dea9861dcd2a7ecdc9b2f61b8a30d5927131db02b4c85fa52f217938a82c5a", results["behavior:rr:damage.step.9:published-result"].Digest);
    }

    [Fact]
    public void VillainPhaseBranchesHavePinnedOutcomes()
    {
        var transcripts = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/villain-phase.feature::", StringComparison.Ordinal)).ToList();
        var results = transcripts.GroupBy(result => result.Obligation, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        Assert.Equal(["047a1c3e7833451d236d0f4380389a2f1e4482c6f68cc5d5c3e6c9cc1ad7c158", "fe90cc8f35ec46a27c4b66a7f1b1c004824b0bff1ed534b3ff58c01301d3eff5", ], transcripts.Where(result => result.Obligation == "behavior:ruling:2ea7a5960d1275c8:published-clarification").Select(result => result.Digest).Order(StringComparer.Ordinal));
        Assert.Equal(32, results.Count);
        Assert.Equal("2b4fe14090d646b40e4d2d27d48640c773709efc8251ebe760fadeee3ffe3b38", results["behavior:rr:villain-phase:published-result"].Digest);
        Assert.Equal("7cdc4d8153f4f9031599d4fd192104426f95db2aa9efe3b29060d81221faa2ff", results["behavior:rr:villain-phase.step.5:published-result"].Digest);
        Assert.Equal("ae2dc136cd1ecbc0864719c0dec6cf6ffa7ce09c6bfed8af5784074773ff7562", results["behavior:rr:attack-enemy-activation:published-result"].Digest);
        Assert.Equal("bc035228f0138329ba472565d9cbc4030f056e4197e6986529aab566fb7527ce", results["behavior:rr:boost-boost-icon.1:published-result"].Digest);
        Assert.Equal("97bd65ac7a5e42c33f977af800111ea0172993e623294f54068e6ba593bd776f", results["behavior:rr:boost-boost-icon.4:published-result"].Digest);
        Assert.Equal("1d5c84ac0f53ed79b81413b2bdfb6fe0b3afe9c9f5aa149c082a97a9264703cb", results["behavior:rr:scheme-enemy-activation.step.2.b:published-result"].Digest);
        Assert.Equal("e202e8d2d7f91ca91e1e7f61604a30ee98771ac5a80c7fc242ed695c3beb1c33", results["behavior:card:01178:if-villain-is-making-undefended-attack-place-condition-not-met"].Digest);
        Assert.Equal("ffe1123df9b66079c6d4197687e8c5191fa108f835303bb42ca7c48f2e940782", results["behavior:rr:defend-defense.2:published-result"].Digest);
        Assert.Equal("02fa027c5b3438326fccc06026e87c8e90a2401d7a6a66295c207e64d1a4016b", results["behavior:rr:attack-enemy-activation.2.2:published-result"].Digest);
        Assert.Equal("13fc22b62924a3821300b566430add55bc2ccc2090146486ba90b510dbc5188b", results["behavior:rr:attack-enemy-activation.1.2:published-result"].Digest);
        Assert.Equal("fa84e61a90bb73bdac6370cd359e85e43062cde82e822adfb0f455f34bb1752c", results["behavior:rr:defend-defense.5.2:published-result"].Digest);
        Assert.Equal("91ac3e3d56d46b2b1351319094d81bc61f9b916a592cde38e1a0bb2b393547ca", results["behavior:card:01001a:when-villain-initiates-attack-against-you-draw"].Digest);
        Assert.Equal("4bdc4a062631083dbf4549bc10307c91ff9a7024bfa37ae4d255f4799a18bae0", results["behavior:card:01099:when-rhino-attacks-attack-gains-overkill"].Digest);
        Assert.Equal("089d6662d13f16b5627e6133c4410e20d7f9fed93d95470d65b1a627f5b5def3", results["behavior:rr:defend-defense.3:published-result"].Digest);
        Assert.Equal("d728dd7111dcf310c39aa1da14eb517b578bcefb630ce5c8892587ff0ef085b1", results["behavior:rr:attack-enemy-activation.3.2:published-result"].Digest);
        Assert.Equal("f553a357f64741ed10d77aca1d543752685c13df358758f96f166da4040507ab", results["behavior:rr:boost-boost-icon.3:published-result"].Digest);
        Assert.Equal("f28bfe5f0f2cc0d232b5b87f555a6c35b2bc3901a2e23664ed794fc435a30879", results["behavior:rr:activation.2:minion-attacks-hero"].Digest);
        Assert.Equal("0c230269acfcbf58dc3e7301854ced8f4c6d726ee581c6e962d80cff060863c2", results["behavior:rr:activation.2:minion-schemes-against-alter-ego"].Digest);
        Assert.Equal("3293b8a5d2040a0d4763e2aed6cfd0dd7552e9ce8f617a08007924990f32676f", results["behavior:card:01003:when-you-would-take-any-amount-damage"].Digest);
        Assert.Equal("1ea61213ff0be626836a450de366b8d954c5ff50c98350e56109700628f0dff5", results["behavior:card:01082:after-your-hero-defends-discard-indomitable-ready"].Digest);
        Assert.Equal("c0ee79a13ed67b25d859973fabf29285868638952eca28a9e74e5b029b4452e9", results["behavior:card:01077:after-your-hero-defends-against-enemy-attack"].Digest);
        Assert.Equal("b3ad66fe590118eb0bd3777605bfc707a4481ebec52f6e42816bf6c095a11ec0", results["behavior:card:01004:when-treachery-card-is-revealed-from-encounter"].Digest);
    }

    [Fact]
    public void StatusCardBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/status-cards.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(10, results.Count);
        Assert.Equal("8fc1b593cf9db3513210881790fe7899e6e5b4df8ce1cabe3a5e157533d20f7b", results["behavior:rr:stun-stunned.5:published-result"].Digest);
        Assert.Equal("8a1f04c37a8093abc438dd3efc4832071feda99d5e64a7d9ac9e67ad1e880931", results["behavior:rr:confuse-confused.5:published-result"].Digest);
        Assert.Equal("493263bb1addb85a780607e607441f80472871a83e299aa6b3ef2b4414a71570", results["behavior:rr:stun-stunned.2:published-result"].Digest);
        Assert.Equal("7184fd0c4222ce8adfe2b03a9a61cbed043857c54f25deade7a1ee7b10f91ccc", results["behavior:rr:confuse-confused.2:published-result"].Digest);
        Assert.Equal("9a1ddfd548036e92ac72848e0ca3899a92dd5ba73245a64dcf3cdfcc677501d8", results["behavior:rr:confuse-confused.6:published-result"].Digest);
        Assert.Equal("e8d59523645837fe0e0683a6f94849435689a49d4df37063c211eb169acbf1e4", results["behavior:rr:stun-stunned.6:published-result"].Digest);
        Assert.Equal("493263bb1addb85a780607e607441f80472871a83e299aa6b3ef2b4414a71570", results["behavior:rr:status-cards.1:published-result"].Digest);
        Assert.Equal("b69981986a2a54397ff767dad67ede8598ce98f627d5c5b729a416bea7a92550", results["behavior:rr:tough.2:published-result"].Digest);
        Assert.Equal("11befa9d9e42ff346112f772e481f59f16314691b6482e5864a6b16575bfec01", results["behavior:rr:toughness:published-result"].Digest);
    }

    [Fact]
    public void SetupBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/setup.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(9, results.Count);
        Assert.Equal("c36e6100e26278af852df91f01e649bbd7b5984bd51421108f874cb9190daf1e", results["behavior:rr:appendix-ii-setup.step.1:published-result"].Digest);
        Assert.Equal("4755dc663a177634aa6d99be29bfbf7c5c67af1f72ace09b9e4d94f40bdc8631", results["behavior:rr:modes-of-play.2:published-result"].Digest);
        Assert.Equal("2519c87639bc1d031b2f178d485915bfa0b145bdd8ef8ec611d6984d1d369994", results["behavior:rr:modular-encounter-set.1:published-result"].Digest);
        Assert.Equal("3051dcd26ef78b140e4460d2dd72d8cf0af1345f723639a4315fd072bc051afb", results["behavior:rr:appendix-ii-setup.step.15:published-result"].Digest);
        Assert.Equal("b541bec403051de33705bc19d492ed75fe610212607ac127bfcaadeab15b16ab", results["behavior:card:01040b:search-your-deck-for-black-panther-upgrade"].Digest);
        Assert.Equal("6176373ce0fb59cd9f397f7ee250cf2b67cfdcc3f812febdf103ac069862afda", results["behavior:card:01116a:search-encounter-deck-for-defense-network-side"].Digest);
        Assert.Equal("8ed49a251307ad4c354b176ce61da144ca6f51d03820ae1aa13d34290943a619", results["behavior:card:01137a:put-ultron-drones-environment-into-play"].Digest);
        // Expert setup reveals The Immortal Klaw through Klaw II's ability.
        Assert.Equal("7244d17d5ac5471eaea6aa94d143ae56a4f4374cae4ab9b9158210b4421dde5a", results["behavior:card:01116a:klaw-ii-and-klaw-iii-instead-for"].Digest);
        Assert.Equal("e011ff3c1cfa2f2e413a5ceb1671a89d7061d328e23172e3bdd7ae6eb21dae77", results["behavior:card:01137a:ultron-ii-and-ultron-iii-instead-for"].Digest);
    }

    [Fact]
    public void DiscardBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/discard.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(3, results.Count);
        Assert.Equal("47e86a549a33060aae607a3eac6fc86a2eea52d548ebb78443ed9dcf3e4a593b", results["behavior:rr:discard.1:published-result"].Digest);
        Assert.Equal("b256436070fb4bda4f9ad87087d4e2b890a84ef88910be4abac901e61542e415", results["behavior:rr:discard.2:published-result"].Digest);
        Assert.Equal("2b3727cc7cd8b65b0100b626862218d808706f4eed351f20a66838bab9e609eb", results["behavior:rr:discard.4:published-result"].Digest);
    }

    [Fact]
    public void FormChangeBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/form-change.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(8, results.Count);
        Assert.Equal("bae1bb055266d7880e2854e2ed90af8dda55ae41d12ddc1d1786813f43d5370e", results["behavior:rr:form-change-form.1:flip-identity"].Digest);
        Assert.Equal("dbbeeda54e0fe15dc28a4dc0392da80890b7eb872d48161a40a5476114310d09", results["behavior:rr:form-change-form.1:voluntary-window-and-limit"].Digest);
        Assert.Equal("86f3a2b1ef9c2316f4eec1c500d178ad15c1f8c4469fd6d6f37795889f54d768", results["behavior:rr:form-change-form.3:published-result"].Digest);
        Assert.Equal("7c3d822c59d051791badf0caa884013efd11f6db9267ea854a2c6d7835b3d696", results["behavior:card:01025:then-draw-up-your-printed-hand-size-intermediate"].Digest);
        Assert.Equal("434cb3ae0cb97e58946e1dcd8b80792212ecf05a374fe7d87cfa2334b12e90dd", results["behavior:card:01025:then-draw-up-your-printed-hand-size-minimum"].Digest);
        Assert.Equal("687bccc57e5aa4426fcd9401cb955bac3176d09f0ce8a204ed7901263c85092d", results["behavior:rr:form-change-form.4:published-result"].Digest);
        Assert.Equal("0739bc9c745815de2ac7c4db197728c4d148855394c723e514374875aae8fc45", results["behavior:rr:form-change-form.5:published-result"].Digest);
        Assert.Equal("1fea3db26d0d91fc26a5c46bed6969d4cfd86ead9abfcdc529f5def923a67aea", results["behavior:rr:form-change-form.7:published-result"].Digest);
    }

    [Fact]
    public void PlayerEliminationBranchesHavePinnedOutcomes()
    {
        // Step 4 discards owned hand/deck cards before step 5 removes the area;
        // rr:discard.4 takes deck cards top first. Pins include that RemovedArea
        // order; the audited old/new states differ only in those card indices.
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/player-elimination.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(5, results.Count);
        Assert.Equal("2893484211e941314393dc04d8becf0044299a9cd5bbf5741b03f51442a39eb3", results["behavior:rr:player-elimination:published-result"].Digest);
        Assert.Equal("e4eccd5fbadf8ff2bbd10cb0057bfc383fa5ba34618ffb56b756b2a3629e4c52", results["behavior:rr:player-elimination.3:published-result"].Digest);
        Assert.Equal("4c98f3aa197d3a287805e118a86676cf630a1e7e7ba93f407c48c09802d5f200", results["behavior:rr:player-elimination.5:published-result"].Digest);
        Assert.Equal("d93c1994ed068dd72aa86d751a097d60dbb8c4c990d6a5d2a77d829b6be3c8c6", results["behavior:rr:player-elimination.4:published-result"].Digest);
    }

    [Fact]
    public void SimultaneousResolutionHasAPinnedOutcome()
    {
        var result = Assert.Single(CoreTranscriptCorpus.All, result => result.Scenario.StartsWith("specs/behavior/core/simultaneous-resolution.feature::", StringComparison.Ordinal));
        Assert.Equal("behavior:rr:simultaneous-resolution:published-result", result.Obligation);
        Assert.Equal("21b1770568661d7da06129a8a10328c1b13f813bcc86a97d4d9dea5fad752fc3", result.Digest);
    }

    [Fact]
    public void EndOfPlayerPhaseBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/end-of-player-phase.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(5, results.Count);
        Assert.Equal("c21e4f65ae638ed098fee4b588895eb5175733518d40494dfc0aa75033bae7a8", results["behavior:rr:end-of-player-phase.step.1:optional-at-or-below"].Digest);
        Assert.Equal("9447b2cd1bd9c4a38751a830f63b5ec8b400d06896f90ec8e03d1028203cd87a", results["behavior:rr:end-of-player-phase.step.1:mandatory-above-limit"].Digest);
        Assert.Equal("c7e3d910f171afd7b76f13bccbdbb6fd26918a01f2655f2c31cf534084ae0e24", results["behavior:rr:end-of-player-phase.step.2:below-limit"].Digest);
        Assert.Equal("c7e3d910f171afd7b76f13bccbdbb6fd26918a01f2655f2c31cf534084ae0e24", results["behavior:rr:end-of-player-phase.step.2:at-limit"].Digest);
        Assert.Equal("9457ed91fffd751192b90da263b261cf7d55552b03c76cbdb54cf9bde99dd906", results["behavior:rr:end-of-player-phase.step.3:ready-all-in-play"].Digest);
    }

    [Fact]
    public void PlayerPhaseTurnOrderHasPinnedOutcome()
    {
        TranscriptResult result = Assert.Single(CoreTranscriptCorpus.All, result => result.Scenario.StartsWith("specs/behavior/core/player-phase.feature::", StringComparison.Ordinal));
        Assert.Equal("behavior:rr:player-phase:published-result", result.Obligation);
        Assert.Equal("1032955ec27fab489456ab74293c86706f6263a31affe9de02974d0c7641af4e", result.Digest);
    }
}

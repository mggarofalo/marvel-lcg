using System.Text.Json;
using Marvel.Behavior.Run;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Behavior;
public sealed class CoreCardFaceTranscriptEveryCanonicalCoreFaceTests
{
    [Fact]
    public void EveryCanonicalCoreFaceHasAnExecutablePrintedFactTranscript()
    {
        using var cards = JsonDocument.Parse(File.ReadAllBytes(RepositoryPaths.Dataset("cards", "cards.json")));
        string[] expected = [..cards.RootElement.GetProperty("cards").EnumerateArray().Where(card => card.GetProperty("pack").GetString() == "core").Select(card => $"behavior:card:{card.GetProperty("card_id").GetString()}:printed-name").Order(StringComparer.Ordinal), ];
        var results = CoreTranscriptCorpus.All.Where(result => result.Scenario.StartsWith("specs/behavior/core/card-faces.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(209, results.Count);
        Assert.Equal(expected, results.Keys.Order(StringComparer.Ordinal));
        Assert.Equal("20cf66048dbc493f2906404b10662a039f04fe98b8064af015b7a1b43fd9b645", results["behavior:card:01001a:printed-name"].Digest);
        Assert.Equal("4e2230c2d5178c487770a2d5c5892bb17bf591ccb4f2284f4a8756778d2098f4", results["behavior:card:01149:printed-name"].Digest);
    }

    [Fact]
    public void IdentityCardAbilityBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/identity-card-abilities.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(5, results.Count);
        Assert.Equal("6ae9a5ceb64d3231ca469461fddb3cb95521e87527aa6c7f1823d72fd297532b", results["behavior:card:01001b:generate-mental-resource"].Digest);
        Assert.Equal("315268673a6638166ea9410687f135757cf6b6af8b778b1e4011e6758b216de9", results["behavior:card:01010b:choose-player-draw-1-card"].Digest);
        Assert.Equal("f8b119368ff0b4b271e1a0f7164e95e5781f76fc85564c9c9f35ed652919097d", results["behavior:card:01029a:you-get-1-hand-size-for-each-zero"].Digest);
        Assert.Equal("d260b9b9e96d1fe0eb860dd0ad4086657dd9549b656adaccff8ae4bdc89f0ff8", results["behavior:card:01029b:look-at-top-3-cards-your-deck"].Digest);
    }

    [Fact]
    public void PlayerCardAbilityBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/player-card-abilities.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(70, results.Count);
        Assert.Equal("422545e4c8452496ab5e1adcaa1fd5d5180c8c4d26f5f6f593ff54b4a5d4fc8f", results["behavior:card:01058:after-daredevil-thwarts-deal-1-damage-enemy"].Digest);
        Assert.Equal("3654cf7c318d6291d15a7a35a2d574981caf3ceb98bbde310c382cd52b601949", results["behavior:card:01073:increase-your-ally-limit-by-1-limit-reached"].Digest);
        // Engine choice: the revealing area registers the treachery's zero threat
        // pool, which digest v2 retains after the cancelled card is discarded.
        Assert.Equal("7fd5d53f79259e7c8760d62dd623c431c9c5fa8f6925ee8db0687697194e8aad", results["behavior:card:01075:when-card-is-revealed-from-encounter-deck"].Digest);
        Assert.Equal("5e7f6d0067fa08553207c76faa40840b856f6f40b7103b0ea5653bc2125c57a2", results["behavior:card:01078:when-treachery-card-is-revealed-from-encounter"].Digest);
        Assert.Equal("512c074126c493efa9cd9abf0cfe320bcd30a9133f460e455ec2af481e85ed1a", results["behavior:card:01050:physical-deal-2-damage-enemy"].Digest);
        Assert.Equal("4e630e37f081e2b053db865ba5ab71a7908c404f4f2203906f40731c05fb3919", results["behavior:card:01050:energy-deal-1-damage-each-character"].Digest);
        Assert.Equal("a5b16926288ff8dc30b180a2dd1c6b5353ca01adf1a229ca5870a72890990f7b", results["behavior:card:01050:mental-discard-hulk"].Digest);
        Assert.Equal("159e22420128a98fab1ecaaf69c9744c5184f571fff5bae29d4505a8f06bcf9e", results["behavior:card:01050:wild-all-above"].Digest);
        Assert.Equal("475ebccf7d31a6f411958457a6c647e4fbadc124a521f3b9d9bd95b03298c169", results["behavior:card:01007:attach-minion"].Digest);
        Assert.Equal("140ff4823bfab648b8bf5e5ec6a2a5eb363005073ef02ecff2de732b3ae1b472", results["behavior:card:01042:choose-up-3-different-cards-in-your-minimum"].Digest);
        Assert.Equal("522b9e5faa70e0d80ad8047f4341ba6eca845ba863cdff263f8d532bcbbf62cc", results["behavior:card:01042:choose-up-3-different-cards-in-your-intermediate"].Digest);
        Assert.Equal("31feffea89db45fa4bca5edd81e730227e3ac8025344136f60b66b58bd1cfea1", results["behavior:card:01042:choose-up-3-different-cards-in-your-maximum"].Digest);
        Assert.Equal("e88a93e0503db134b6386d15104d95b1a99eaaaf3633d2be636c6fa26738c746", results["behavior:card:01018:max-1-per-player"].Digest);
        Assert.Equal("f06db3c557cba1768b918d6a69c01b7f5234fc0d5f064384cfce2c48105a0cb9", results["behavior:card:01055:double-number-resources-card-generates-while-paying"].Digest);
        Assert.Equal("60e7a567cf904007fc32eb92d8d078bfbe94b37e80e6a791513ba1a586283528", results["behavior:card:01060:remove-3-threat-from-scheme-4-threat-condition-not-met"].Digest);
        Assert.Equal("627c658c661540f034b28b2301aad13fd63d17356b412204418a151cca64aaf1", results["behavior:card:01060:remove-3-threat-from-scheme-4-threat-condition-met"].Digest);
        Assert.Equal("296960dd1cad358ade648f0687ef626f96bb2ed17e07cd7f76f981a2895acf84", results["behavior:card:01062:double-number-resources-card-generates-while-paying"].Digest);
        Assert.Equal("84c860e893fd0e789467fb342ce3e874740bdb51c774d0b2378fa06fa7b0333c", results["behavior:card:01063:max-1-per-player"].Digest);
        Assert.Equal("7d2de01e19d1d2950900b40bdf431560fffc996b91841520dc8fd300514b6301", results["behavior:card:01063:after-you-defeat-minion-exhaust-interrogation-room"].Digest);
        Assert.Equal("4c4a6ca531392c31bc1adccbfd85cd1fdc20b07964f08674da761e5540e1694a", results["behavior:card:01067:after-maria-hill-enters-play-each-player-multiple-players"].Digest);
        Assert.Equal("5e8afb63541b4968e04881801abf0d29bfe0cf6433c611988556a00b7a853dbd", results["behavior:card:01076:toughness"].Digest);
        Assert.Equal("c83396caf50922c7f8bd7671238567e4bd45ebf8637d6f853d8a0d72f0b8e1ae", results["behavior:card:01093:spend-physical-resource-and-discard-card-ready"].Digest);
        Assert.Equal("6f0c1ef86274c6e2ea0ebd9875005699464e6c241c0398e5286685a50e4d9ffd", results["behavior:card:01028:she-hulk-gets-2-atk"].Digest);
        Assert.Equal("a0b96b43d94c4f8f73d8f113fc97494c0d8ae47b36369830f43b184a58e3e553", results["behavior:card:01031:for-each-printed-energy-resource-discarded-way-zero"].Digest);
        Assert.Equal("91b8d587a41de957b6be21a33131410a3eb131e8a7cbefd330b5d7e31b75da9e", results["behavior:card:01031:for-each-printed-energy-resource-discarded-way-one"].Digest);
        Assert.Equal("aa6e8f9900f562917f3016df35b3bf63fc83dd06f68f045ef2ba5b13a62f33af", results["behavior:card:01059:jessica-jones-gets-1-thw-for-each-zero"].Digest);
        Assert.Equal("265abc8f70f95449945e6da5145245ee66085edd4df7b69c2ab9d55109935d34", results["behavior:card:01059:jessica-jones-gets-1-thw-for-each-one"].Digest);
        Assert.Equal("967a00f2b8a248fe3324008f9e4a99b0a1280112b157670f35b58f7687feddd8", results["behavior:card:01059:jessica-jones-gets-1-thw-for-each-multiple"].Digest);
        Assert.Equal("44d0c169fbd5d8f2cf223ffe5321170465c0f73d90d788e77ff40e5690097c2d", results["behavior:card:01065:play-under-any-player-s-control"].Digest);
        Assert.Equal("8447dcc419add451a66ff2ce55b38ab0480efa26d0b6ddcdeb6a68e8f30bc059", results["behavior:card:01065:max-1-per-player"].Digest);
        Assert.Equal("0c0a02dfcd421b5610780e54c1b5b8b315dc311973c4cafc8c682aac073f6642", results["behavior:card:01081:play-under-any-player-s-control"].Digest);
        Assert.Equal("49703f409f2d3da03f42b9c1e7233490066f5c6a5175647d3474d0f0fc43ff2d", results["behavior:card:01081:max-1-per-player"].Digest);
        Assert.Equal("df95919cec576193c2f5007d98a18f7613bb9d40d5ca490f71d4e2648d6f2a3d", results["behavior:card:01002:after-you-play-black-cat-discard-top"].Digest);
        Assert.Equal("a833128ccd532c5f4742eb65966e178dffa4ac64308803766765688695a47ad4", results["behavior:card:01011:after-spider-woman-enters-play-confuse-villain"].Digest);
        Assert.Equal("edb380cd0418411637f0cadd491192866720f75ff24f6d6277a521d86e508096", results["behavior:card:01019a:after-you-change-form-deal-2-damage"].Digest);
        Assert.Equal("10143350bff34c41772fe3e731835d0a89c0d903296c1a9e69fa535c13e50bf3", results["behavior:card:01024:after-you-make-basic-attack-using-your"].Digest);
        Assert.Equal("2766a5410fc809b73162d55fabe72a85b1e4550945c288993ad87bbfbce67096", results["behavior:card:01016:captain-marvel-gets-1-def-2-def-condition-not-met"].Digest);
        Assert.Equal("e08ed01c1c31696065dab9045adf98551a0f9452ba4acc5f7dd5753970d6c35d", results["behavior:card:01016:captain-marvel-gets-1-def-2-def-condition-met"].Digest);
        Assert.Equal("0de1887db821ca232dc0b4c12ee9c894ff74e6e3ec74642043ba2db5dda086ae", results["behavior:card:01032:deal-4-damage-enemy-8-damage-instead-condition-not-met"].Digest);
        Assert.Equal("96636eece2862cbc4d3e149ada28a2ec183ebc5b18fa44e4ccc9c3eafc7b863e", results["behavior:card:01032:deal-4-damage-enemy-8-damage-instead-condition-met"].Digest);
        Assert.Equal("a7323511eeeecd3fbd3db27391c47480e7c01a323e6f478c96c25e1c57b11de3", results["behavior:card:01038:exhaust-powered-gauntlets-deal-1-damage-enemy-condition-not-met"].Digest);
        Assert.Equal("ab4936496149b2ce47b0b7a21cc497015622706a840c2f9167c48355d363bf88", results["behavior:card:01038:exhaust-powered-gauntlets-deal-1-damage-enemy-condition-met"].Digest);
        Assert.Equal("99081611c76a48d56c91fedd6ca7168ca37e924e6d7b64e5588ff89c4002d62a", results["behavior:card:01084:after-entering-play-remove-two-threat"].Digest);
        Assert.Equal("e87223a6429d43be1680cd41078cd7fe0b479e19ca95e4b67d980ec864671a21", results["behavior:card:01084:after-entering-play-deal-four-damage"].Digest);
        Assert.Equal("d4ce58e596c2486ac0855c8e7c2133e1148df6b54fe6a329babbb373e6fc40df", results["behavior:card:01037:exhaust-mark-v-helmet-remove-1-threat-condition-not-met"].Digest);
        Assert.Equal("2e9fdb8c077cba88cd9cf35569ca3b106ea603aaa0dc93abee1275f03b744767", results["behavior:card:01037:exhaust-mark-v-helmet-remove-1-threat-condition-met"].Digest);
        Assert.Equal("82c88bb6f3d6aa65c2ae057ec8e51b10b8f7b61f9d963b5e64fe9653babaab6a", results["behavior:card:01017:when-captain-marvel-would-take-damage-discard"].Digest);
        Assert.Equal("0268088a91615853a19f8fdbc292e970091d0a16ba275ba6661fd656d3f53a4c", results["behavior:card:01008:when-those-are-gone-discard-card"].Digest);
        Assert.Equal("34008043f3b42cc1fe0c056c95c31d35577b1b4b3786cfae3b49df77a4fc5148", results["behavior:card:01083:after-mockingbird-enters-play-stun-enemy"].Digest);
        Assert.Equal("a500c345803519dfdf12143c99d5f6557a2e60e102089634b206b22baa8ddcaa", results["behavior:card:01068:choose-thw-plus-two-until-end-phase"].Digest);
        Assert.Equal("4f39a01b78af65b09a7f7f08e63d1fed66d6e4d062305f4d4850bac86b5a7010", results["behavior:card:01068:choose-atk-plus-two-until-end-phase"].Digest);
        Assert.Equal("196918d41ce9d9dc24b69fd9fb794adda9330b59c3ef19545f48bc1790b026b3", results["behavior:card:01035:exhaust-arc-reactor-ready-iron-man"].Digest);
        Assert.Equal("967b6919fff2260170f400047271a14d0ab5abbfdb94401129b40606cdb84b6d", results["behavior:card:01036:you-get-6-hit-points"].Digest);
        Assert.Equal("3589816974e06c13a594e04e2412b77e8df2e3ee26c7aafd9ca0931f08790a0b", results["behavior:card:01045:exhaust-golden-city-draw-2-cards"].Digest);
        Assert.Equal("b07e1c88f19c8a93be3f49f963bfcce4cb468a8088c83a7da7bdd2cce97b9f0d", results["behavior:card:01069:ready-ally"].Digest);
        Assert.Equal("44549302b82ede295d31db6060a2f21167cb742d3994c7b8b9c439c7c5e164df", results["behavior:card:01086:heal-2-damage-from-any-character"].Digest);
        Assert.Equal("1a4063f282405ddcb977365b54f1c9dbff538bbcdd436218aa8495d40c39ba05", results["behavior:card:01020:return-hellcat-your-hand"].Digest);
        Assert.Equal("639d5540b023bbbb895b2ad26ce07f6601cda26eb842101fac8208a45458732d", results["behavior:card:01091:exhaust-avengers-mansion-choose-player"].Digest);
        Assert.Equal("c6040303795dec5314da877f36d189aaaa6761c3bed7e29af9194ddd7f590f74", results["behavior:card:01015:exhaust-alpha-flight-station-choose-and-discard-condition-met"].Digest);
        Assert.Equal("49d57e5d06b1c635be7e4aadbdbfb8a98470ea3a3fbe79737da472b084204ba0", results["behavior:card:01026:exhaust-superhuman-law-division-and-spend-mental"].Digest);
        Assert.Equal("dd1e4df63fcd18e92f8d78f622491dfc690e908d3894a6b08e68c069d1f423eb", results["behavior:card:01033:exhaust-pepper-potts-generate-resources-top-card"].Digest);
        Assert.Equal("4dccacdfe9f07d2a8168de141aadddcf312ae5a911978c071c7cf68f34460108", results["behavior:card:01006:exhaust-aunt-may-heal-4-damage-from-accepted"].Digest);
        Assert.Equal("5ad4224c15e86d225da0a030610cee1fd86c8ce8ae443c086d1d8259d7ae672f", results["behavior:card:01006:exhaust-aunt-may-heal-4-damage-from-declined"].Digest);
        Assert.Equal("10af27867c408997ecd0627338314cf2305cc29faed85a26435804bd34222117", results["behavior:card:01034:exhaust-stark-tower-choose-player"].Digest);
    }

    [Fact]
    public void RhinoCardAbilityBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/rhino-card-abilities.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(15, results.Count);
        Assert.Equal("0dde2d5181331a224550255d2f6d327422e43bb429f94ae06dc6979be5b94fcb", results["behavior:card:01095:search-encounter-deck-and-discard-pile-for"].Digest);
        Assert.Equal("f462cd61fba0dc808a6b767cfbc144a87ddab1f85b4bf5bc28c309ee715b814b", results["behavior:card:01097b:if-stage-is-completed-players-lose-game-condition-not-met"].Digest);
        Assert.Equal("906cd518e86da1c7068eddbfef2371581b464fa92f180a1b6c128c27df83f70a", results["behavior:card:01098:attach-rhino"].Digest);
        Assert.Equal("650076a3739d367eae74c84c78dd8dff7bfcbb63b15a1afb607240eb5256f2fc", results["behavior:card:01098:then-if-there-is-at-least-5-condition-not-met"].Digest);
        Assert.Equal("093e9eef05826bf81789d2ebaea299e58d0610f67497ba56ccfed530fcdde299", results["behavior:card:01100:attach-rhino"].Digest);
        Assert.Equal("b51961882a7a1f17b3ea14090d2d1ef405c254b72352f2cf2556f835ef488a64", results["behavior:card:01103:deal-1-damage-each-hero"].Digest);
        Assert.Equal("ee27d2f89b33a73c55cc540e8fb60bbe84242e514a689cea32e19fef68a482c2", results["behavior:card:01105:give-rhino-tough-status-card"].Digest);
        Assert.Equal("ff83b12fa82641a3b399b6da8ad67c7f0faa32704fb14a52418ac6201b80de97", results["behavior:card:01105:if-rhino-already-has-tough-status-card-condition-met"].Digest);
        Assert.Equal("198213e73f928a910d84e4e2c991c49077751e54c0b9be26e3b5d10f79cf93f5", results["behavior:card:01106:card-gains-surge"].Digest);
        Assert.Equal("241a5d7894034770b9d75a098017df0bd9dd4971aab3f92949e770dfb2588e3a", results["behavior:card:01106:if-character-is-damaged-by-attack-that-condition-not-met"].Digest);
        Assert.Equal("77a8da4d5321827317b0952b165235ba83316afe5da1f3f029d46aca6c55bc2d", results["behavior:card:01110:when-revealed-take-two-damage"].Digest);
        Assert.Equal("27f7fc123c9c270c6d5f12d1b0b9fabd13f044b08c4691d9bfa67ea333c2fe52", results["behavior:card:01110:when-revealed-place-one-threat"].Digest);
        Assert.Equal("a299eed3afa7d7d5fc46e49a9810edd48d8ee746f4e9dad460d9cf906cf8b983", results["behavior:card:01112:if-you-are-already-confused-card-gains-condition-met"].Digest);
        Assert.Equal("35f47d473f07908aa9658bf48ee804d7c38f34e10c0e545d3af689852b7e8521", results["behavior:card:01111:if-bomb-scare-is-in-play-assign-condition-met"].Digest);
        Assert.Equal("8b21d01e4b3ae0d7da0c969e9eabd136532d0b06f51aad740409cb365407a8db", results["behavior:card:01111:if-bomb-scare-is-not-in-play-condition-met"].Digest);
    }
}

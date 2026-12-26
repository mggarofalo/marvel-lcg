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
        Assert.Equal("93132069bd35f47c5b7d64008d3b90c4fdcd90d1fa69507225e482699c53f6ac", results["behavior:card:01001a:printed-name"].Digest);
        Assert.Equal("b7242c97dee4c14cc53b4ae68c4402830a489603e3db3a6b27e05a87634dba88", results["behavior:card:01149:printed-name"].Digest);
    }

    [Fact]
    public void IdentityCardAbilityBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/identity-card-abilities.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(5, results.Count);
        Assert.Equal("60b5ad3e51e453c380ac71ad3db89ec79210a4f1f579a74644d0d7c9e3e33149", results["behavior:card:01001b:generate-mental-resource"].Digest);
        Assert.Equal("8ef60f1774e64c0925d0783ab2831024db5a1764a3309e289994b8c94f4b9046", results["behavior:card:01010b:choose-player-draw-1-card"].Digest);
        Assert.Equal("b229fe97be7207b2a717e5a2202d8a6befd4577d0cf9fa4d097a45009a187201", results["behavior:card:01029a:you-get-1-hand-size-for-each-zero"].Digest);
        Assert.Equal("d36ca6a3aa7d8d80ca554ae760f476aced9c64f476e01951a46a173fa84a897c", results["behavior:card:01029b:look-at-top-3-cards-your-deck"].Digest);
    }

    [Fact]
    public void PlayerCardAbilityBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/player-card-abilities.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(70, results.Count);
        Assert.Equal("d944024e8684ee0ab561ae7e0abffb75af4033f9e2be1259c4a058f2e546f7a8", results["behavior:card:01058:after-daredevil-thwarts-deal-1-damage-enemy"].Digest);
        Assert.Equal("bc933923d73125598d0874783fe8ac121847abb6f7187f9422ab5fe02239965a", results["behavior:card:01073:increase-your-ally-limit-by-1-limit-reached"].Digest);
        // Engine choice: the revealing area registers the treachery's zero threat
        // pool, which digest v2 retains after the cancelled card is discarded.
        Assert.Equal("bb35bebf13da13d909118a3a45f0d5fdba5c3421b4363a52bc841f08e745f6ad", results["behavior:card:01075:when-card-is-revealed-from-encounter-deck"].Digest);
        Assert.Equal("8d212265565521adfb8919268bd45674014cd025f6ccf51839563f12b303f615", results["behavior:card:01078:when-treachery-card-is-revealed-from-encounter"].Digest);
        Assert.Equal("cdabf3825727ca9275c2dce26ce709b02463846d59d6801ea118c497e66a576c", results["behavior:card:01050:physical-deal-2-damage-enemy"].Digest);
        Assert.Equal("33c2fcadaabb56f9b3caa8b7b2ea91472135ed817fb03f328b765e17372a5ecd", results["behavior:card:01050:energy-deal-1-damage-each-character"].Digest);
        Assert.Equal("5bc4919219f4ec625cf464ac133270eb4672610886780253a96c60f805c29101", results["behavior:card:01050:mental-discard-hulk"].Digest);
        Assert.Equal("c3c1a212c9e578c6d947d9c7af5837a23a417159e7ef2ca571ce1c33c2a6489f", results["behavior:card:01050:wild-all-above"].Digest);
        Assert.Equal("6201f6a2363e368c4c04b94c6da638f1b4e9fc9c4c8bf22d6cca95f448691978", results["behavior:card:01007:attach-minion"].Digest);
        Assert.Equal("31a92a16639dc23c5d38b0a29e955700011dea22a9e122169c67d59127128fec", results["behavior:card:01042:choose-up-3-different-cards-in-your-minimum"].Digest);
        Assert.Equal("d29fb11f968b7e8a1e7ffeb02f74084fe19d723faba357163b9c720fc7bd1907", results["behavior:card:01042:choose-up-3-different-cards-in-your-intermediate"].Digest);
        Assert.Equal("869961e05eb98104c682faf0e075e89ba18e9f17cefb15c56cf6e4ce5ed7f6c9", results["behavior:card:01042:choose-up-3-different-cards-in-your-maximum"].Digest);
        Assert.Equal("defebeb968888442b3e3a1819a57cdb729cdcea14454ab473c0a52bc8a99e618", results["behavior:card:01018:max-1-per-player"].Digest);
        Assert.Equal("c71e52cbefab16881cabe59baeca55f5faa6fd813a30187d6696e41be3f41390", results["behavior:card:01055:double-number-resources-card-generates-while-paying"].Digest);
        Assert.Equal("56a94690229ecdf8e8abd31321435a8cc93aea21c7fbac354003adf44ad47e8b", results["behavior:card:01060:remove-3-threat-from-scheme-4-threat-condition-not-met"].Digest);
        Assert.Equal("265317d78dc2df1fdf6a15c5f103a27ca08690c97dd718aa1ec840207c18e433", results["behavior:card:01060:remove-3-threat-from-scheme-4-threat-condition-met"].Digest);
        Assert.Equal("53c4dcf3c2192c8ac7da488e9d9ffaf71b1ab429adaec347d4058ceefb13e480", results["behavior:card:01062:double-number-resources-card-generates-while-paying"].Digest);
        Assert.Equal("8aa44c1d5ce33d322c5399ab55cf9a8e175c76a2ed3eb397ef83240bfa27b3e4", results["behavior:card:01063:max-1-per-player"].Digest);
        Assert.Equal("1ac65556236e4d56e4e6177da8eaa9bab61a4571654b01dbc4ce24fe463e1619", results["behavior:card:01063:after-you-defeat-minion-exhaust-interrogation-room"].Digest);
        Assert.Equal("b57ea06267e6c4f1d99ce5ca6079e409c230e5ea50fca8afef2c4a1669efde9e", results["behavior:card:01067:after-maria-hill-enters-play-each-player-multiple-players"].Digest);
        Assert.Equal("769f299bc1c304b1db256221c015aa008b033a9bca487321742191f09aadfac2", results["behavior:card:01076:toughness"].Digest);
        Assert.Equal("39ee8578fdeee16a262f79cc9cfdec24067454d6e5011a6e3ff508cdface4f2a", results["behavior:card:01093:spend-physical-resource-and-discard-card-ready"].Digest);
        Assert.Equal("67647b46afc2fb5aa0623881ec943b29bb07d90fd6ca9fba6175dd1b36b36a7e", results["behavior:card:01028:she-hulk-gets-2-atk"].Digest);
        Assert.Equal("cb68c10752100835a73713ea0553e65b1546a5a899273a4e7a65ca831a8c28ad", results["behavior:card:01031:for-each-printed-energy-resource-discarded-way-zero"].Digest);
        Assert.Equal("9182e2cb487503d025a725db04018dc8cc9bd7045edee079b278a3e870d292c1", results["behavior:card:01031:for-each-printed-energy-resource-discarded-way-one"].Digest);
        Assert.Equal("0d3d4829d9debd361038f826c9350f5886380d12b9d32bda71ab06ece20a78b9", results["behavior:card:01059:jessica-jones-gets-1-thw-for-each-zero"].Digest);
        Assert.Equal("1a4befdbc22d21969716b845cb1ffd8c9b61674f4f5e5c70404ad6c57d5bd91f", results["behavior:card:01059:jessica-jones-gets-1-thw-for-each-one"].Digest);
        Assert.Equal("26a60db04ee0e50195507a1350e92505d1596005eadb66f75fa0b6ceb0bb34bf", results["behavior:card:01059:jessica-jones-gets-1-thw-for-each-multiple"].Digest);
        Assert.Equal("b8233dda6f338af3e503af13e27d44eb6703b74cb0685e807ca1919874cca2fe", results["behavior:card:01065:play-under-any-player-s-control"].Digest);
        Assert.Equal("3eaa404671346a756a8e38e13bf679cb869b4101930bc1cb171ce28b3e7a03ba", results["behavior:card:01065:max-1-per-player"].Digest);
        Assert.Equal("f856caaf1d3fb4f69416e5536a184f427e88d810537c6fa1aaabb7aac85d343d", results["behavior:card:01081:play-under-any-player-s-control"].Digest);
        Assert.Equal("8d44fbf441cfbb1868ee635402473e31a70b56aafcc82822f1adaa4397721138", results["behavior:card:01081:max-1-per-player"].Digest);
        Assert.Equal("86f8804af97b872d60bc4f8c520bfce3a39492eae6d689f41fb724c28af9898d", results["behavior:card:01002:after-you-play-black-cat-discard-top"].Digest);
        Assert.Equal("633ca53ed51eb0b193ccf463d21e42bf879d29dd7839642a7722f373da55583d", results["behavior:card:01011:after-spider-woman-enters-play-confuse-villain"].Digest);
        Assert.Equal("c52b81b752ce6140bb4a7aff17865a8cff02eb5913ebc1637be2b6be6ee1725c", results["behavior:card:01019a:after-you-change-form-deal-2-damage"].Digest);
        Assert.Equal("fef45ae0404e6be1dbd9aea7138a837fdafd6ce61ff1e1cc8d21da78e52ca611", results["behavior:card:01024:after-you-make-basic-attack-using-your"].Digest);
        Assert.Equal("a44acac2b88e06f911ae21565dd995b3c51c2d13d5634d861d9e083538e5c0dc", results["behavior:card:01016:captain-marvel-gets-1-def-2-def-condition-not-met"].Digest);
        Assert.Equal("9baa172089e38d2d4e60e754e10e00b45690ee3aaa4b7b0a152bbc64fad9b3d1", results["behavior:card:01016:captain-marvel-gets-1-def-2-def-condition-met"].Digest);
        Assert.Equal("49e88a3a9c11951b6660bd4cc9bcf6e0d6d90a985ac27176cc222ed7efdcd838", results["behavior:card:01032:deal-4-damage-enemy-8-damage-instead-condition-not-met"].Digest);
        Assert.Equal("9ace288651cddef5f4302fba59306b287d245f2c6d8731e8de92cb2174387b4a", results["behavior:card:01032:deal-4-damage-enemy-8-damage-instead-condition-met"].Digest);
        Assert.Equal("bf0ff15634e2468f97dc67a47798f6f4f0982a2d5ce934fc3865a5cb73aea536", results["behavior:card:01038:exhaust-powered-gauntlets-deal-1-damage-enemy-condition-not-met"].Digest);
        Assert.Equal("362ceed63088e6b40a440b4a38dbe6e090e1be16ff62efd3996cb45b71d7941b", results["behavior:card:01038:exhaust-powered-gauntlets-deal-1-damage-enemy-condition-met"].Digest);
        Assert.Equal("902216d619c7c8cb527a426ac828f0141c0f517e35fb72140b62af527ce7d002", results["behavior:card:01084:after-entering-play-remove-two-threat"].Digest);
        Assert.Equal("967394f0ed96ab514da6dd9cc7c37cf7df101817266496714d240fa15bfca163", results["behavior:card:01084:after-entering-play-deal-four-damage"].Digest);
        Assert.Equal("c8335407ad572c3fb63f3fa3de2de3d99ef442f1c874c4993114c4b16e169c7a", results["behavior:card:01037:exhaust-mark-v-helmet-remove-1-threat-condition-not-met"].Digest);
        Assert.Equal("f0f2b66283ed9e83ebfd88a00675049082e8b8dbf97785c411bf6b25654ee505", results["behavior:card:01037:exhaust-mark-v-helmet-remove-1-threat-condition-met"].Digest);
        Assert.Equal("b4a3be895e22f4482fe7d250245151ac54de5bf648dcba243bd182abfff83e31", results["behavior:card:01017:when-captain-marvel-would-take-damage-discard"].Digest);
        Assert.Equal("2c8687a67831d968d950e10f0f354cd220cde6dcc647edc85d247f470d0139ae", results["behavior:card:01008:when-those-are-gone-discard-card"].Digest);
        Assert.Equal("f5915ff9178acb0c3444cb7849336c96b161eedc31cc09af0daa49828928ac80", results["behavior:card:01083:after-mockingbird-enters-play-stun-enemy"].Digest);
        Assert.Equal("e882a5931ec161eedde95cd09714ddcecf454cdfb94c00fdb23016cc9e22b220", results["behavior:card:01068:choose-thw-plus-two-until-end-phase"].Digest);
        Assert.Equal("5351126bf887d31a94533a843bb2ca82bd94bb86072afe0b2c98ca214107b720", results["behavior:card:01068:choose-atk-plus-two-until-end-phase"].Digest);
        Assert.Equal("816465a98dbbcd6083cf1758ffd707dc9dc8094975a7f70807653919424c85f5", results["behavior:card:01035:exhaust-arc-reactor-ready-iron-man"].Digest);
        Assert.Equal("dc797116f32f93056f5978b9886b4ee21876d74b10f07a9129e9e7b95bce8661", results["behavior:card:01036:you-get-6-hit-points"].Digest);
        Assert.Equal("affdae6e8d28272084c3fa4a836fa156bbd78a988b85f04f9a2335eaef364635", results["behavior:card:01045:exhaust-golden-city-draw-2-cards"].Digest);
        Assert.Equal("551e63561690717eee0d49cb61d08d431bd2fd8bd1d6b0d5b9975edb68078e58", results["behavior:card:01069:ready-ally"].Digest);
        Assert.Equal("cbf04dc4ed5340b0357b60ff78f996305004ae041d122d80361924ce0f5a7871", results["behavior:card:01086:heal-2-damage-from-any-character"].Digest);
        Assert.Equal("c11190fe4edad651fc84897c35fdc558b48bdc0a1ea7677b106cc40029655f04", results["behavior:card:01020:return-hellcat-your-hand"].Digest);
        Assert.Equal("ec986e49615733763855f92ba224d2de8bfb927156440dd3fe1ff740f969527c", results["behavior:card:01091:exhaust-avengers-mansion-choose-player"].Digest);
        Assert.Equal("9bf7c29d58ded2b430e1557b9113fa0afc0bcfc8ba748e3aa6624a0b0b0d04a3", results["behavior:card:01015:exhaust-alpha-flight-station-choose-and-discard-condition-met"].Digest);
        Assert.Equal("56367de23e536b8c0e2fddf098c22e4782a0e89af8b43592157aa83d4036a7d0", results["behavior:card:01026:exhaust-superhuman-law-division-and-spend-mental"].Digest);
        Assert.Equal("46379c8f567369ecf72363c150c5ed39505532f96cbcd87e6f1e4c79a29143e9", results["behavior:card:01033:exhaust-pepper-potts-generate-resources-top-card"].Digest);
        Assert.Equal("974c8268d4b6c07fc2f092748a708f583e3d3c33745b2c617cf02f9aca248b16", results["behavior:card:01006:exhaust-aunt-may-heal-4-damage-from-accepted"].Digest);
        Assert.Equal("be36005e5c580c58131b10adfd5232c9fd8e1f99997f8a295260237482df7dae", results["behavior:card:01006:exhaust-aunt-may-heal-4-damage-from-declined"].Digest);
        Assert.Equal("8feb123e27ca2af68ce636bda7acf454f93854a6d358841ddd80f55a34bd1ce9", results["behavior:card:01034:exhaust-stark-tower-choose-player"].Digest);
    }

    [Fact]
    public void RhinoCardAbilityBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/rhino-card-abilities.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(15, results.Count);
        Assert.Equal("053ffb30ae5a59e1b3b09850534e3552245e3b94da1da4648a9830ddeb272168", results["behavior:card:01095:search-encounter-deck-and-discard-pile-for"].Digest);
        Assert.Equal("9650d197a288f9f89e998c5af1401ac097a0c275764e83440fb1fae96ea05b4a", results["behavior:card:01097b:if-stage-is-completed-players-lose-game-condition-not-met"].Digest);
        Assert.Equal("08b685d5923a732faabfc8fe2c63f1bb2c04c0517ea98630d8c23cca130afead", results["behavior:card:01098:attach-rhino"].Digest);
        Assert.Equal("3699ef394f1d095b82069019909f5b85205c7d4987f708463b7bcbb90a837f4c", results["behavior:card:01098:then-if-there-is-at-least-5-condition-not-met"].Digest);
        Assert.Equal("02fee19ff9eeb2473c28a627457fe10dd105641c0e13eecbe1f67620f091e8f3", results["behavior:card:01100:attach-rhino"].Digest);
        Assert.Equal("bcd414442e0236983f83f01dedb50c7447aec65156bb5f5963e55fdfc40a22f2", results["behavior:card:01103:deal-1-damage-each-hero"].Digest);
        Assert.Equal("70d09d6b1cae8243f44928c8940375fcc8113f087449b32430a0bf707bf32f03", results["behavior:card:01105:give-rhino-tough-status-card"].Digest);
        Assert.Equal("aaa03b94e5544b0327e8bca1c768b5f8ed7ea24926f868bcf6deafac595a8692", results["behavior:card:01105:if-rhino-already-has-tough-status-card-condition-met"].Digest);
        Assert.Equal("371728b879e6b950165312c525a46001401fbb761a523545fb1567ec3c05d636", results["behavior:card:01106:card-gains-surge"].Digest);
        Assert.Equal("5bd9c661c1e20cb56f0e3a3d00b16413c1d4bd7ceb9c95e1299e18aea5f8db0d", results["behavior:card:01106:if-character-is-damaged-by-attack-that-condition-not-met"].Digest);
        Assert.Equal("3854a64351e9cfe38f9e014bc5aa246ffbbcdb4bbaf03389993d20907a8bf7ca", results["behavior:card:01110:when-revealed-take-two-damage"].Digest);
        Assert.Equal("bb1fc61821e735fbf03857b0e1f9ca0b04d610f6423732b61bef5c9922edb0f7", results["behavior:card:01110:when-revealed-place-one-threat"].Digest);
        Assert.Equal("97f8ce3a6fa5b088718805a2c47298680e3c67199bf4c283c30b69f1f4b940d7", results["behavior:card:01112:if-you-are-already-confused-card-gains-condition-met"].Digest);
        Assert.Equal("bf0dda470f85004c7263315720a5d3308edf908ea2a133708b9a136ad3b4fbb0", results["behavior:card:01111:if-bomb-scare-is-in-play-assign-condition-met"].Digest);
        Assert.Equal("4ecf9811f895a1d985f167b4f4e02cdeb02ef868586ce1b6ae4019aba2fdc862", results["behavior:card:01111:if-bomb-scare-is-not-in-play-condition-met"].Digest);
    }
}

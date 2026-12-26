using System.Text.Json;
using Marvel.Behavior.Run;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Behavior;
public sealed class CoreCardFaceTranscriptCardActionBranchesHavePinnedOutcomesTests
{
    [Fact]
    public void CardActionBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/card-actions.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(51, results.Count);
        Assert.Equal("5bcdb5cc1f957fcbc0a167f1ef6834d8955b93d507458c089c34a88c5b48ad20", results["behavior:card:01043b:resolve-special-ability-on-each-black-panther"].Digest);
        Assert.Equal("dd68ca1db6d3c7843a6a1ede427697b7b5413fc3bb44d277fda7a1dd3cd62bd0", results["behavior:card:01043c:resolve-special-ability-on-each-black-panther"].Digest);
        Assert.Equal("0d18e51c12c16670e1ab8d91954d73f8b993b7904924eb1eef3442ff0e4f3d5a", results["behavior:card:01043d:resolve-special-ability-on-each-black-panther"].Digest);
        Assert.Equal("933e9cd7f91fdeeb95127f59f79925ceca18022635c8b2313e86589da83f9a48", results["behavior:card:01057:play-under-any-player-s-control"].Digest);
        Assert.Equal("75e700ed56843449dbd42437468fbaf31284f6ecc03294f73579fb56111c50eb", results["behavior:card:01005:deal-8-damage-enemy"].Digest);
        Assert.Equal("05978cf6677799d3eb4ab9d9c473bdf42dfe6902014946931adc39cc1e6c2e2a", results["behavior:card:01049:move-1-damage-from-your-hero-enemy-condition-met"].Digest);
        Assert.Equal("b8cdd7a537a38e30a07cbb0d77ce011b0249ea57a6047e6e9f55ad7e2a83db32", results["behavior:card:01046:deal-1-damage-villain-and-each-enemy-condition-met"].Digest);
        Assert.Equal("9739df2ae943e737adeb699c1bab9ab5d4ea9e094cd88df10f73e0e677b77192", results["behavior:card:01046:deal-1-damage-villain-and-each-enemy-condition-not-met"].Digest);
        Assert.Equal("9c1d814d2653d623d8be5326d71c387699f4e18eca557c1f633a9b939d1c3433", results["behavior:rr:cancel.3:published-result"].Digest);
        Assert.Equal("17bb682024352ee11d8406413f07af69ebf704962534e477f043c019669c5afe", results["behavior:card:01013:if-you-paid-for-card-using-energy-condition-met"].Digest);
        Assert.Equal("8db349a6362fc4012e7b2e4446226070fec727dbe85d83adf1d072f5c24ca41e", results["behavior:card:01013:if-you-paid-for-card-using-energy-condition-not-met"].Digest);
        Assert.Equal("42b4dbb614b0f9ff8790ba1eeae87faa2cff761d47207882619cc65ba7a18ed5", results["behavior:card:01022:deal-1-damage-each-enemy"].Digest);
        Assert.Equal("fa8d62e5c4b5fa0c4016cd71dbf82c8306f9ff9487a2404ef88c16a29efc8958", results["behavior:card:01054:deal-5-damage-enemy"].Digest);
        Assert.Equal("c91c2a876426580790f825287e0a3dee9278d51fc5ad1c3db5bba474e21667b8", results["behavior:card:01053:if-you-paid-for-card-using-physical-condition-met"].Digest);
        Assert.Equal("dfa9728b9f1c6d4bf2b5663493a3e7223ba3f112e531ecd539bc3d2907bd0db5", results["behavior:card:01053:if-you-paid-for-card-using-physical-condition-not-met"].Digest);
        Assert.Equal("5448bb42126eafefef973c7f6155d238464ca9c997330cc5afb256f18a0f06e8", results["behavior:card:01023:choose-and-discard-up-5-cards-from-minimum"].Digest);
        Assert.Equal("4e59cb7b3834de7dc315fecf041d68d3ee9f0e2733d8d3494c33d3f69470d6ba", results["behavior:card:01023:choose-and-discard-up-5-cards-from-intermediate"].Digest);
        Assert.Equal("a19130998680660b44ccbc02a4918464f37ba7b5dc50dbcf44d89af264ac56ef", results["behavior:card:01023:choose-and-discard-up-5-cards-from-maximum"].Digest);
        Assert.Equal("0468080bd436468f09b1ba0b9743c9f7dd16704ed1bd838db3e4e1a7adf0695a", results["behavior:card:01056:uses-3-attack-counters"].Digest);
        Assert.Equal("335f66283688f4f71f1a146ca61f81b4e0a61cf4b87d97c18c355b2b41687fcc", results["behavior:card:01064:uses-3-snoop-counters"].Digest);
        Assert.Equal("d28bed71f1233dc2bf7922217dac1f7027697ef663958e4bca1b32f90db575e8", results["behavior:card:01080:uses-3-medical-counters"].Digest);
        Assert.Equal("6e1664e2c85c27cedad68417bdfa360ae2cc5de9c9d6c6a3654dc8ced0c0529d", results["behavior:card:01087:deal-3-damage-enemy"].Digest);
        Assert.Equal("bb7d348161fd77b29aa91739c2b22370de732b70b53ca32ed828e4d7636a6687", results["behavior:card:01030:exhaust-war-machine-and-deal-2-damage"].Digest);
        Assert.Equal("221e499c3abab3480d500756b85f7a05756c8421068bab7ec915238e284dc6a8", results["behavior:card:01027:exhaust-focused-rage-and-take-1-damage"].Digest);
        Assert.Equal("8a23c9a07dcba17c3b694d831d0bf786df5278ef7901a69bab7f47dcbbcc2b6c", results["behavior:rr:cost.12:damage-prevented"].Digest);
        Assert.Equal("f2c20c1ac06decf228288d78750d38b9c9a95befb6deb1024bc24142b52c956a", results["behavior:rr:ability.3:requires-valid-target"].Digest);
        Assert.Equal("23b0bc49d163bb2e870c80bc36a54bb663535c9a45de810cde2df7726f70c08f", results["behavior:rr:ability.2:in-play-player-card-ability"].Digest);
        Assert.Equal("1c8c59e358ddf6a69575929c7e66f91e15d01e5c30176b4db5392aa60f54ff36", results["behavior:rr:ability.13:hero-form-required"].Digest);
        Assert.Equal("72feacc249274ae83fff68aa1f9d641db9670278fa61f26805b5bdc1e3c5514a", results["behavior:card:01018:spend-x-energy-resources-put-x-energy"].Digest);
        Assert.Equal("1b008afda3893236d569151925fd1e28dd47974a6c2f630953b17e05f634f9bb", results["behavior:card:01018:below-damage-cap"].Digest);
        Assert.Equal("5688bf9089445d97fda40d4811223cc53cdad7ee7bfae7de2dc08eeb14ee6ace", results["behavior:card:01018:at-damage-cap"].Digest);
        Assert.Equal("92f48cb2e5eb50678ccdc9108b19d0174edfec23773d24502b68f325af436e9c", results["behavior:rr:max-maximum.3:published-result"].Digest);
        Assert.Equal("2c79cd6cfefd981e37c0b60e5f4e75171e38009e57faa92eb4251cc39609649a", results["behavior:card:01010a:spend-energy-resource-and-heal-1-damage"].Digest);
        Assert.Equal("5ea2749b5b9be23d2275d3d76a915bae30002c4a989197086cb61a8c7d37de08", results["behavior:card:01071:pay-printed-cost-ally-in-any-player"].Digest);
        Assert.Equal("c85dbe76980c5d2b388b96be6509168ed8603f1fc1b94e0e3d3f5dc51377bb35", results["behavior:card:01008:exhaust-web-shooter-and-remove-1-web"].Digest);
        Assert.Equal("c89c8407896a98ba3af63bad37583366d843987e0ce8d06fab27d22b55316fef", results["behavior:faq:01071:power-of-aspect-pays-printed-ally-cost"].Digest);
        Assert.Equal("87c598e2c04183905ed4f383529f44124ff045c3ad7d360ee5a1383c1be3f3ff", results["behavior:card:01012:then-if-you-have-aerial-trait-remove-condition-not-met"].Digest);
    }

    [Fact]
    public void TriggeredKeywordBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/core-keywords.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(5, results.Count);
        Assert.Equal("fa6700d0a46deddd0c3268af1343033ae11b4165fb7be94d45fbf8b268800ebc", results["behavior:card:01121:surge"].Digest);
        Assert.Equal("40b9d671011a027007be58f567fdf831e747930352b9d9a68f209edeaf9df8a5", results["behavior:card:01121:put-weapons-runner-into-play-engaged-with"].Digest);
        Assert.Equal("6b494349092301344ed5dc39bff183f0eccb6730d4d9e8cd29c636ed961b0d12", results["behavior:card:01167:quickstrike"].Digest);
        Assert.Equal("ca526b37d9418296f388e29380379978103ebce417d902354c43839575eda5a6", results["behavior:card:01040a:retaliate-1"].Digest);
        Assert.Equal("2d8ae3536b50902cdd4e73576b1af53d31ce4870c7c3d003f38e8d423a39c5f1", results["behavior:card:01119:klaw-gains-retaliate-1"].Digest);
    }

    [Fact]
    public void UltronAndroidEfficiencyBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/ultron-android-efficiency.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(12, results.Count);
        Assert.Equal("bc21ccdfa3a31e37652b2b4bcc8fc6658e3f0e7e38fa6ccc7a3825f2eb275f0d", results["behavior:card:01144a:each-player-puts-top-card-their-deck-one-player"].Digest);
        Assert.Equal("f6a7db63acaab286a1fbe1ad003f87cf1a1b5627c9a72190be6a1eb0299d3b01", results["behavior:card:01144a:each-player-puts-top-card-their-deck-multiple-players"].Digest);
        Assert.Equal("03a01689ab4def365ce3193e9bfcc029d54e001515f76d9f22b1a342e464333b", results["behavior:card:01144a:choose-either-spend-energy-resource-or-put-choice-1"].Digest);
        Assert.Equal("5b6da92929793360960f040a316bbdfe3c0051519eaab05e192c922c939971c9", results["behavior:card:01144a:choose-either-spend-energy-resource-or-put-choice-2"].Digest);
        Assert.Equal("9846c1c8fb9be640a06530132160b2b14afb91d4219cab218cd065e805b13eb4", results["behavior:card:01144b:each-player-puts-top-card-their-deck-one-player"].Digest);
        Assert.Equal("0192773a51dfcee3577dffe733544f4a40e87f03b519ec0d41156362038ba165", results["behavior:card:01144b:each-player-puts-top-card-their-deck-multiple-players"].Digest);
        Assert.Equal("6bf3bd413b15ab1a34ec87af9e6f0815dc26b74045419090dbd9dd7106ddbed2", results["behavior:card:01144b:choose-either-spend-mental-resource-or-put-choice-1"].Digest);
        Assert.Equal("1db1a4046205408097836c61b2a6c835360b2b215d8036102f50a2895e14ea52", results["behavior:card:01144b:choose-either-spend-mental-resource-or-put-choice-2"].Digest);
        Assert.Equal("69160c4f1d51ab3c7814899f1f79b88691e5706369d42f27c7717557df5c3d18", results["behavior:card:01144c:each-player-puts-top-card-their-deck-one-player"].Digest);
        Assert.Equal("559c191b2e6f4e9fcbf9ca3127d3d1583ef64d92249617ffcbd2c7dfe86a4a2a", results["behavior:card:01144c:each-player-puts-top-card-their-deck-multiple-players"].Digest);
        Assert.Equal("70362c34e0177ec7539ecd6c3b65028ce55bcbc71e6744565a3669e88a7e956b", results["behavior:card:01144c:choose-either-spend-physical-resource-or-put-choice-1"].Digest);
        Assert.Equal("7d88830a894e157143eed30e77897e6af4d97562f2bb5b6e177e004a2805b3b7", results["behavior:card:01144c:choose-either-spend-physical-resource-or-put-choice-2"].Digest);
    }

    [Fact]
    public void StandardAndExpertEncounterCardBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/standard-expert-encounter-cards.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["behavior:card:01186:villain-schemes"] = "00f84b8d1de3cd97d16e47f6033e715f785962d759b4f46453025bbd003ec4be",
            ["behavior:card:01187:card-gains-surge"] = "b1c3e0114d43b3c9f00df3095676ebb1b47b012d2a9cef1fa928e5b2a2cb7135",
            ["behavior:card:01187:villain-attacks-you"] = "9f3eb75d6db3532770356dd781fd335d134d03f9e5532f0bb50f531febe0ff81",
            ["behavior:card:01188:if-no-cards-were-discarded-way-card-condition-not-met"] = "109e8db0a97df8b9d6ae1315777f18ec04b402c4b8c1692791a78410753d5267",
            ["behavior:faq:01036:published-clarification-1"] = "3206209886b4bad84ad2deaabcc6ffeb1223c64d0e0349f863347ae9118f955c",
            ["behavior:faq:01039:published-clarification-1"] = "7b9fb8bed23a3b7da9d4ef1503ca32556c2fdf4e66abdb4e47cddf457139d5f5",
            ["behavior:card:01189:card-gains-surge"] = "58a89457ec03a4d117ab6a53d6792df1c13ef53ed350d00311bae3823aa59924",
            ["behavior:card:01189:villain-and-each-minion-engaged-with-you"] = "398a7035f9f57f90521aa9bad3f71abe7b063e1371a694ff204c3289855182c7",
            ["behavior:card:01190:reveal-your-set-aside-nemesis-minion-and"] = "37741ba83d1fd2c7552c1d2361070de8ab665a68d3a423f6a77c5975a0b90209",
            ["behavior:card:01190:if-your-nemesis-minion-does-not-enter-condition-met"] = "99a58e03ec53fde24a8946b1520faba912c9feb86f40257f09b797598a46c6c1",
            ["behavior:card:01192:place-4-threat-on-each-side-scheme"] = "6b6cfdb7a2fa44cd76b98de6c01ae6ed0d43d1b7c4fd3d4aa1a5eed89dc80544",
            ["behavior:card:01192:if-there-are-no-side-schemes-in-condition-met"] = "50de3bce696e63040376907a9fd1812d70c3eb429977457b4aade8e41c359ab4",
            ["behavior:card:01193:surge"] = "4c7346f75eb83e608e87e98ee6e1045b6f8cc4fcb784b370f0395bed0c9f299e",
        };
        Assert.Equal(expected.Count, results.Count);
        foreach ((string obligation, string digest)in expected)
        {
            Assert.Equal(digest, results[obligation].Digest);
        }
    }

    [Fact]
    public void BlackPantherNemesisBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/black-panther-nemesis.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["behavior:card:01157:killmonger-cannot-take-damage-from-black-panther"] = "d3c20f224e5568a50c51ce6e319d2456bfc80d54859533bed3119e1b6ce5a95b",
            ["behavior:card:01158:surge-after-card-resolves-reveal-1-additional"] = "f8f6990381b500e9b1afe43e8998c35913701aeea8ea6e56e64c107749042193",
            ["behavior:card:01158:give-villain-tough-status-card"] = "005abe4e90a3f6753d751b228239bd42a9e3237ea98fdcee6837302e10a95e9c",
            ["behavior:card:01159:discard-top-card-encounter-deck"] = "2b25c3e90dfef8ac44cce0eb7e462494f58b1cf4430dcfc637a6ec8102374e28",
            ["behavior:card:01159:then-choose-either-deal-x-damage-your-choice-2"] = "4b3514c190c733be38d33bb7ea48d57743377e88f0fee266156038394af138e1",
            ["behavior:card:01159:x-is-1-more-than-number-boost"] = "82e3e8635759f7ab66bb2e3d8ae034956253ac8423a4a99e1c35f7473d414ec6",
        };
        Assert.Equal(expected.Count, results.Count);
        foreach ((string obligation, string digest)in expected)
        {
            Assert.Equal(digest, results[obligation].Digest);
        }
    }

    [Fact]
    public void SheHulkNemesisBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/she-hulk-nemesis.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["behavior:card:01161:place-additional-1-per-hero-threat-here"] = "15f6b88dc7f6add717d91d7e3e59e957da031e0f53b0a14c588de94984d7115d",
            ["behavior:card:01162:x-is-equal-titania-s-remaining-hit"] = "c6f3be337c0c72df949ccca31d8594043e68ffecfe669bfc818b4a60f650f623",
            ["behavior:card:01164:titania-attacks-your-hero"] = "ce0d9ba8465b4ade38c5b0874239ef24f3acbe25765ad5c5c1e9224c70759981",
            ["behavior:card:01164:if-titania-did-not-attack-heal-all-condition-met"] = "4911d734a041614ea3374d8f406e2446c2b3d195afca94158509a1a94e0693fe",
        };
        Assert.Equal(expected.Count, results.Count);
        foreach ((string obligation, string digest)in expected)
        {
            Assert.Equal(digest, results[obligation].Digest);
        }
    }

    [Fact]
    public void SpiderManNemesisBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/spider-man-nemesis.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["behavior:card:01166:each-player-places-random-card-from-their-one-player"] = "ee8a2a4eaa41f37597610a600a19dbf9c33fa08c6dc555d3483a2aaec9b077c1",
            ["behavior:card:01168:stun-your-hero"] = "0a7b48792987ee23b3f7833a615334dcd96e053ff3244edb159df23235e43a8c",
            ["behavior:card:01168:if-vulture-is-in-play-card-gains-condition-met"] = "01bd33b9df8eff2fce8f8da67f2d680d3742bd76033c29f06295aa52ccd3c055",
            ["behavior:card:01168:if-activation-deals-damage-friendly-character-stun-condition-met"] = "cb00eb98da786e670dd87009fff328aeef5c62f65aa70702cb2a3e82a11c531d",
            ["behavior:card:01168:if-activation-deals-damage-friendly-character-stun-condition-not-met"] = "e0956517c0efd84b3869a2ffe6f25ce9fa61730e5b06cdb864b36b58ea37c5c8",
            ["behavior:card:01169:discard-1-card-at-random-from-each-one-player"] = "3412f1f5d8f30d9503cd368c8c6977eba11529b8635bcfdafbb3c9cde3208ed0",
            ["behavior:card:01169:discard-1-card-at-random-from-each-multiple-players"] = "69fcbbf633bbc3c361716eae45509bfe364b0d8bfdf3f94a720c71c4481840e9",
            ["behavior:card:01169:place-1-threat-on-main-scheme-for-zero"] = "ea30afc5a69ca86e41ee55511d29ee0c4c239be83d8c28efced3d603f922792e",
        };
        Assert.Equal(expected.Count, results.Count);
        foreach ((string obligation, string digest)in expected)
        {
            Assert.Equal(digest, results[obligation].Digest);
        }
    }

    [Fact]
    public void IronManNemesisBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/iron-man-nemesis.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["behavior:card:01171:place-additional-1-per-hero-threat-here"] = "df86382220b47d9d301a6b29130bd17611d37e117f8f00632dc3203cd3c06553",
            ["behavior:card:01172:retaliate-1-after-character-is-attacked-deal"] = "aa12d3192f126d0ef8f25faa46ef478ce06bc2259df2948ef7d323557f92f7ca",
            ["behavior:card:01173:choose-either-deal-1-damage-your-hero-zero"] = "ec2a39b7581aee7028927ed9c37ab507d20ae1596bb1c2298cca5d36c5ef578b",
            ["behavior:card:01173:choose-either-deal-1-damage-your-hero-choice-1"] = "7bf29dbc0056e4a37e9456587ed5c27d729e63476ac36edd2f5ea734b6c5a518",
            ["behavior:card:01173:choose-either-deal-1-damage-your-hero-choice-2"] = "ae264b59b0ffa7bc7f5117e1108b05aa245fda119044143f2ca2844dd462bcb5",
            ["behavior:card:01173:if-villain-is-making-undefended-attack-choose-condition-met"] = "de7a3651cb8437fcfa936eea9ee09660cd4ff29bb21b461fa06e2e95057c8608",
            ["behavior:card:01173:if-villain-is-making-undefended-attack-choose-condition-not-met"] = "9c08f1e82426716f3813da14601e914bc57de033b2d279ba88cfb550e1f4d919",
            ["behavior:card:01174:each-player-discards-top-5-cards-their-one-player"] = "9a9f18eb1f48e759ff840641c289544587be11efc0775b2d41390b40d822149d",
            ["behavior:card:01174:for-each-printed-energy-resource-player-discards-one"] = "eea0d1c401e8b9b5e517270e2aa8d62cbaf6ec3a986a41704764def6b1d48956",
            ["behavior:card:01174:for-each-printed-energy-resource-player-discards-multiple"] = "e4b8b150939598af1179796520a2b81cf37eed71c3b1921691a14bcefa26662a",
            ["behavior:card:01174:each-player-discards-top-5-cards-their-multiple-players"] = "ff9e54ef45651437b9f2818aa87a5d958d2e585ab346f1ae22e402f4b22f39ce",
        };
        Assert.Equal(expected.Count, results.Count);
        foreach ((string obligation, string digest)in expected)
        {
            Assert.Equal(digest, results[obligation].Digest);
        }
    }

    [Fact]
    public void CaptainMarvelNemesisBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/captain-marvel-nemesis.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["behavior:card:01176:place-additional-1per-hero-threat-here"] = "da275630a966bb2e740c17b07716ed8a2037fd8657c0d3a7ec62f0a741ca192f",
            ["behavior:card:01177:after-yon-rogg-attacks-place-1-threat"] = "1f985e0807efbf2188d6e638e8e9b3163ebef95d21188089c8282c5fdfbd461f",
            ["behavior:card:01178:surge"] = "21d49e6c8a8c666d83e20d4a1cc906b4195cdd8400227ab3ddfd99ad34f9c1c5",
            ["behavior:card:01179:discard-each-energy-resource-from-your-hand"] = "a48bce2bd74ed697264884e667726e6dab208fecfbe70585f7c7572d63a911ec",
            ["behavior:card:01179:if-you-discarded-no-cards-way-card-condition-met"] = "a6439202c6ef6c5ea49863f46831dfdfaefe8565f0bb2e6f5dc89d714c0815a8",
        };
        Assert.Equal(expected.Count, results.Count);
        foreach ((string obligation, string digest)in expected)
        {
            Assert.Equal(digest, results[obligation].Digest);
        }
    }
}

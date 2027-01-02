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
        Assert.Equal("0ed9b068dc2234a3fdf7e92b5e8e12557bf9a702e192def6d3cd4596037bff1e", results["behavior:card:01114:search-encounter-deck-and-discard-pile-for"].Digest);
        Assert.Equal("4d8fcc6a7ba7084a09f341f1689918d398583101c42873bd8fb4f9ebb46cca84", results["behavior:card:01114:when-klaw-attacks-give-him-1-additional"].Digest);
        Assert.Equal("4ed3079916141513b8d55617ca57e852808fb294dafe09a4b2c56d8fd9e35e21", results["behavior:card:01115:toughness"].Digest);
        Assert.Equal("36df6cab9bb0388418acf09c99b90d34143f193b67534ceb2b84466131d623ec", results["behavior:card:01115:when-klaw-attacks-give-him-1-additional"].Digest);
        Assert.Equal("9efdace82d70bb9aacadba0f025cecf1bb07fed1c43b3446e1941cc886cd2583", results["behavior:card:01118:attach-klaw"].Digest);
        Assert.Equal("abbb76b38e951b3097300efd15cedfd152568f5f452aae36049517f2284f2a4d", results["behavior:card:01119:attach-klaw"].Digest);
        Assert.Equal("1b379400bc0c2056280cb90361881c1c43d71846c360149de313bea17065a327", results["behavior:card:01125:place-additional-1-per-hero-threat-here"].Digest);
        Assert.Equal("e41df165aee8a8d1b36afae2c9276a542dc67805891c30f97268f9466be47786", results["behavior:card:01126:place-additional-1-per-hero-threat-here"].Digest);
        Assert.Equal("82ba5454b7ec3476f1452e7cd057d78e376b345113a5274c0aba12e77586c6b9", results["behavior:card:01127:klaw-gets-10-hit-points"].Digest);
        Assert.Equal("56709da8fbda2eebc594e38dd3c823dd478bd9e8d2569705f7af5e1573fa6f47", results["behavior:card:01122:discard-1-card-at-random-from-your"].Digest);
        Assert.Equal("113aa45143165ac5b5fc428aa6a4b7ac29fbe1e44335fab5f9a0ca284718a8b3", results["behavior:card:01122:klaw-attacks-you"].Digest);
        Assert.Equal("71d753a60396853727ea33f5769fafcda55c3ff171c6a403c13f9cf72b03c5ce", results["behavior:card:01122:if-attack-deals-damage-place-1-threat-condition-not-met"].Digest);
        Assert.Equal("4b24f46c1da43ef267794d7207e77a0d5b5dee696f612a3bfe51c23912aa8742", results["behavior:card:01123:either-spend-energy-mental-physical-resources-or-choice-1"].Digest);
        Assert.Equal("f16333c4a2bb8022c4a5c439079782c2889dc2d64e2d8e022fa5af88eb61612e", results["behavior:card:01123:either-spend-energy-mental-physical-resources-or-choice-2"].Digest);
        // With every character exhausted and one mental resource, that resource is what is spent.
        Assert.Equal("f436d7e1c6041bc3b6f0cde23310c9477cf5b020acbbf5397038ed5324041bca", results["behavior:rr:choose-option.1:most-fully-resolved"].Digest);
        Assert.Equal("54e6e564a98e1e3e133f3f880eb35c867c0a3243bb7e0c0c42af4dcc50426991", results["behavior:card:01124:klaw-heals-4-damage"].Digest);
        Assert.Equal("f9cfad05c1fa53667f998a1313221561d6e540f06be2f58bba91da74c2c8016a", results["behavior:card:01124:if-no-damage-was-healed-way-card-condition-met"].Digest);
        Assert.Equal("d9d8cbebd2bd8eaa96fb29040fadf4c78f76fb9468cb14ea54862eb5436df97e", results["behavior:card:01124:take-2-damage"].Digest);
        Assert.Equal("8f31c9cbad1e2469a376141b4f5aef50da5049b337cb0dfa31bb22ff41e331bb", results["behavior:card:01123:if-activation-deals-damage-you-exhaust-your-condition-met"].Digest);
        Assert.Equal("2c2611de1538e4fd9842404415dbb43a9dd5272c8109af472ab816ab3b9c44e3", results["behavior:card:01123:if-activation-deals-damage-you-exhaust-your-condition-not-met"].Digest);
        Assert.Equal("512e04c0d9140708b0350a1b285fc45f37f7499904df067550be0eaeb01e221f", results["behavior:card:01128:discard-cards-from-encounter-deck-until-masters"].Digest);
        Assert.Equal("717dd90c1934251bb38d376ef946584b6e98472437287d087420c1155ca3f9d3", results["behavior:card:01129:after-radioactive-man-attacks-you-discard-1"].Digest);
        Assert.Equal("2b1131247868c317f449223724cdcc212bad7ee5890fa883c9c2ebbceeb805f8", results["behavior:card:01129:discard-1-card-at-random-from-your"].Digest);
        Assert.Equal("20ae5f8b55ad3d402c3be77238a40543efbcaaff2c5556a4392171ca97976647", results["behavior:card:01130:when-whirlwind-attacks-you-also-resolve-his"].Digest);
        Assert.Equal("9bdb0ed459c25fc0e0532628d8cb99d03235dfb91514a721ded888bb6caaa1b2", results["behavior:card:01130:deal-1-damage-each-hero"].Digest);
        Assert.Equal("cc58115dfee714fe176183541c61d324e9ea8e5493e38bfd3725716b4e7cae6a", results["behavior:card:01131:after-tiger-shark-attacks-give-him-tough"].Digest);
        Assert.Equal("7e4a2279cdd646928c82903413f305a151c23ff8db1f338e7c079154161aeac1", results["behavior:card:01131:give-villain-tough-status-card"].Digest);
        Assert.Equal("24c66e12981d0fc543bdb171dbe1ed19b06600e13317ca07823e1272dca82fe8", results["behavior:card:01132:star-engaged-player-must-defend-against-melter-condition-met"].Digest);
        Assert.Equal("461630cea74611b3525ba060c379fee68af9f6c83289357c727c1d234b0032b7", results["behavior:card:01132:star-engaged-player-must-defend-against-melter-condition-not-met"].Digest);
        Assert.Equal("28c9d4ef159e47aabe2deb6286beb2212a0149a7ca567cbb883dc879f29f7eb9", results["behavior:card:01132:exhaust-each-ally-you-control"].Digest);
        Assert.Equal("e394b6564b4cee476af029873d148d5eeba25956ac7b39522b6eac8211ad5bb3", results["behavior:card:01133:each-masters-evil-minion-attacks-hero-it"].Digest);
        Assert.Equal("15bc7ce4ae1bcd41adf41bd8f30413b3eb2a3f36fc3af5bf80f2ea92297a9739", results["behavior:card:01133:if-no-attacks-were-made-way-search-condition-met"].Digest);
    }

    [Fact]
    public void UltronAttachmentBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/ultron-attachments.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(8, results.Count);
        Assert.Equal("d406ace0f8e0fd357e39d0cbd2def3961675060c14e2f47a64922aa159cf1c3d", results["behavior:card:01141:attach-ultron"].Digest);
        Assert.Equal("6b8a4e3cce37c2537d047a3258191be4a691669c308b377a4dd120d283cab345", results["behavior:card:01141:after-ultron-schemes-place-1-threat-on"].Digest);
        Assert.Equal("60802d325124840ebbed6b4159ec07037be7c483c5717ea8a517264e49f2d9ab", results["behavior:card:01142:attach-ultron-drones-environment"].Digest);
        Assert.Equal("df91c72a4d6f565d226310da815d8039ad0df9c3f217cb4ea1d7287d50ff0102", results["behavior:card:01142:each-facedown-drone-minion-gets-1-atk"].Digest);
        Assert.Equal("835d3036e8ea32b89256374a0d1d161bc187bf7d31ec5eb6623888fc2f158e73", results["behavior:card:01152:attach-villain"].Digest);
        Assert.Equal("94de27727ad05ab2f2af82df1d158018e156f99eb69d8a4a1ed2cfb1bc5d7755", results["behavior:card:01152:exhaust-your-hero-and-spend-physical-physical"].Digest);
        Assert.Equal("18a1d46ea88b4c854d6ef35a6427cc50f99837b4cebca510f024c04d01f6fe11", results["behavior:card:01153:attach-villain"].Digest);
        Assert.Equal("17f49ae1d7c86f96ee83c3826009b9f3e64826d6284c7f7482aacb783c44daec", results["behavior:card:01153:exhaust-your-hero-and-spend-energy-energy"].Digest);
    }

    [Fact]
    public void UltronMainSchemeBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/ultron-main-schemes.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(11, results.Count);
        Assert.Equal("496578fe17571e13706691da35d9f0b7f6b071d26037246079777f601ff895c3", results["behavior:card:01137b:each-player-puts-top-card-their-deck-one-player"].Digest);
        Assert.Equal("a064f11682d8fa9507e8e0cc6c8319d0f1e28591697aed45b358532332b01404", results["behavior:card:01138a:each-player-puts-top-card-their-deck-one-player"].Digest);
        Assert.Equal("b8232dde0764a86cd7b4ecd883b623eb19d7b766510c8ff631ab7247e84c95a9", results["behavior:card:01138a:each-player-puts-top-card-their-deck-multiple-players"].Digest);
        Assert.Equal("4d6be6fc14596745a6c3e761d0dc331dbcdb3b61a391af5e54f19b789cc6ead4", results["behavior:card:01138b:after-placing-threat-here-during-step-one-choice-1"].Digest);
        Assert.Equal("fa46221ebb21be7b02a0bb04cd27c1df016abbafc55b29cc394d5b1a43b00397", results["behavior:card:01138b:after-placing-threat-here-during-step-one-choice-2"].Digest);
        Assert.Equal("6d67bdd866cfffcb1fa35d9609b48c2037044a7ba0bc91a57ce60e91cb1ed7d0", results["behavior:card:01138b:after-placing-threat-here-during-step-one-multiple-players"].Digest);
        Assert.Equal("58445c0e74fa09898a4b00ae1cd4d8d75b657042efd1f23ec7d5fa912fcd12c4", results["behavior:card:01139a:each-player-puts-top-card-their-deck-one-player"].Digest);
        Assert.Equal("d0cd022069153da520488e6c3d3ad3e052ce14a7fa661958e0c3bf7b07b3d168", results["behavior:card:01139a:each-player-puts-top-card-their-deck-multiple-players"].Digest);
        Assert.Equal("c0dd37e17053880e3b48b55de8bc5b75ff48b49d3be289651a98a63954faf384", results["behavior:card:01139b:threat-cannot-be-removed-from-scheme"].Digest);
        Assert.Equal("092ce676032a178aa5dc415036313b032e6fa58133283da301b639fdac85e703", results["behavior:card:01139b:if-stage-is-completed-players-lose-game-condition-met"].Digest);
    }

    [Fact]
    public void UltronSideSchemeBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/ultron-side-schemes.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(6, results.Count);
        Assert.Equal("86bd7e768535f52dbee39130aa30c7773d35b9f6db25c8ac1920fe41838faad2", results["behavior:card:01148:each-player-puts-top-card-their-deck-one-player"].Digest);
        Assert.Equal("886dd6c7b753b8a3a0d9eb73c4d1fc64cb91032fa5f3d4e330fe819444609cb5", results["behavior:card:01148:each-player-puts-top-card-their-deck-multiple-players"].Digest);
        Assert.Equal("0ad5610c0906fcf926c7fa5d6874e9367d03745aee79b8ec12a5ac7045b22c4d", results["behavior:card:01150:first-player-puts-top-2-cards-their"].Digest);
        Assert.Equal("0491d6e711ccf1574bca463ad3bd4d261f4aa4395db5058bfbe4cc992494c92d", results["behavior:card:01151:each-player-chooses-either-place-2-threat-one-player"].Digest);
        Assert.Equal("bcfd9f0f48c32e2be6105d732abd04501116cd65981794a663f98175b65be3f5", results["behavior:card:01151:each-player-chooses-either-place-2-threat-multiple-players"].Digest);
    }

    [Fact]
    public void UltronVillainAndDroneBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/ultron-villain-and-drones.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(9, results.Count);
        Assert.Equal("27e57936a24c1542414f5d8ba6fdc70e79df07cdd22c15465f48265acf7c7882", results["behavior:card:01134:after-ultron-attacks-you-choose-either-place-choice-1"].Digest);
        Assert.Equal("90f2dc584a9ea1341412b6ce3e4871eb51d91e077695e141b67c3270d2bea29e", results["behavior:card:01134:after-ultron-attacks-you-choose-either-place-choice-2"].Digest);
        Assert.Equal("2d93074408e157f67f8c1ce4e6ed552ed1bc75a1d76b47b40f7936e8a3e0f2b1", results["behavior:card:01135:when-ultron-attacks-you-put-top-card"].Digest);
        Assert.Equal("d0edc0c381ed66a58404dd07605df3a46df94a62c405695c736d3074ebe31d38", results["behavior:card:01135:until-end-his-attack-ultron-gets-1-multiple"].Digest);
        Assert.Equal("07ba69fbc0ba21c59899b5e911d3a5c929cf2b6d9b6bd070476350177cc7c459", results["behavior:card:01136:search-encounter-deck-and-discard-pile-for"].Digest);
        Assert.Equal("f0f05569e0393d5052d5984d4644ac6b5939cb0d248c572c932fc5674d68bc78", results["behavior:card:01140:each-facedown-drone-minion-engaged-with-player"].Digest);
        Assert.Equal("f0e01ef1c4a84e4e38a3b5c701e91ccdde1b28ed8aac46657bbf34fa00308b51", results["behavior:card:01143:guard"].Digest);
    }

    [Fact]
    public void UltronTreacheryBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/ultron-treacheries.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(16, results.Count);
        Assert.Equal("16d3b9a42b8043f6806be85101855b3600618af282868954695692b22c8e9d30", results["behavior:card:01145:ultron-schemes"].Digest);
        Assert.Equal("8c7980aa53d0c06f03873305522aaa9b7f73f3fff47ab895efc8a3f5df3b8488", results["behavior:card:01145:discard-top-card-your-deck-for-each-zero"].Digest);
        Assert.Equal("e13192e8df2c3bb51921afd463f0770b2bfa6cf8cab5845b55b2cfac6d04ee4d", results["behavior:card:01145:discard-top-card-your-deck-for-each-multiple"].Digest);
        Assert.Equal("eadbfd99dca45a71e2bccc907cc86b73e8e38d0b7ee18bb0e345017ceaee4de7", results["behavior:card:01145:ultron-attacks-you"].Digest);
        Assert.Equal("7c474f2ccf6df4110798430d139e64efc023d057aab57dcfb4a0e4dd839133f3", results["behavior:card:01145:discard-top-card-your-deck-for-each-one-2"].Digest);
        Assert.Equal("ab360fa7880ce03f7f0bb204fbc17b6cf93104fd1d90acb4436ab60244c26be6", results["behavior:card:01145:discard-top-card-your-deck-for-each-multiple-2"].Digest);
        Assert.Equal("913567956d2f434e97913dd348e1d3c86b92f7c82a57edf7a14ed5a20df63a06", results["behavior:card:01146:ultron-heals-2-damage-for-each-drone-zero"].Digest);
        Assert.Equal("9c7a16adda8aa19397df7986c5ca52e6e3a2818b98cad4b75af67071ee8c9408", results["behavior:card:01146:ultron-heals-2-damage-for-each-drone-one"].Digest);
        Assert.Equal("d2799088dffc106e130f7a3b0e3bcbe6615691a2e7edbb3402225f5725faea2f", results["behavior:card:01146:ultron-heals-2-damage-for-each-drone-multiple"].Digest);
        Assert.Equal("0d77af36b6e26265dd2522376c129a92c3b7cb5dc11fed5ffc5c56eec4883ea6", results["behavior:card:01146:ultron-heals-1-damage-for-each-drone-zero"].Digest);
        Assert.Equal("e6b3dff9cd7e8fdd08385dcce470216b2aa5dc0a4a9ee5b32fccc05264b24f70", results["behavior:card:01146:ultron-heals-1-damage-for-each-drone-one"].Digest);
        Assert.Equal("2c57dc999fdf530d2b125b9aaba0cdfee7f5f3ff7b47f408e817451bf095482d", results["behavior:card:01146:ultron-heals-1-damage-for-each-drone-multiple"].Digest);
        Assert.Equal("02a522a7c7d371ceba1d24b340e5b2b70aa055641315d1fd34e91bed35f3d64b", results["behavior:card:01147:each-drone-minion-engaged-with-your-hero"].Digest);
        Assert.Equal("00528216a41b8e29df61b960790b074379b3c35a92dd729a4cc1cfbe67111500", results["behavior:card:01147:if-no-attack-was-made-way-put-condition-met"].Digest);
    }
}

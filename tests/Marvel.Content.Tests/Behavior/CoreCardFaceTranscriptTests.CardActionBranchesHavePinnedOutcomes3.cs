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
        Assert.Equal("d52247fd3f8e5766b0ea576a5448f18bf54e865de3842f1d445dd0a5568b9dc9", results["behavior:card:01043b:resolve-special-ability-on-each-black-panther"].Digest);
        Assert.Equal("aea5b740035c88f3cb05db36e5fca1faa62a1628e0f0b851f5f808f2d6b5268c", results["behavior:card:01043c:resolve-special-ability-on-each-black-panther"].Digest);
        Assert.Equal("cdb235c02c87103b4045e1d7e551c99478f0bdef2ad6ba193c064c3bdd9a07e6", results["behavior:card:01043d:resolve-special-ability-on-each-black-panther"].Digest);
        Assert.Equal("c457e35a9cf1a9de926995fadce9ceddee7748705811615b515414fbfc72a19a", results["behavior:card:01057:play-under-any-player-s-control"].Digest);
        Assert.Equal("c543dc09ff01a79ad137efc3b24971ddacbe41203a5ae6da4f3148f2497c6ab6", results["behavior:card:01005:deal-8-damage-enemy"].Digest);
        Assert.Equal("91fbd1da1940ef1892274ff829291b257c925c0192185ca962c7e329181e8572", results["behavior:card:01049:move-1-damage-from-your-hero-enemy-condition-met"].Digest);
        Assert.Equal("f091bb78a1acd88db765b82577168c69de8acd220d4e955d7913d95d0e357b51", results["behavior:card:01046:deal-1-damage-villain-and-each-enemy-condition-met"].Digest);
        Assert.Equal("febb58d8a9ec28318a6baed639b9a36fcf9c083f8e36cd6dfb4c0c538426f659", results["behavior:card:01046:deal-1-damage-villain-and-each-enemy-condition-not-met"].Digest);
        Assert.Equal("e9fde3cda7d1789b08de511c8c7b33984207511c7fb1473deb113f38f4592a48", results["behavior:rr:cancel.3:published-result"].Digest);
        Assert.Equal("a1315ed67c4cda864432dec8b7797c56d54235d954dcb8291d8780a395f8c9c1", results["behavior:card:01013:if-you-paid-for-card-using-energy-condition-met"].Digest);
        Assert.Equal("1445235d78be0812283113d814f1f69004e94a4188571c8d5e681cdd7d14cc6d", results["behavior:card:01013:if-you-paid-for-card-using-energy-condition-not-met"].Digest);
        Assert.Equal("62d62ac46d1e73fe3e3022259dc0d0509044a9448d94ec455da9cef0f4da0214", results["behavior:card:01022:deal-1-damage-each-enemy"].Digest);
        Assert.Equal("694fc8d9d7c910aa8af32156b6bcb9a10c348a946cc08e19230e9f494170298e", results["behavior:card:01054:deal-5-damage-enemy"].Digest);
        Assert.Equal("11d5ad513c89b467a5143395f1839666e0d24362e3b36bdd11a6ebffec4845d8", results["behavior:card:01053:if-you-paid-for-card-using-physical-condition-met"].Digest);
        Assert.Equal("d9f07a46d69f68083409c6de9880d7489d2150204235e45515bcc90294a4843e", results["behavior:card:01053:if-you-paid-for-card-using-physical-condition-not-met"].Digest);
        Assert.Equal("9fc261e318f00ad2e76a13a5e978a7649411739dda54dc3b749c3ab1e67bb077", results["behavior:card:01023:choose-and-discard-up-5-cards-from-minimum"].Digest);
        Assert.Equal("855f92f2d3bed7d4ba1014f826e5351e5a07320227a5026a5399600a76c83141", results["behavior:card:01023:choose-and-discard-up-5-cards-from-intermediate"].Digest);
        Assert.Equal("8d3737947f66a1e563b04775b4474874305f8911764e9015dd3beec0ba25d4a1", results["behavior:card:01023:choose-and-discard-up-5-cards-from-maximum"].Digest);
        Assert.Equal("6c4ce93b769c8126eb5badaddb38d3bf542ac08e9cb76b817d896b1e9ab24b2b", results["behavior:card:01056:uses-3-attack-counters"].Digest);
        Assert.Equal("fade6ffb8b55f73dd0711ee3a79e30f5bd82533980bbf4bd7a73728a2790c1fa", results["behavior:card:01064:uses-3-snoop-counters"].Digest);
        Assert.Equal("3c541ce8f3ec62e922ad5a5dc34a54860cf5786a96747c2c9512478b39013165", results["behavior:card:01080:uses-3-medical-counters"].Digest);
        Assert.Equal("af94497ba6697d1655d9af0d8ec679c57ec42ffd2a9bd2c862262d412c17262b", results["behavior:card:01087:deal-3-damage-enemy"].Digest);
        Assert.Equal("9781b3b3427e185823571798a5e174ff9692ade4cd7c61de03e3285ccbb59b95", results["behavior:card:01030:exhaust-war-machine-and-deal-2-damage"].Digest);
        Assert.Equal("d7b822dead982c0263e60e5d323fd7abfd3d3aec26a689c7b48772c6cc72bc9f", results["behavior:card:01027:exhaust-focused-rage-and-take-1-damage"].Digest);
        Assert.Equal("e212b64bf635994b27e2acb6d8f893b9593d58b039b1a19efce197b6d023d9f7", results["behavior:rr:cost.12:damage-prevented"].Digest);
        Assert.Equal("e3e60e4c099bc763df337c159393e8021b00bd4b0fdc4d2cc7fbcb2bb4049ca9", results["behavior:rr:ability.3:requires-valid-target"].Digest);
        Assert.Equal("8124799feda44d5890fd101f2e2c92e42e7038135dd8383ceec755df1dd5f841", results["behavior:rr:ability.2:in-play-player-card-ability"].Digest);
        Assert.Equal("46104d44c10e3369dfa569c9cb5ae47dec24f19848ada755fbd613626c2e084f", results["behavior:rr:ability.13:hero-form-required"].Digest);
        Assert.Equal("af13dad48591c2bf243f1377b1ebb3213724bc4644a3306f737a12bb80044235", results["behavior:card:01018:spend-x-energy-resources-put-x-energy"].Digest);
        Assert.Equal("b3ee32df27f9573023c5cd8c9d223d3f74fdca88c5808d0940253a74eddec7f6", results["behavior:card:01018:below-damage-cap"].Digest);
        Assert.Equal("1315d989d1b71738e78b1b4d19aa60be9e7505f8e570df304e4c8ec7931b84f5", results["behavior:card:01018:at-damage-cap"].Digest);
        Assert.Equal("976b2fd2591f33c826de1caab2a410008a9481f33b6953e75b62b2bb20a5f45f", results["behavior:rr:max-maximum.3:published-result"].Digest);
        Assert.Equal("2e14875e000dd3cd740af98f9b4befdac427879035494fe1584ee805c2ed7b59", results["behavior:card:01010a:spend-energy-resource-and-heal-1-damage"].Digest);
        Assert.Equal("d3642f336611c6b98da9589043029bc452cc3b70eecc17e3ba60fee25455f6f3", results["behavior:card:01071:pay-printed-cost-ally-in-any-player"].Digest);
        Assert.Equal("d872bd64c6ec13de202015a6807662bdf089ca329e1e4d76a207ec118a85bb24", results["behavior:card:01008:exhaust-web-shooter-and-remove-1-web"].Digest);
        Assert.Equal("e845365d999240a8ef9ee8e820c42e3573f0750155b616d79c0316a0083bad39", results["behavior:faq:01071:power-of-aspect-pays-printed-ally-cost"].Digest);
        Assert.Equal("eca7dc4712d0697ddc61b02359f5fbde0f4ecf4f263bf7d5d2bcdb3679915097", results["behavior:card:01012:then-if-you-have-aerial-trait-remove-condition-not-met"].Digest);
    }

    [Fact]
    public void TriggeredKeywordBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/core-keywords.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(5, results.Count);
        Assert.Equal("16fc978028cea0c523f9b45b915559bafdbbeff30c1a31860473d837e9b55811", results["behavior:card:01121:surge"].Digest);
        Assert.Equal("6b01a8e2e8eb8d1f42bb9404f4fd15596194601bfebf2d91a3d7f9df201d810a", results["behavior:card:01121:put-weapons-runner-into-play-engaged-with"].Digest);
        Assert.Equal("1020d6871f02cfc8771ed034c4964401a498b340ff4bc43b65253ad62cc7da64", results["behavior:card:01167:quickstrike"].Digest);
        Assert.Equal("4f0ae813c4f1b32a623395ce0d38068f7ba4d3d798f5d4aeddccac088417c337", results["behavior:card:01040a:retaliate-1"].Digest);
        Assert.Equal("f39aaae20992dced58ca85e9ff342a7c1fac2306c82ac33c2d7ec7a0b27ce8cb", results["behavior:card:01119:klaw-gains-retaliate-1"].Digest);
    }

    [Fact]
    public void UltronAndroidEfficiencyBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/ultron-android-efficiency.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        Assert.Equal(12, results.Count);
        Assert.Equal("bb9aa27f6c0293de6c98a1c7251d1e892c79404348b857170b7be91ddbec23b4", results["behavior:card:01144a:each-player-puts-top-card-their-deck-one-player"].Digest);
        Assert.Equal("0b41ce902993b01665d78b8ac2aada095fab19b5a5106c028ab60a401f9c4555", results["behavior:card:01144a:each-player-puts-top-card-their-deck-multiple-players"].Digest);
        Assert.Equal("c4a45b2eaf6745b34c71e7f87d9cba4ae5989a11cedbcdba5642933ec2b29b93", results["behavior:card:01144a:choose-either-spend-energy-resource-or-put-choice-1"].Digest);
        Assert.Equal("39168a56c39775f75a88fabfb46ee9c2cdfe31a6e22d7692f8f525c9fcb71a65", results["behavior:card:01144a:choose-either-spend-energy-resource-or-put-choice-2"].Digest);
        Assert.Equal("e36820c25649f8f9b6170ac2f88a27bc34125d54b68ece802b52ee80ccc81512", results["behavior:card:01144b:each-player-puts-top-card-their-deck-one-player"].Digest);
        Assert.Equal("227672366072a6b83d9f97b8735b7921865d2b196dbbfcdc90a43443298f2609", results["behavior:card:01144b:each-player-puts-top-card-their-deck-multiple-players"].Digest);
        Assert.Equal("2034514b9b5e782a86e0e0828e9092a92ae610bdb698d53cf5f706286f8e1fdf", results["behavior:card:01144b:choose-either-spend-mental-resource-or-put-choice-1"].Digest);
        Assert.Equal("9a8d73d55acc924b461025f04c17768379da14c0c3baa3bec882bc653f654639", results["behavior:card:01144b:choose-either-spend-mental-resource-or-put-choice-2"].Digest);
        Assert.Equal("e2008e42ed4fb9534ac5094d25d02b3a47e76d5de0dd7060b08dbe12a19a19e7", results["behavior:card:01144c:each-player-puts-top-card-their-deck-one-player"].Digest);
        Assert.Equal("5aec237193bdd6f54c75fd99e86a0ad866bb7c95e41dc5828b73b56361c47f6b", results["behavior:card:01144c:each-player-puts-top-card-their-deck-multiple-players"].Digest);
        Assert.Equal("6653ac9a8e98195ac2bdce9960eff808f248661afb9de18e708e7f5978f0712e", results["behavior:card:01144c:choose-either-spend-physical-resource-or-put-choice-1"].Digest);
        Assert.Equal("262b245513d5dbea6160cb3a9478261f75da0a18bfc5d4ef164abe199d6253ff", results["behavior:card:01144c:choose-either-spend-physical-resource-or-put-choice-2"].Digest);
    }

    [Fact]
    public void StandardAndExpertEncounterCardBranchesHavePinnedOutcomes()
    {
        var results = CoreTranscriptCorpus.All.Where(candidate => candidate.Scenario.StartsWith("specs/behavior/core/standard-expert-encounter-cards.feature::", StringComparison.Ordinal)).ToDictionary(result => result.Obligation, StringComparer.Ordinal);
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["behavior:card:01186:villain-schemes"] = "3601eda7a33bca552a92b5c12ed40214786837e62708e08dba74a70507d65483",
            ["behavior:card:01187:card-gains-surge"] = "76383a818f01c67521bfc7cb8495161278c0ba4392340f17c43f84a5a22c09a6",
            ["behavior:card:01187:villain-attacks-you"] = "8f4a459a0d3451a1cbe7ea424e651e2914f33f8c39b8916b478c7a4c4253e794",
            ["behavior:card:01188:if-no-cards-were-discarded-way-card-condition-not-met"] = "1e891548ecae0d765feec5e65dd6156f4693de64333b918f520207c089349282",
            ["behavior:faq:01036:published-clarification-1"] = "4ef82589332e2722453a98e53a444f000dd7792a8d07c014b3127f4180782b4f",
            ["behavior:faq:01039:published-clarification-1"] = "54cf4ffb52b04cd98bd9ff9f5fdc37b7ab026b210e9b1fdb9e9d80f1c97029fa",
            ["behavior:card:01189:card-gains-surge"] = "49308f54908b10f4a0eb08a05b3e603b8f90b16cc78d7d77b75f8d9e95e62643",
            ["behavior:card:01189:villain-and-each-minion-engaged-with-you"] = "12d3e6a2f2324ada616256adff2dc9ac641b41e844830c018cc5871029993af9",
            ["behavior:card:01190:reveal-your-set-aside-nemesis-minion-and"] = "34f6c60322a36b7ad133e4ac61c0ba993386b2d2e1ed7bd86bd3651ce6d67058",
            ["behavior:card:01190:if-your-nemesis-minion-does-not-enter-condition-met"] = "3e8889aa806906029d64189f8db2afdb4dd59ae553c5bcdf649793a1649d9cfb",
            ["behavior:card:01192:place-4-threat-on-each-side-scheme"] = "3f550336d20ea7185921d854f4eef9fd8b4fd1087d55e6d4cb756084449eca2a",
            ["behavior:card:01192:if-there-are-no-side-schemes-in-condition-met"] = "3d13d81edc53e158abf872dc8c8e74e4c9adba3858c7c970141757ba0e1c8543",
            ["behavior:card:01193:surge"] = "edca9e95a76606fdde3cd9ee6c0c4bde34954a389d8f769511a75ce136da64b9",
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
            ["behavior:card:01157:killmonger-cannot-take-damage-from-black-panther"] = "350e3d8dde11170eb0429ed751e82b3a32dc47b7bdf1d3621b10c2b55f387c3d",
            ["behavior:card:01158:surge-after-card-resolves-reveal-1-additional"] = "8d08881366c3b959a3623666b49d69ca6fbacc0405e03efaf79859e7df44ee86",
            ["behavior:card:01158:give-villain-tough-status-card"] = "a34f93e750482cf2485d2c960d29c728e703b87725be5a60deaf1eb9fa0e5672",
            ["behavior:card:01159:discard-top-card-encounter-deck"] = "f3e669c03636d89d4768015bbac5706dfc8f5951fe9dbfe46880a4033db4d75c",
            ["behavior:card:01159:then-choose-either-deal-x-damage-your-choice-2"] = "eb3842ae85dda3be729ec1250f6461ef49ea7f60849efd6b80fc88e755a9e263",
            ["behavior:card:01159:x-is-1-more-than-number-boost"] = "87f83d492c49a8d7bd2d2a3b3105eafed60a6c682be496520fa9d79dfc4f446f",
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
            ["behavior:card:01161:place-additional-1-per-hero-threat-here"] = "2ab7e001ac2b589e682b7c7ea2a930eac2e686ca0b231e71bab7346db72ce4cf",
            ["behavior:card:01162:x-is-equal-titania-s-remaining-hit"] = "f3d2ff98f91b02ca3d8bf888c8c9abd18ee8a3cf23502f70a4eefbfdf32649a0",
            ["behavior:card:01164:titania-attacks-your-hero"] = "3ed24705eb9daa277a9425319afbceed5f4de39e6ff60fb9acc25ffeba5e6b06",
            ["behavior:card:01164:if-titania-did-not-attack-heal-all-condition-met"] = "73098044d76bb0c5e180d0ada9a8e682da4fb8bbdffdd627adac3be780a588e3",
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
            ["behavior:card:01166:each-player-places-random-card-from-their-one-player"] = "94683199505eaacb6679e10e6a86e5e6fe11d28b30d05f14c2c94526747f6d9f",
            ["behavior:card:01168:stun-your-hero"] = "e990255d5447ecee410372de1a44475cbebc27dd0df7130fdf366a28181d6e88",
            ["behavior:card:01168:if-vulture-is-in-play-card-gains-condition-met"] = "cb32e050196f699e35cd3b56596234efcc036bdb65fda13154d15af85221940a",
            ["behavior:card:01168:if-activation-deals-damage-friendly-character-stun-condition-met"] = "14e64b10c9517b2947c507976c545947da5bec0a856486db34529e06b4e1952b",
            ["behavior:card:01168:if-activation-deals-damage-friendly-character-stun-condition-not-met"] = "bd71d2a5eb5181ec84a0661cdfe21a25e07cdd0b86865b112cf5e2f374b6d427",
            ["behavior:card:01169:discard-1-card-at-random-from-each-one-player"] = "3ef0cdaf5ea44eba170721369d2d666da8d180bd6f2f342db52a2c5aa6ffc740",
            ["behavior:card:01169:discard-1-card-at-random-from-each-multiple-players"] = "4f32597cdce266f8b4b27ed58554aeba01997a7dc80bbbbae57fb4250146be87",
            ["behavior:card:01169:place-1-threat-on-main-scheme-for-zero"] = "89d0e084e0b6162d94df7b2cc8b309e2f50e9486deff9ee0aef6f0b8292fb995",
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
            ["behavior:card:01171:place-additional-1-per-hero-threat-here"] = "6abb9574f1b77dd951735202b47d6f0c5f90bd0fa005fa8849a6afc0486ef658",
            ["behavior:card:01172:retaliate-1-after-character-is-attacked-deal"] = "757b1a0ff6031fb2141e61679171f3c9b135b2420f27ad5eedeede951522fb52",
            ["behavior:card:01173:choose-either-deal-1-damage-your-hero-zero"] = "3b7edcd125a6937f2fdc857b33aa5c17b5e1cef264981f6425e110b611cd0eef",
            ["behavior:card:01173:choose-either-deal-1-damage-your-hero-choice-1"] = "4bc468dba9f6084cb12343117e54f9561e06bc950dd6d42a808027eae1eba347",
            ["behavior:card:01173:choose-either-deal-1-damage-your-hero-choice-2"] = "d9527ea1e441bef29a940122b3df941f762635963c3bf21b08a2af98ace20584",
            ["behavior:card:01173:if-villain-is-making-undefended-attack-choose-condition-met"] = "8c4c3b73b6e8ac429a41cf1ec5b0fec50ac24efe16d25781d11e98f2283c1e0d",
            ["behavior:card:01173:if-villain-is-making-undefended-attack-choose-condition-not-met"] = "3f861b7dcf4927701c77850984d52f1ae3f80dde15cfa347cabd5388fc9c4004",
            ["behavior:card:01174:each-player-discards-top-5-cards-their-one-player"] = "fb03d18e46c7435f10ac05ab6092ed802cfcd7ed61eb142a1ea97030cd7acf0c",
            ["behavior:card:01174:for-each-printed-energy-resource-player-discards-one"] = "97e6489089b5485bf8fcbae9a3e97b3ddc616e4b9791ea4f22fad6b186d9a43d",
            ["behavior:card:01174:for-each-printed-energy-resource-player-discards-multiple"] = "6bde285360661c493275530ed4fdc2a09f5de3a5f70aac4258d6c72a0c4f8bbc",
            ["behavior:card:01174:each-player-discards-top-5-cards-their-multiple-players"] = "7f994eabf72abb35274d3b7772e69d5547fe9bf8f3018bd0ec512ea16520b830",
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
            ["behavior:card:01176:place-additional-1per-hero-threat-here"] = "e5460a54718eb05a78d8f235c0ccd0a6b9f70f6db0f391ea0c053ec1f2bd449c",
            ["behavior:card:01177:after-yon-rogg-attacks-place-1-threat"] = "dbb859caad5a8b754a4a7c57d6310cab42e4816b25ca84b65646019314d43399",
            ["behavior:card:01178:surge"] = "1cde4b5b08a22b1f80f3e9af809910abea192c678befae855f0b579d57a7c8cf",
            ["behavior:card:01179:discard-each-energy-resource-from-your-hand"] = "ef4d45d9db5507d8e6dbe19ee999d3e827353c3b0d75cc39567f5b9624084e28",
            ["behavior:card:01179:if-you-discarded-no-cards-way-card-condition-met"] = "8b482c27587dc9d3b0b9645e4826bb0f8329fc28fb86d95667f8cadf32ea8312",
        };
        Assert.Equal(expected.Count, results.Count);
        foreach ((string obligation, string digest)in expected)
        {
            Assert.Equal(digest, results[obligation].Digest);
        }
    }
}

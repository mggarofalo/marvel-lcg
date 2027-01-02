using Marvel.Cards.Dsl;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Cards;

public sealed class AbilityEffectLoweringTests
{
    private static readonly AbilityLocation Location = new("01005", 0, "effect");

    [Fact]
    public void MainSchemeAdvancementNamesTheImplementedNextStageOperation()
    {
        Assert.Equal(new AbilityEffect.Fixed(AbilityFixedInstruction.AdvanceMainScheme),
            Lower("""{"advanceMainScheme":"next"}"""));
        var failure = Assert.Throws<AbilityException>(() => Lower(
            """{"advanceMainScheme":"last"}"""));
        Assert.Contains("effect/advanceMainScheme", failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"changeForm":{"player":"you","to":"alterEgo"}}""")]
    [InlineData("""{"heal":{"cards":"you","amount":1}}""")]
    [InlineData("""{"dealDamage":{"card":"you","amount":1}}""")]
    [InlineData("""{"generate":"E"}""")]
    [InlineData("""{"choose":{"chooser":"firstPlayer","options":[{"draw":{"player":"you","count":1}},{"heal":{"card":"you","amount":1}}]}}""")]
    [InlineData("""{"chooseCard":{"chooser":"chosenPlayer","from":"theVillain","effect":{"heal":{"card":"chosen","amount":1}}}}""")]
    public void UnimplementedSpellingsAreRejectedEvenInAnUnselectedBranch(string effect)
    {
        var failure = Assert.Throws<AbilityException>(() => Lower($$$"""
            {"if":{"test":{"inForm":{"player":"you","form":"hero"}},"else":{{{effect}}}}}
            """));
        Assert.Contains("effect/if/else/", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryCoreAbilityEffectLowersWithoutAWorld()
    {
        Assert.NotEmpty(AuthoredCards.Book.Abilities);
        foreach (var card in AuthoredCards.Book.Abilities.GroupBy(ability => ability.Card, StringComparer.Ordinal))
        {
            int ordinal = 0;
            foreach (var authored in card)
            {
                // Macros expand before lowering, as the book lowering does.
                var effect = AbilityMacroExpansion.Expand(authored, ordinal, AuthoredCards.Book.Macros).Ability.Effect;
                var ability = authored;
                Assert.IsAssignableFrom<AbilityEffect>(AbilityLowering.Effect(new AbilityValue.Map(
                    new Dictionary<string, AbilityValue>(StringComparer.Ordinal) { [effect.Kind] = effect.Argument }),
                    new AbilityLocation(ability.Card, ordinal++, "effect") { Areas = Marvel.Cards.Binding.AbilityAreaBinder.Unbound() }));
            }
        }
    }

    [Fact]
    public void FirstPlayerCardChoiceChangesOnlyTheAnsweringSeatDeclaration()
    {
        var original = Assert.IsType<AbilityEffect.ChooseCard>(Lower(
            """{"chooseCard":{"from":"theVillain","effect":{"heal":{"card":"chosen","amount":1}}}}"""));
        var firstPlayer = Assert.IsType<AbilityEffect.ChooseCard>(Lower(
            """{"chooseCard":{"chooser":"firstPlayer","from":"theVillain","effect":{"heal":{"card":"chosen","amount":1}}}}"""));

        Assert.False(original.FirstPlayerChooses);
        Assert.True(firstPlayer.FirstPlayerChooses);
        Assert.Equal(original.From, firstPlayer.From);
        Assert.Equal(original.Effect, firstPlayer.Effect);
    }

    [Fact]
    public void EveryCoreConstantEffectLowersWithoutAWorld()
    {
        var constants = AuthoredCards.Book.Abilities.Where(ability => ability.Trigger.Timing == AbilityType.Constant).ToList();
        Assert.NotEmpty(constants);
        foreach (var ability in constants)
        {
            // A macro use is expanded first, as the book lowering expands it.
            var effect = AbilityMacroExpansion.Expand(ability, 0, AuthoredCards.Book.Macros).Ability.Effect;
            Assert.IsAssignableFrom<AbilityEffect>(AbilityLowering.Effect(new AbilityValue.Map(
                new Dictionary<string, AbilityValue>(StringComparer.Ordinal) { [effect.Kind] = effect.Argument }),
                new AbilityLocation(ability.Card, 0, "effect")));
        }
    }

    [Fact]
    public void ModifierLoweringPreservesTheDistinctExistingAmountDefaults()
    {
        var constant = Assert.IsType<AbilityEffect.GrantField>(Lower(
            """{"grant":{"card":"you","keyword":"retaliate"}}"""));
        var lasting = Assert.IsType<AbilityEffect.GrantField>(Lower(
            """{"grantUntil":{"card":"you","keyword":"retaliate","until":"EndOfRound"}}"""));

        Assert.Equal(new AbilityNumber.Constant(1), constant.Amount);
        Assert.Null(constant.Lasts);
        Assert.Equal(new AbilityNumber.Constant(0), lasting.Amount);
        Assert.Equal(new AbilityGrantPeriod.Until(TimingPoints.EndOfRound), lasting.Lasts);
    }

    [Theory]
    [InlineData("attack", ActivityKind.Attack)]
    [InlineData("thwart", ActivityKind.Thwart)]
    [InlineData("activation", ActivityKind.Activation)]
    [Rule("rr:lasting-effects")]
    public void AGrantToACardDuringAnActivityLastsForThatKindOfActivity(string written, ActivityKind activity)
    {
        // rr:lasting-effects: a lasting effect "affects the game state for a specified duration
        // (such as 'until the end of the phase' or 'until the end of this attack')".
        var grant = Assert.IsType<AbilityEffect.GrantField>(Lower(
            $$$"""{"grant":{"card":"you","keyword":"attack","amount":2,"during":"{{{written}}}"}}"""));
        var trait = Assert.IsType<AbilityEffect.GrantTrait>(Lower(
            $$$"""{"grant":{"card":"you","trait":"AERIAL","during":"{{{written}}}"}}"""));

        Assert.Equal(new AbilityGrantPeriod.During(activity), grant.Lasts);
        Assert.Equal(new AbilityNumber.Constant(2), grant.Amount);
        Assert.Equal(new AbilityGrantPeriod.During(activity), trait.Lasts);
    }

    [Fact]
    public void DelayedStunHasAFutureRecipientRatherThanAnOrdinaryCardSelector()
    {
        Assert.Equal(new AbilityEffect.DelayedStun(ActivityKind.Attack), Lower(
            """{"delayUntil":{"condition":"WhenDamageDealt","during":"attack","effect":{"giveStatus":{"card":"damaged","status":"stunned"}}}}"""));
    }

    [Fact]
    public void AChoiceRetainsDescriptionsAndTypedBranches()
    {
        var choice = Assert.IsType<AbilityEffect.Choose>(Lower(
            """{"choose":{"descriptions":["Draw","Ready"],"options":[{"draw":{"player":"you","count":1}},{"ready":"you"}]}}"""));

        Assert.Collection(choice.Descriptions,
            first => Assert.Equal("Draw", first), second => Assert.Equal("Ready", second));
        Assert.Collection(choice.Options,
            first => Assert.Equal(new AbilityEffect.Draw(new AbilityPlayerSelection.OnePlayer(AbilityPlayer.You), 1), first),
            second => Assert.Equal(new AbilityEffect.CardAction(AbilityCardInstruction.Ready,
                new AbilityCardSelection.Bound(AbilityCardBinding.You)), second));
    }

    [Fact]
    public void AConditionalCanHaveOnlyAnElseBranch()
    {
        var conditional = Assert.IsType<AbilityEffect.Conditional>(Lower(
            """{"if":{"test":{"finalStep":"true"},"else":{"gainSurge":1}}}"""));

        Assert.Null(conditional.Then);
        Assert.Equal(new AbilityEffect.GainSurge(1), conditional.Else);
        Assert.Equal(new AbilityCondition.Flag(AbilityConditionFact.FinalStep), conditional.Test);
    }

    [Fact]
    [Rule("rr:attack-player-ability-type.2.1")]
    public void DamageInAnAttacksEffectIsThatAttacksDamage()
    {
        // "An ability labeled as an attack is considered a single attack, even if that attack
        // deals multiple instances of damage."
        var damage = Assert.IsType<AbilityEffect.Damage>(Lower(
            """{"dealDamage":{"cards":"chosen","amount":3}}"""));
        var power = Assert.IsType<AbilityEffect.Power>(Lower(
            """{"attack":{"target":"chosen","effect":{"dealDamage":{"cards":"chosen","amount":3}}}}"""));
        var attack = Assert.IsType<AbilityEffect.AttackDamage>(power.Effect);

        Assert.False(damage.AttackVerb);
        Assert.Empty(power.Grants);
        Assert.Equal(damage.Cards, attack.Cards);
        Assert.Equal(damage.Amount, attack.Amount);
    }

    [Fact]
    [Rule("rr:overkill.1")]
    [Rule("rr:piercing.1")]
    public void WhatAnAttackGainsLeavesItsEffectAndStaysWhereTestsAreRead()
    {
        // "If this attack defeats a minion..." and "Before this attack deals damage...": the
        // attack carries its keywords from its start, each under the test its text states.
        var power = Assert.IsType<AbilityEffect.Power>(Lower(
            """{"attack":{"target":"chosen","effect":{"seq":[{"grant":{"keyword":"piercing","during":"attack"}},{"if":{"test":{"atLeast":{"value":{"measure":{"of":"paid","resource":"physical"}},"count":1}},"then":{"grant":{"keyword":"overkill","during":"attack"}}}},{"dealDamage":{"cards":"chosen","amount":3}}]}}}"""));

        Assert.IsType<AbilityEffect.AttackDamage>(power.Effect);
        Assert.Equal(new AbilityActivityEffect.Grant(ActivityKind.Attack, "piercing"), power.Grants[0]);
        var conditional = Assert.IsType<AbilityEffect.Conditional>(power.Grants[1]);
        Assert.Equal(new AbilityActivityEffect.Grant(ActivityKind.Attack, "overkill"), conditional.Then);
        Assert.Null(conditional.Else);
        // The payment a lifted test reads is still found by what walks the program.
        Assert.Equal(['R'], Marvel.Cards.Run.AbilityEffectStructure.PaidResourceQueries(power));
    }

    [Fact]
    [Rule("rr:attack-player-ability-type.5")]
    public void DamageWrittenToYouInAnAttacksEffectStaysOrdinaryDamage()
    {
        // The attacker "is considered to have attacked each of those enemies": an attack's
        // damage is dealt to enemies, and the word you names none.
        var power = Assert.IsType<AbilityEffect.Power>(Lower(
            """{"attack":{"target":"chosen","effect":{"seq":[{"dealDamage":{"cards":"chosen","amount":3}},{"dealDamage":{"cards":"you","amount":1,"ignoresTough":1}}]}}}"""));
        var steps = Assert.IsType<AbilityEffect.Sequence>(power.Effect).Effects;

        Assert.IsType<AbilityEffect.AttackDamage>(steps[0]);
        Assert.True(Assert.IsType<AbilityEffect.Damage>(steps[1]).IgnoresTough);
    }

    [Fact]
    [Rule("rr:cost.12")]
    public void DamageACardSaysIsTakenIsMarkedTaken()
    {
        // rr:cost.12 tells taking damage from dealing it (rr:cost.11); ruling e4fb5b0b155bb23f
        // applies the difference to an option of an effect.
        var taken = Assert.IsType<AbilityEffect.Damage>(Lower("""{"takeDamage":{"cards":"you","amount":2}}"""));
        var dealt = Assert.IsType<AbilityEffect.Damage>(Lower("""{"dealDamage":{"cards":"you","amount":2}}"""));

        Assert.True(taken.Taken);
        Assert.False(dealt.Taken);
        Assert.Equal(dealt, taken with { Taken = false });
    }

    [Theory]
    [InlineData("attack")]
    [InlineData("ignoresTough")]
    [InlineData("maximum")]
    public void TakenDamageNamesWhoTakesItAndHowMuchAndNothingElse(string slot)
    {
        var failure = Assert.Throws<AbilityException>(() => Lower(
            "{\"takeDamage\":{\"cards\":\"you\",\"amount\":2,\"" + slot + "\":1}}"));

        Assert.Contains($"unknown argument '{slot}'", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TakenDamageInAnAttacksEffectIsNotTheAttacksDamage()
    {
        var power = Assert.IsType<AbilityEffect.Power>(Lower(
            """{"attack":{"target":"chosen","effect":{"seq":[{"dealDamage":{"cards":"chosen","amount":3}},{"takeDamage":{"cards":"you","amount":1}}]}}}"""));

        Assert.True(Assert.IsType<AbilityEffect.Damage>(Assert.IsType<AbilityEffect.Sequence>(power.Effect).Effects[1]).Taken);
    }

    [Fact]
    public void DamageInAThwartsEffectStaysOrdinaryDamage()
    {
        var power = Assert.IsType<AbilityEffect.Power>(Lower(
            """{"thwart":{"target":"chosen","effect":{"seq":[{"removeThreat":{"scheme":"chosen","amount":1}},{"dealDamage":{"cards":"theVillain","amount":3}}]}}}"""));

        Assert.IsType<AbilityEffect.Damage>(Assert.IsType<AbilityEffect.Sequence>(power.Effect).Effects[1]);
    }

    [Fact]
    public void PreventionNamesTheSupportedOccurrenceRelation()
    {
        Assert.Equal(new AbilityEffect.PreventDamage(new AbilityNumber.Constant(long.MaxValue)),
            Lower("""{"preventDamage":"trigger.target"}"""));
        Assert.Equal(new AbilityEffect.PreventDamage(new AbilityNumber.Constant(3)),
            Lower("""{"preventDamage":{"card":"trigger.target","amount":3}}"""));
        var failure = Assert.Throws<AbilityException>(() => Lower(
            """{"preventDamage":{"card":"chosen","amount":3}}"""));
        Assert.Contains("expected 'trigger.target'", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DependentEffectsKeepTheirResultRequirement()
    {
        var then = Assert.IsType<AbilityEffect.Dependent>(Lower(
            """{"then":{"effect":{"ready":"you"},"then":{"draw":{"player":"you","count":1}}}}"""));
        var otherwise = Assert.IsType<AbilityEffect.Dependent>(Lower(
            """{"otherwise":{"effect":{"ready":"you"},"otherwise":{"draw":{"player":"you","count":1}}}}"""));

        Assert.True(then.OnFull);
        Assert.False(otherwise.OnFull);
        Assert.Equal(then.Effect, otherwise.Effect);
        Assert.Equal(then.Continuation, otherwise.Continuation);
    }

    [Theory]
    [InlineData("{\"choose\":{\"options\":[{\"ready\":\"you\"}]}}", "at least two")]
    [InlineData("{\"choose\":{\"descriptions\":[\"Only one\"],\"options\":[{\"ready\":\"you\"},{\"exhaust\":\"you\"}]}}", "one description per option")]
    [InlineData("{\"if\":{\"test\":{\"finalStep\":\"true\"},\"then\":{\"ready\":\"you\"},\"else\":{\"unknown\":1}}}", "if/else/unknown")]
    [InlineData("{\"draw\":{\"player\":\"you\",\"count\":1,\"ignoreDeck\":1}}", "draw/ignoreDeck")]
    [InlineData("{\"draw\":{\"player\":\"you\",\"count\":-1}}", "nonnegative engine-sized count")]
    [InlineData("{\"dealDamage\":{\"cards\":\"you\",\"amount\":1,\"simultaneous\":1}}", "dealDamage/simultaneous")]
    [InlineData("{\"dealAttackDamage\":{\"cards\":\"you\",\"amount\":1}}", "'dealAttackDamage' is not a supported effect operation")]
    [InlineData("{\"dealDamage\":{\"cards\":\"you\",\"total\":3}}", "dealDamage/total")]
    [InlineData("{\"dealDamage\":{\"cards\":\"you\",\"amount\":1,\"overkill\":1}}", "dealDamage/overkill")]
    [InlineData("{\"giveStatus\":{\"card\":\"you\",\"status\":\"togh\"}}", "supported status")]
    [InlineData("{\"changeForm\":{\"player\":\"you\",\"to\":\"bird\"}}", "supported form")]
    [InlineData("{\"placeAccelerationToken\":4}", "expected the marker 1")]
    [InlineData("{\"spend\":\"mental\"}", "'spend' stands before the arrow or as an option of 'choose'")]
    [InlineData("{\"seq\":[{\"spend\":{\"count\":1}},{\"ready\":\"you\"}]}", "'spend' stands before the arrow or as an option of 'choose'")]
    [InlineData("{\"choose\":{\"options\":[{\"spend\":{\"printed\":\"mental\"}},{\"ready\":\"you\"}]}}", "a spend option names its types or a count of any type")]
    [InlineData("{\"choose\":{\"options\":[{\"spend\":{\"count\":2,\"distinct\":1}},{\"ready\":\"you\"}]}}", "a spend option names its types or a count of any type")]
    [InlineData("{\"choose\":{\"options\":[{\"spend\":{\"count\":\"anyNumber\",\"resource\":\"energy\"}},{\"ready\":\"you\"}]}}", "a spend option names its types or a count of any type")]
    [InlineData("{\"removeThreat\":{\"scheme\":\"this\",\"amount\":1,\"ignoresCrisis\":\"true\"}}", "removeThreat/ignoresCrisis")]
    [InlineData("{\"grant\":{\"card\":\"you\",\"keyword\":\"togh\"}}", "modifier implemented by the engine")]
    [InlineData("{\"grant\":{\"card\":\"you\",\"keyword\":\"attack\",\"trait\":\"AERIAL\"}}", "exactly one")]
    [InlineData("{\"grant\":{\"card\":\"you\",\"trait\":\"AERIAL\",\"amount\":1}}", "no numeric amount")]
    [InlineData("{\"grantUntil\":{\"card\":\"you\",\"keyword\":\"attack\",\"until\":\"Eventually\"}}", "supported timing point")]
    [InlineData("{\"grant\":{\"keyword\":\"overkill\",\"during\":\"defense\"}}", "is not an activity an effect lasts during")]
    [InlineData("{\"grant\":{\"keyword\":\"overkill\",\"during\":\"thwart\"}}", "only an attack gains a keyword")]
    [InlineData("{\"grant\":{\"keyword\":\"overkill\",\"during\":\"activation\"}}", "only an attack gains a keyword")]
    [InlineData("{\"grant\":{\"card\":\"you\",\"keyword\":\"overkill\",\"during\":\"attack\"}}", "is gained by the attack, not by a card")]
    [InlineData("{\"grant\":{\"card\":\"you\",\"keyword\":\"attack\",\"amount\":1,\"during\":\"defense\"}}", "is not an activity an effect lasts during")]
    [InlineData("{\"grant\":{\"card\":\"you\",\"keyword\":\"attack\",\"amount\":1,\"during\":\"attack\",\"attackScope\":\"basic\"}}", "grant/attackScope")]
    [InlineData("{\"grant\":{\"card\":\"you\",\"trait\":\"AERIAL\",\"amount\":1,\"during\":\"attack\"}}", "no numeric amount")]
    [InlineData("{\"grant\":{\"card\":\"you\",\"keyword\":\"togh\",\"during\":\"thwart\"}}", "modifier implemented by the engine")]
    [InlineData("{\"grantUntil\":{\"card\":\"you\",\"keyword\":\"attack\",\"until\":\"EndOfAttack\"}}", "supported timing point")]
    [InlineData("{\"grantUntil\":{\"card\":\"you\",\"keyword\":\"attack\",\"until\":\"EndOfActivation\"}}", "supported timing point")]
    [InlineData("{\"delayUntil\":{\"condition\":\"WhenDamageDealt\",\"during\":\"soon\",\"effect\":{\"giveStatus\":{\"card\":\"damaged\",\"status\":\"stunned\"}}}}", "is not an activity an effect lasts during")]
    [InlineData("{\"delayUntil\":{\"condition\":\"WhenDamageDealt\",\"within\":\"attack\",\"effect\":{\"giveStatus\":{\"card\":\"damaged\",\"status\":\"stunned\"}}}}", "delayUntil/within")]
    [InlineData("{\"grant\":{\"keyword\":\"overkill\",\"amount\":1,\"during\":\"attack\"}}", "takes one keyword and nothing else")]
    [InlineData("{\"grant\":{\"trait\":\"AERIAL\",\"during\":\"attack\"}}", "takes one keyword and nothing else")]
    [InlineData("{\"grant\":{\"keyword\":\"attack\",\"during\":\"attack\"}}", "is not a keyword an attack gains")]
    [InlineData("{\"grant\":{\"keyword\":\"stalwart\",\"during\":\"attack\"}}", "is not a keyword an attack gains")]
    [InlineData("{\"grantUntil\":{\"card\":\"you\",\"keyword\":\"overkill\",\"until\":\"EndOfTurn\",\"during\":\"attack\"}}", "grantUntil/during")]
    [InlineData("{\"attack\":{\"target\":\"chosen\",\"effect\":{\"seq\":[{\"dealDamage\":{\"cards\":\"chosen\",\"amount\":1}},{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}}]}}}", "must lead its effect")]
    [InlineData("{\"attack\":{\"target\":\"chosen\",\"effect\":{\"seq\":[{\"if\":{\"test\":{\"finalStep\":\"true\"},\"then\":{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}},\"else\":{\"dealDamage\":{\"cards\":\"chosen\",\"amount\":1}}}},{\"dealDamage\":{\"cards\":\"chosen\",\"amount\":1}}]}}}", "must lead its effect")]
    [InlineData("{\"attack\":{\"target\":\"chosen\",\"effect\":{\"seq\":[{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}},{\"choose\":{\"options\":[{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}},{\"dealDamage\":{\"cards\":\"chosen\",\"amount\":1}}]}}]}}}", "must lead its effect")]
    [InlineData("{\"attack\":{\"target\":\"chosen\",\"effect\":{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}}}}", "must do something besides what the attack gains")]
    [InlineData("{\"attack\":{\"target\":\"chosen\",\"effect\":{\"seq\":[{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}},{\"if\":{\"test\":{\"finalStep\":\"true\"},\"then\":{\"grant\":{\"keyword\":\"overkill\",\"during\":\"attack\"}}}}]}}}", "must do something besides what the attack gains")]
    [InlineData("{\"attack\":{\"target\":\"chosen\",\"effect\":{\"dealDamage\":{\"cards\":\"chosen\",\"amount\":1,\"maximum\":1}}}}", "dealDamage/maximum")]
    [InlineData("{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"seq\":[{\"grant\":{\"ignores\":\"guard\",\"during\":\"thwart\"}},{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}}]}}}", "'guard' is not something this thwart can ignore")]
    [InlineData("{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"seq\":[{\"grant\":{\"ignores\":\"crisis\",\"during\":\"attack\"}},{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}}]}}}", "'crisis' is not something this attack can ignore")]
    [InlineData("{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"seq\":[{\"grant\":{\"ignores\":\"crisis\",\"during\":\"activation\"}},{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}}]}}}", "'crisis' is not something this activation can ignore")]
    [InlineData("{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"seq\":[{\"grant\":{\"ignores\":[],\"during\":\"thwart\"}},{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}}]}}}", "at least one thing to ignore")]
    [InlineData("{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"seq\":[{\"grant\":{\"ignores\":[\"crisis\",\"crisis\"],\"during\":\"thwart\"}},{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}}]}}}", "the same thing is ignored twice")]
    [InlineData("{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"seq\":[{\"grant\":{\"ignores\":\"crisis\",\"during\":\"thwart\",\"card\":\"you\"}},{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}}]}}}", "'ignores' and 'during' and nothing else")]
    [InlineData("{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"seq\":[{\"grant\":{\"ignores\":\"crisis\",\"during\":\"thwart\",\"keyword\":\"thwart\"}},{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}}]}}}", "'ignores' and 'during' and nothing else")]
    [InlineData("{\"grant\":{\"ignores\":\"crisis\",\"during\":\"thwart\"}}", "must lead that thwart's effect")]
    [InlineData("{\"attack\":{\"target\":\"chosen\",\"effect\":{\"seq\":[{\"grant\":{\"ignores\":\"crisis\",\"during\":\"thwart\"}},{\"dealDamage\":{\"cards\":\"chosen\",\"amount\":1}}]}}}", "must lead that thwart's effect")]
    [InlineData("{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"seq\":[{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}},{\"grant\":{\"ignores\":\"crisis\",\"during\":\"thwart\"}}]}}}", "what a thwart ignores must lead its effect")]
    [InlineData("{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"seq\":[{\"if\":{\"test\":{\"finalStep\":\"true\"},\"then\":{\"grant\":{\"ignores\":\"crisis\",\"during\":\"thwart\"}},\"else\":{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}}}},{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}}]}}}", "what a thwart ignores must lead its effect")]
    [InlineData("{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"seq\":[{\"grant\":{\"ignores\":\"crisis\",\"during\":\"thwart\"}},{\"choose\":{\"options\":[{\"grant\":{\"ignores\":\"patrol\",\"during\":\"thwart\"}},{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}}]}}]}}}", "what a thwart ignores must lead its effect")]
    [InlineData("{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"grant\":{\"ignores\":\"crisis\",\"during\":\"thwart\"}}}}", "must do something besides what the thwart ignores")]
    [InlineData("{\"grant\":{\"ignores\":\"crisis\"}}", "what a card ignores is granted to one card")]
    [InlineData("{\"thwart\":{\"target\":{\"select\":{\"kind\":[\"mainScheme\",\"sideScheme\"]}},\"as\":\"swept\",\"effect\":{\"seq\":[{\"grant\":{\"ignores\":\"crisis\",\"during\":\"thwart\"}},{\"removeThreat\":{\"scheme\":{\"bound\":\"swept\"},\"amount\":2}}]}}}", "a thwart of several schemes cannot say what it ignores")]
    [InlineData("{\"legalPractice\":{\"schemes\":{\"select\":{\"kind\":[\"mainScheme\",\"sideScheme\"]}},\"power\":{\"thwart\":{\"target\":\"chosen\",\"as\":\"picked\",\"effect\":{\"seq\":[{\"grant\":{\"ignores\":\"crisis\",\"during\":\"thwart\"}},{\"removeThreat\":{\"scheme\":{\"bound\":\"picked\"},\"amount\":2}}]}}}}}", "a thwart of several schemes cannot say what it ignores")]
    [InlineData("{\"thwartSchemes\":{\"schemes\":{\"select\":{\"kind\":[\"mainScheme\",\"sideScheme\"]}},\"power\":{\"thwart\":{\"target\":\"chosen\",\"effect\":{\"removeThreat\":{\"scheme\":\"chosen\",\"amount\":2}}}}}}", "'thwartSchemes' is not a supported effect operation")]
    [InlineData("{\"distributeThreat\":{\"schemes\":{\"select\":{\"kind\":[\"mainScheme\",\"sideScheme\"]}},\"amount\":3}}", "'distributeThreat' is not a supported effect operation")]
    [InlineData("{\"removeThreat\":{\"scheme\":{\"query\":\"powerTargets\"},\"amount\":2}}", "'powerTargets' is not a card query")]
    [InlineData("{\"thwart\":{\"target\":\"theMainScheme\",\"as\":\"aimed\",\"effect\":{\"removeThreat\":{\"scheme\":{\"bound\":\"aimed\"},\"amount\":2}}}}", "a power aimed at one card reads it as 'chosen'")]
    [InlineData("{\"thwart\":{\"target\":{\"select\":{\"kind\":[\"mainScheme\",\"sideScheme\"]}},\"effect\":{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":2}}}}", "names its targets with 'as'")]
    [InlineData("{\"thwart\":{\"target\":{\"select\":{\"kind\":[\"mainScheme\",\"sideScheme\"]}},\"as\":\"swept\",\"effect\":{\"seq\":[{\"removeThreat\":{\"scheme\":{\"bound\":\"swept\"},\"amount\":1}},{\"removeThreat\":{\"scheme\":\"chosen\",\"amount\":1}}]}}}", "read its name, not 'chosen'")]
    [InlineData("{\"thwart\":{\"target\":{\"select\":{\"kind\":[\"mainScheme\",\"sideScheme\"]}},\"as\":\"swept\",\"count\":2,\"effect\":{\"removeThreat\":{\"scheme\":{\"bound\":\"swept\"},\"amount\":1}}}}", "thwart/count")]
    [InlineData("{\"attack\":{\"target\":\"chosen\",\"count\":2,\"effect\":{\"dealDamage\":{\"cards\":\"chosen\",\"amount\":1}}}}", "only an attack aimed at a selection counts its targets")]
    [InlineData("{\"attack\":{\"target\":\"chosen\",\"effect\":{\"dealDamage\":{\"cards\":{\"select\":{\"kind\":\"ally\"}},\"amount\":1}}}}", "an attack's damage is dealt to enemies; this selection keeps none")]
    [InlineData("{\"thwart\":{\"target\":{\"select\":{\"kind\":[\"mainScheme\",\"sideScheme\"]}},\"as\":\"eased\",\"effect\":{\"seq\":[{\"removeThreat\":{\"scheme\":{\"bound\":\"eased\"},\"total\":3}},{\"draw\":{\"player\":\"you\",\"count\":1}}]}}}", "a total is divided by the one instruction")]
    [InlineData("{\"attack\":{\"target\":\"chosen\",\"effect\":{\"dealDamage\":{\"cards\":\"chosen\",\"amount\":1,\"ignoresTough\":1}}}}", "dealDamage/ignoresTough")]
    [InlineData("{\"preventDamageWhile\":{\"card\":\"chosen\",\"condition\":{\"finalStep\":\"true\"}}}", "expected 'this'")]
    [InlineData("{\"delayUntil\":{\"condition\":\"WhenRoundEnds\",\"during\":\"attack\",\"effect\":{\"discard\":\"this\"}}}", "does not implement a separate bound")]
    public void InvalidEffectPropertiesFailBeforeChoosingAPath(string json, string expected)
    {
        var failure = Assert.Throws<AbilityException>(() => Lower(json));

        Assert.Contains("'01005' ability 0 at 'effect/", failure.Message, StringComparison.Ordinal);
        Assert.Contains(expected, failure.Message, StringComparison.Ordinal);
    }

    private static AbilityEffect Lower(string json)
    {
        var effect = AbilityCatalog.Parse($$$"""
            {"cards":[{"card":"01005","abilities":[{
              "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
              "effect":{{{json}}}
            }]}]}
            """).Abilities[0].Effect;
        return AbilityLowering.Effect(new AbilityValue.Map(
            new Dictionary<string, AbilityValue>(StringComparer.Ordinal) { [effect.Kind] = effect.Argument }), Location);
    }
}

using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>The areas an effect declares include those the rules move as its consequence.</summary>
/// <remarks>
/// Each program runs on a canonical soundness scene as Black Cat's Action. The harness's
/// <c>areas</c> property checks the declaration against what the engine then changed; these
/// tests pin the rule behind each consequence and the board on which it does not apply.
/// </remarks>
public sealed class AreaDeclarationTests
{
    [Fact]
    [Rule("rr:hit-points.3")]
    public void DamageThatDefeatsAnAllyDeclaresTheAreaItLeaves()
    {
        // "An ally or minion with zero or fewer remaining hit points is defeated and placed
        // in the appropriate discard pile." Black Cat has 1 damage in worn and 2 hit points.
        Assert.Contains(DeckType.AlliesArea, Declared("worn", "{\"dealDamage\":{\"cards\":\"this\",\"amount\":1}}"));
        Assert.DoesNotContain(DeckType.AlliesArea, Declared("dealt", "{\"dealDamage\":{\"cards\":\"this\",\"amount\":1}}"));
    }

    [Fact]
    [Rule("rr:hit-points.3")]
    [Rule("rr:choose-game-element.1")]
    public void AChoiceDeclaresWhatItsBodyWritesForTheCardItMayChoose()
    {
        // The body resolves on the answer, so the choice declares what the body would write
        // for any card it may choose: in worn, choosing Black Cat defeats her.
        const string choice = "{\"chooseCard\":{\"from\":{\"select\":{\"kind\":\"ally\"}},"
            + "\"effect\":{\"dealDamage\":{\"cards\":\"chosen\",\"amount\":1}}}}";
        Assert.Contains(DeckType.AlliesArea, Declared("worn", choice));
        Assert.DoesNotContain(DeckType.AlliesArea, Declared("dealt", choice));
    }

    [Fact]
    [Rule("rr:choose-game-element.1")]
    public void AChoiceAfterAStepDeclaresWhatItsBodyWritesForTheCardsThatStepLeaves()
    {
        // "The player resolving the ability that uses the word "choose" is the player who makes
        // the choice", among the cards in play when the choice resolves. Black Cat is the only
        // ally in play; once she has gone to hand no ally is left to discard.
        const string choice = "{\"chooseCard\":{\"from\":{\"select\":{\"kind\":\"ally\"}},\"effect\":{\"discard\":\"chosen\"}}}";
        const string leave = "{\"moveCard\":{\"card\":\"this\",\"to\":\"ownerHand\"}}";
        Assert.Contains(DeckType.DiscardPile, Declared("dealt", choice));
        Assert.DoesNotContain(DeckType.DiscardPile, Declared("dealt", "{\"seq\":[" + leave + "," + choice + "]}"));
    }

    [Theory]
    [Rule("rr:status-cards")]
    [InlineData("{\"giveStatus\":{\"card\":\"this\",\"status\":\"stunned\"}}")]
    [InlineData("{\"replaceStatus\":{\"card\":\"this\",\"status\":\"tough\"}}")]
    [InlineData("{\"removeStatuses\":{\"cards\":\"this\",\"statuses\":[\"stunned\"]}}")]
    public void AnEffectThatGivesOrTakesAStatusDeclaresWhereStatusCardsAre(string effect)
    {
        // "When a character is given a status card, take a status card of the specified type
        // from the pool and place it on that character." The engine makes it in the status area
        // and puts a discarded one in the removed-from-game area; where it keeps them is ours.
        var declared = Declared("dealt", effect);

        Assert.Contains(DeckType.StatusArea, declared);
        Assert.Contains(DeckType.RemovedArea, declared);
        Assert.DoesNotContain(DeckType.AlliesArea, declared);
    }

    [Fact]
    public void ACardPutIntoPlayDeclaresWhatItsOwnResponseMayWrite()
    {
        // An ally in hand on the dealt scene answers its own entry with a response, which
        // resolves before the ability resumes (docs/timing.md) and gives a status card. That is
        // another ability's effect, so the entry declares that it may write any area; which
        // abilities count is ours.
        const string entry = "{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourHand\",\"kind\":\"ally\"}},"
            + "\"effect\":{\"putIntoPlay\":{\"card\":\"chosen\",\"where\":\"yourPlayArea\"}}}}";
        var cells = SoundnessProbe.Run(new SoundnessProgram("chooseCard({handAlly},putIntoPlay)", entry, Depth: 2));

        Assert.Contains(DeckType.StatusArea, Declared("dealt", entry));
        Assert.Equal(SoundnessOutcome.Ran, cells.Single(cell => cell.Scene == "dealt").Outcome);
        Assert.All(cells, cell => Assert.Empty(cell.Failures));
    }

    [Fact]
    [Rule("rr:hit-points.3")]
    public void AChoiceOfOptionsDeclaresWhatAnyOptionWrites()
    {
        // Which option the player takes is not known before the choice.
        const string choice = "{\"choose\":{\"options\":[{\"exhaust\":\"this\"},"
            + "{\"dealDamage\":{\"cards\":\"this\",\"amount\":1}}]}}";
        Assert.Contains(DeckType.AlliesArea, Declared("worn", choice));
        Assert.DoesNotContain(DeckType.AlliesArea, Declared("dealt", choice));
    }

    [Fact]
    [Rule("rr:player-deck.1")]
    public void ADrawThatEmptiesTheDeckDeclaresItsReset()
    {
        // "If a player deck empties, the player shuffles their discard pile to make a new
        // deck. That player immediately deals themself one facedown encounter card." spent
        // leaves one card in the deck; dealt leaves the rest of the deck after the deal.
        const string draw = "{\"draw\":{\"player\":\"you\",\"count\":1}}";
        var spent = Declared("spent", draw);
        Assert.Contains(DeckType.DiscardPile, spent);
        Assert.Contains(DeckType.DealtEncounterCardsDeck, spent);
        Assert.DoesNotContain(DeckType.DiscardPile, Declared("dealt", draw));
    }

    [Fact]
    [Rule("rr:reveal")]
    public void AnEncounterRevealDeclaresWhereTheRevealedCardEntersPlay()
    {
        // A revealed side scheme, minion, environment or obligation enters play by its
        // type, and its When Revealed abilities resolve; the card stays hidden until taken.
        var declared = Declared("dealt", "{\"reveal\":{\"topOf\":\"encounterDeck\"}}");
        Assert.Contains(DeckType.SideSchemesArea, declared);
        Assert.Contains(DeckType.EngagedEnemiesArea, declared);
    }

    [Fact]
    [Rule("rr:leaves-play.1")]
    public void ACardAttachedInPlayCanStillBeMovedOutOfPlay()
    {
        // Attaching keeps the card in play, so it is not "a new copy" and a later step
        // still moves it.
        var declared = Declared("dealt", "{\"seq\":[{\"moveCard\":{\"card\":\"this\",\"to\":{\"attachedTo\":\"you\"}}},"
            + "{\"moveCard\":{\"card\":\"this\",\"to\":\"removedFromGame\"}}]}");
        Assert.Contains(DeckType.RemovedArea, declared);
    }

    [Theory]
    [InlineData("{\"discardHandOfKind\":\"event\"}", DeckType.HandsArea, DeckType.DiscardPile)]
    [InlineData("{\"discardHandWithResource\":\"energy\"}", DeckType.HandsArea, DeckType.DiscardPile)]
    [InlineData("{\"chooseDiscardToShuffle\":{\"max\":3}}", DeckType.DiscardPile, DeckType.PlayerDeck)]
    [InlineData("{\"chooseTopForHand\":{\"count\":3}}", DeckType.PlayerDeck, DeckType.DiscardPile)]
    [InlineData("{\"choose\":{\"options\":[{\"spend\":\"physical\"},{\"moveCard\":{\"cards\":\"this\","
        + "\"to\":\"encounterDeck\",\"position\":\"shuffled\"}}]}}", DeckType.AlliesArea, DeckType.EncounterDeck)]
    [InlineData("{\"choose\":{\"options\":[{\"spend\":\"physical\"},{\"draw\":{\"player\":\"you\",\"count\":1}}]}}", DeckType.HandsArea, DeckType.DiscardPile)]
    public void AnEffectThatMovesCardsDeclaresWhereFromAndWhereTo(string effect, DeckType from, DeckType to)
    {
        var declared = Declared("dealt", effect);
        Assert.Contains(from, declared);
        Assert.Contains(to, declared);
    }

    // Records whose moves depend on card text or an outcome known only once they resolve.
    public static TheoryData<string> UnknowableWrites() =>
    [
        nameof(AbilityCardPlayEffect.PlayFromHand), nameof(AbilityEffect.ActivateEnemies),
        nameof(AbilityEffect.GainSurge),
        nameof(AbilityEffect.ReleaseBeneath), nameof(AbilityEffect.DiscardInvocation),
        nameof(AbilityEffect.ReturnInvocation), nameof(AbilityEffect.InitializeAuxiliaryDeck),
        .. new[]
        {
            AbilityFixedInstruction.CaptureKangStageTwoDefeat, AbilityFixedInstruction.CaptureKangLocalCompletion,
            AbilityFixedInstruction.SplitKangStageTwo, AbilityFixedInstruction.RevealKangStageThree,
            AbilityFixedInstruction.PutKangNemesesIntoPlay, AbilityFixedInstruction.AdvanceMainScheme,
            AbilityFixedInstruction.MakeTheCall, AbilityFixedInstruction.PlaySharedHeroTraitCard,
            AbilityFixedInstruction.PlayIgnoringResourceCost, AbilityFixedInstruction.AlsoAttackEachOtherHero,
            AbilityFixedInstruction.ReflectAttackDamage, AbilityFixedInstruction.MakeAttackIndirect,
            AbilityFixedInstruction.UseAttackForThwart, AbilityFixedInstruction.IncreaseBoostCount,
            AbilityFixedInstruction.CountDiscardedInstead,
        }.Select(instruction => instruction.ToString()),
    ];

    [Theory]
    [MemberData(nameof(UnknowableWrites))]
    public void AnEffectWhoseMovesAreNotKnownBeforeItResolvesMayChangeEveryArea(string record)
    {
        var declared = DeclaredFor(Record(record));
        Assert.Equal(Enum.GetValues<DeckType>().Order(), declared.Order());
    }

    [Fact]
    public void AnAttachmentLeavesItsAreaForTheUpgradesArea()
    {
        var declared = DeclaredFor(new AbilityEffect.CardAction(AbilityCardInstruction.AttachTo,
            new AbilityCardSelection.Bound(AbilityCardBinding.You)));
        Assert.Contains(DeckType.AlliesArea, declared);
        Assert.Contains(DeckType.UpgradesArea, declared);
    }

    [Fact]
    public void ReplacingAnEnvironmentDiscardsTheOthers()
    {
        var declared = DeclaredFor(new AbilityEffect.Fixed(AbilityFixedInstruction.DiscardOtherEnvironments));
        Assert.Contains(DeckType.EnvironmentArea, declared);
        Assert.Contains(DeckType.EncounterDiscardPile, declared);
    }

    [Fact]
    public void AFixedInstructionThatMovesNoCardDeclaresNothing()
    {
        // Prevention only takes changes away, so it may answer no area.
        Assert.Empty(DeclaredFor(new AbilityEffect.Fixed(AbilityFixedInstruction.PreventAttackDamage)));
    }

    private static AbilityEffect Record(string name) => name switch
    {
        nameof(AbilityCardPlayEffect.PlayFromHand) => new AbilityCardPlayEffect.PlayFromHand(0, Optional: false),
        nameof(AbilityEffect.ActivateEnemies) => new AbilityEffect.ActivateEnemies(true,
            new AbilityCardSelection.Query(AbilityCardQuery.Villain), null, false, false, false),
        nameof(AbilityEffect.GainSurge) => new AbilityEffect.GainSurge(1),
        nameof(AbilityEffect.ReleaseBeneath) => new AbilityEffect.ReleaseBeneath(RemoveHost: false),
        nameof(AbilityEffect.DiscardInvocation) => new AbilityEffect.DiscardInvocation(),
        nameof(AbilityEffect.ReturnInvocation) => new AbilityEffect.ReturnInvocation(),
        nameof(AbilityEffect.InitializeAuxiliaryDeck) => new AbilityEffect.InitializeAuxiliaryDeck(
            AuxiliaryDeckKind.ExperimentalWeapons, new AbilityCardSelection.Bound(AbilityCardBinding.This)),
        _ => new AbilityEffect.Fixed(Enum.Parse<AbilityFixedInstruction>(name)),
    };

    private static IReadOnlySet<DeckType> DeclaredFor(AbilityEffect effect)
    {
        var program = AuthoredCards.Program;
        var runner = new AbilityRunner(program);
        var failures = new List<SoundnessFailure>();
        var declared = SoundnessAreaDeclaration.Declared(SoundnessScenes.Deal("dealt", runner), program, runner, effect, failures);
        Assert.Empty(failures);
        return Assert.IsAssignableFrom<IReadOnlySet<DeckType>>(declared);
    }

    private static IReadOnlySet<DeckType> Declared(string scene, string effect)
    {
        var program = SoundnessBook.Program(effect);
        var runner = new AbilityRunner(program);
        var failures = new List<SoundnessFailure>();
        var declared = SoundnessAreaDeclaration.Declared(SoundnessScenes.Deal(scene, runner), program, runner,
            program.On(SoundnessBook.Mover)[0].Effect, failures);
        Assert.Empty(failures);
        return Assert.IsAssignableFrom<IReadOnlySet<DeckType>>(declared);
    }
}

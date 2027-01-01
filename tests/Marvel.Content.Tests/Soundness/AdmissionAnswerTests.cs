using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Effects whose admission answer comes from a rule, checked on the canonical soundness scenes.</summary>
/// <remarks>
/// <c>dealt</c> is the deal itself, <c>worn</c> adds damage, and <c>spent</c> leaves one card in each
/// deck and none in hand (see <see cref="SoundnessScenes"/>). No scene puts a soundness counter anywhere.
/// </remarks>
public sealed class AdmissionAnswerTests
{
    private static Dictionary<string, SoundnessCell> Cells(string leaf) =>
        SoundnessProbe.Run(SoundnessGrammar.Leaves().Single(program => program.Name == leaf))
            .ToDictionary(cell => cell.Scene, StringComparer.Ordinal);

    private static void AssertOffered(string leaf, SoundnessOutcome dealt, SoundnessOutcome spent)
    {
        var cells = Cells(leaf);
        Assert.Equal(dealt, cells["dealt"].Outcome);
        Assert.Equal(spent, cells["spent"].Outcome);
        Assert.DoesNotContain(cells.Values.SelectMany(cell => cell.Failures), failure => failure.Property == "admission");
    }

    // "Threat tokens are used to track the amount of threat on scheme cards."
    [Theory]
    [Rule("rr:threat")]
    [InlineData("placeThreat(this)")]
    [InlineData("placeThreat(you)")]
    [InlineData("placeThreat(villain)")]
    public void ThreatCannotBePlacedOnACardThatIsNotAScheme(string leaf) =>
        AssertOffered(leaf, SoundnessOutcome.NotOffered, SoundnessOutcome.NotOffered);

    [Fact]
    [Rule("rr:threat")]
    public void ThreatCanBePlacedOnTheMainScheme() =>
        AssertOffered("placeThreat(mainScheme)", SoundnessOutcome.Ran, SoundnessOutcome.Ran);

    // "Damage reduces a character's hit points."
    [Fact]
    [Rule("rr:damage")]
    public void DamageCannotBeDealtToTheMainScheme() =>
        AssertOffered("dealDamage(mainScheme)", SoundnessOutcome.NotOffered, SoundnessOutcome.NotOffered);

    [Fact]
    [Rule("rr:damage")]
    public void DamageCanBeDealtToTheVillain() =>
        AssertOffered("dealDamage(villain)", SoundnessOutcome.Ran, SoundnessOutcome.Ran);

    // "A target is valid for an ability or game function if any part of that ability can affect that target."
    [Theory]
    [Rule("rr:target.3")]
    [InlineData("removeCounters(this)")]
    [InlineData("removeCounters(villain)")]
    public void CountersCannotBeRemovedFromACardWithoutThem(string leaf) =>
        AssertOffered(leaf, SoundnessOutcome.NotOffered, SoundnessOutcome.NotOffered);

    // "When an element moves, it cannot move to its same (current) placement."
    [Theory]
    [Rule("rr:move.1")]
    [InlineData("moveCard(deckTop,deckBottom)")]
    [InlineData("moveCard(deckTop,deckShuffled)")]
    public void TheTopCardOfAOneCardDeckStaysWhereItIs(string leaf) =>
        AssertOffered(leaf, SoundnessOutcome.Ran, SoundnessOutcome.NotOffered);

    // "Shuffling is the game function of randomizing the contents of a deck."
    [Theory]
    [Rule("rr:shuffle")]
    [InlineData("moveCard(randomHand,deckShuffled)")]
    [InlineData("moveCard(randomHand,encounterShuffled)")]
    public void ShufflingNothingIntoAOneCardDeckChangesNothing(string leaf) =>
        AssertOffered(leaf, SoundnessOutcome.Ran, SoundnessOutcome.NotOffered);

    // ruling:342e7b62e13a6806: "you cannot trigger an ability that has no effect (assuming you know
    // it will have no effect)"; ruling:e015aa6cd98e8ef2: such an ability "will have no effect, and
    // therefore cannot be initiated". Neither is in the rules graph, so neither is a [Rule] here.
    // No Vulture is in play on any scene, and nothing the Action does first could put one there.
    [Theory]
    [Rule("rr:target.3.4")]
    [InlineData("if(existsTitled(Vulture),dealDamage)", false)]
    [InlineData("if(not(existsTitled(Vulture)),dealDamage)", true)]
    [InlineData("if(existsTitled(Vulture),dealDamage,placeCounters)", true)]
    // "the target is valid if at least one of those effects can affect the target": a step that
    // applies whichever way the test falls is enough.
    [InlineData("seq(if(existsTitled(Vulture),dealDamage);placeCounters)", true)]
    public void AnActionWhoseOnlyEffectIsAnUntakenConditionalIsNotOffered(string name, bool offered)
    {
        var cells = SoundnessProbe.Run(SoundnessConditions.Programs().Single(program => program.Name == name));

        Assert.All(cells, cell => Assert.Equal(offered ? SoundnessOutcome.Ran : SoundnessOutcome.NotOffered, cell.Outcome));
        Assert.DoesNotContain(cells.SelectMany(cell => cell.Failures), failure => failure.Property == "admission");
    }

    // "Each discard pile is open information, and may be looked at by any player at any time", so
    // admission may know what an earlier step puts there; reading your own hand the same way is ours.
    // No scene holds an ally in a discard pile but spent, and spent holds none in hand; the mover
    // is the only card the choice can answer with, and it arrives by the step before.
    [Theory]
    [Rule("rr:discard-pile.2")]
    [InlineData("seq(moveCard(this,ownerDiscard);chooseCard({yourDiscardPile:ally},moveCard(removed)))", "dealt")]
    [InlineData("seq(discard(this);chooseCard({yourDiscardPile:ally},moveCard(removed)))", "worn")]
    [InlineData("seq(moveCard(this,ownerHand);chooseCard({yourHand:ally},moveCard(removed)))", "spent")]
    [InlineData("seq(dealDamage(this,9);chooseCard({yourDiscardPile:ally},moveCard(removed)))", "dealt")]
    // rr:then.1: "If the pre-"then" text of an effect fully resolves, the post-"then" text of the
    // effect must also attempt to resolve", on the board the earlier text leaves.
    [InlineData("then(moveCard(this,ownerDiscard);chooseCard({yourDiscardPile:ally},moveCard(removed)))", "dealt")]
    [InlineData("then(discard(this);chooseCard({yourDiscardPile:ally},moveCard(removed)))", "worn")]
    [InlineData("then(moveCard(this,ownerHand);chooseCard({yourHand:ally},moveCard(removed)))", "spent")]
    public void AChoiceReadsAnOpenAreaAsTheEarlierStepsLeaveIt(string name, string scene)
    {
        var cell = SoundnessProbe.Run(SoundnessArrivals.Programs().Single(program => program.Name == name))
            .Single(cell => cell.Scene == scene);

        Assert.Equal(SoundnessOutcome.Ran, cell.Outcome);
        Assert.Empty(cell.Failures);
    }

    // "That ability or game function does not resolve against any of those game elements that is not a
    // valid target." The villain holds no soundness counter, so the removal passes it by.
    [Fact]
    [Rule("rr:target.4.1")]
    public void ARemovalWithNothingToRemoveDoesNotStopTheRestOfTheSequence()
    {
        var removal = SoundnessGrammar.Leaves().Single(program => program.Name == "removeCounters(villain)");
        var placement = SoundnessGrammar.Leaves().Single(program => program.Name == "placeCounters(villain)");
        var cells = SoundnessProbe.Run(new SoundnessProgram("seq(removeCounters(villain);placeCounters(villain))",
            "{\"seq\":[" + removal.Effect + "," + placement.Effect + "]}", Depth: 2));

        Assert.All(cells, cell => Assert.Equal(SoundnessOutcome.Ran, cell.Outcome));
        Assert.DoesNotContain(cells.SelectMany(cell => cell.Failures),
            failure => failure.Property is "admission" or "execution");
    }

    // "That ability or game function does not resolve against any of those game elements that is not a
    // valid target." Black Cat is the only ally in play, so once she is discarded neither counter
    // instruction has a card; the discard has still resolved, and the ability does not raise.
    [Theory]
    [Rule("rr:target.4.1")]
    [InlineData("placeCounters")]
    [InlineData("removeCounters")]
    public void ACounterInstructionWhoseCardAnEarlierStepRemovedIsPassedBy(string instruction)
    {
        var cells = SoundnessProbe.Run(new SoundnessProgram($"seq(discard(this);{instruction}([ally]))",
            "{\"seq\":[{\"discard\":\"this\"},{\"" + instruction
            + "\":{\"card\":{\"select\":{\"kind\":\"ally\"}},\"counter\":\"soundness\",\"count\":1}}]}", Depth: 2));

        Assert.All(cells, cell => Assert.Equal(SoundnessOutcome.Ran, cell.Outcome));
        Assert.All(cells, cell => Assert.Empty(cell.Failures));
    }

    // A lasting effect affects the game "for a specified duration", and for that duration "is
    // treated as if it was a constant ability". A grant that names none is a constant ability's
    // own; in an Action it has no end and nothing to resolve, so the book is refused when it loads.
    [Theory]
    [Rule("rr:lasting-effects")]
    [InlineData("{\"grant\":{\"card\":\"you\",\"keyword\":\"health\",\"amount\":1}}")]
    [InlineData("{\"grant\":{\"card\":\"you\",\"trait\":\"AERIAL\"}}")]
    [InlineData("{\"seq\":[{\"draw\":{\"player\":\"you\",\"count\":1}},{\"grant\":{\"card\":\"you\",\"trait\":\"AERIAL\"}}]}")]
    public void AGrantWithNoDurationIsRefusedOutsideAConstantAbility(string effect)
    {
        var cells = SoundnessProbe.Run(new SoundnessProgram("grant", effect, Depth: 1));

        Assert.All(cells, cell => Assert.Equal(SoundnessOutcome.RefusedAtLoad, cell.Outcome));
        Assert.All(cells, cell => Assert.Empty(cell.Failures));
    }

    // An attached card is "placed beneath and slightly overlapped by" its host, so the host is
    // another card. Black Cat is the only ally in play, so a choice among allies has no host for her.
    // She is an ally, and only an attachment is attached by an effect, so her own identity is no
    // host for her either; AttachEffectTests attaches an attachment to the identity.
    [Theory]
    [Rule("rr:attach-to")]
    [InlineData("{\"attach\":{\"cards\":\"this\",\"to\":\"this\"}}", false)]
    [InlineData("{\"attach\":{\"cards\":\"this\",\"to\":{\"select\":{\"kind\":\"ally\"}}}}", false)]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"kind\":\"ally\"}},\"effect\":{\"attach\":{\"cards\":\"this\",\"to\":\"chosen\"}}}}", false)]
    [InlineData("{\"attach\":{\"cards\":\"this\",\"to\":\"you\"}}", false)]
    public void ACardIsNotAttachedToItself(string effect, bool offered)
    {
        var cells = SoundnessProbe.Run(new SoundnessProgram("attach", effect, Depth: 1));

        Assert.All(cells, cell => Assert.Equal(offered ? SoundnessOutcome.Ran : SoundnessOutcome.NotOffered, cell.Outcome));
        Assert.All(cells, cell => Assert.Empty(cell.Failures));
    }

    // "A target is valid for an ability or game function if any part of that ability can affect that
    // target." rr:and.1: "Resolve as much of each effect as possible."
    [Theory]
    [Rule("rr:target.3")]
    [Rule("rr:and.1")]
    [InlineData(1, 2, 0)]
    [InlineData(3, 2, 1)]
    public void ARemovalTakesAsManyOfItsCountersAsTheCardHolds(long held, long count, long left)
    {
        var runner = new AbilityRunner(SoundnessBook.Program(
            "{\"removeCounters\":{\"card\":\"theVillain\",\"counter\":\"soundness\",\"count\":" + count + "}}"));
        var scene = SoundnessScenes.Deal("dealt", runner);
        var world = scene.World;
        var villain = world.AreaOf(DeckType.VillainArea).Cards[0];
        villain.PlaceTokens("c_soundness", held);
        var mover = scene.Find(new SceneCard(SoundnessBook.Mover));

        var offer = Assert.Single(runner.Actions(world, 0), item => item.Card == mover.ObjectId);
        runner.ExecuteAction(world, new PlayerAction(offer, [], []));

        Assert.Null(Sequence.Work(world, world.Facts, runner, []));
        Assert.Equal(left, villain.Tokens.GetValueOrDefault("c_soundness"));
    }
}

using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Whether an ability with a cost is offered when its effect is a conditional or a repeat.</summary>
/// <remarks>
/// ruling:342e7b62e13a6806: "you cannot trigger an ability that has no effect (assuming you know
/// it will have no effect)", asked of an ability whose cost could be paid. Admission is asked
/// before the cost is paid, so it answers each test as the payment leaves it where that is known.
/// The scenes are those of <see cref="SoundnessScenes"/>: no minion is in play, your identity is
/// undamaged except on <c>worn</c>, where it holds 2 damage.
/// </remarks>
public sealed class PaidAbilityAdmissionTests
{
    private static SoundnessCell Cell(string name, string scene) =>
        SoundnessProbe.Run(SoundnessCosts.Programs().Single(program => program.Name == name)).Single(cell => cell.Scene == scene);

    // "The cost of an ability or game function is not considered when determining if that ability
    // or game function can affect a target." Exhausting a card changes nothing these tests read.
    [Theory]
    [Rule("rr:target.3.3")]
    [InlineData("exhaust(this)->if(exists[minion],dealDamage)")]
    [InlineData("exhaust(you)->if(atLeast(count[minion],1),dealDamage)")]
    [InlineData("and(exhaust(this),exhaust(you))->if(not(exists[ally]),dealDamage)")]
    [InlineData("exhaust(this)->forEach(0,dealDamage)")]
    [InlineData("placeThreat(theMainScheme)->if(namedInPlay(Vulture),dealDamage)")]
    public void AnEffectKnownToDoNothingIsNotOfferedWhateverItsCost(string name) =>
        Assert.All(SoundnessScenes.Names, scene => Assert.Equal(SoundnessOutcome.NotOffered, Cell(name, scene).Outcome));

    [Theory]
    [Rule("rr:target.3.3")]
    [InlineData("exhaust(this)->if(not(exists[minion]),dealDamage)")]
    [InlineData("exhaust(this)->dealDamage(villain)")]
    [InlineData("discard(this)->if(exists[ally],dealDamage,placeCounters)")]
    public void AnEffectThatAppliesIsOfferedAndResolves(string name)
    {
        var cells = SoundnessScenes.Names.Select(scene => Cell(name, scene)).ToList();

        Assert.All(cells, cell => Assert.Equal(SoundnessOutcome.Ran, cell.Outcome));
        Assert.All(cells, cell => Assert.Empty(cell.Failures));
    }

    // rr:initiating-abilities.step.5 pays the cost before step 7 resolves the effect, so the
    // effect reads the board the payment leaves: the mover is out of play, your identity is damaged.
    [Theory]
    [Rule("rr:initiating-abilities.step.5")]
    [InlineData("discard(this)->if(not(isInPlay(this)),dealDamage)", "dealt")]
    [InlineData("discard(this)->if(not(exists[ally]),dealDamage)", "dealt")]
    [InlineData("discard(this)->if(exists{discardPile},dealDamage)", "dealt")]
    [InlineData("takeDamage(you)->if(atLeast(damageOn(you),1),dealDamage)", "dealt")]
    public void ATestThePaymentMakesTrueIsOffered(string name, string scene)
    {
        var cell = Cell(name, scene);

        Assert.Equal(SoundnessOutcome.Ran, cell.Outcome);
        Assert.Empty(cell.Failures);
    }

    [Theory]
    [Rule("rr:initiating-abilities.step.5")]
    [InlineData("discard(this)->if(isInPlay(this),dealDamage)", "dealt")]
    [InlineData("discard(this)->if(exists[ally],dealDamage)", "dealt")]
    [InlineData("takeDamage(you)->if(not(atLeast(damageOn(you),1)),dealDamage)", "dealt")]
    [InlineData("heal(you)->if(not(atLeast(damageOn(you),1)),dealDamage)", "worn")]
    public void ATestThePaymentMakesOrLeavesFalseIsNotOffered(string name, string scene) =>
        Assert.Equal(SoundnessOutcome.NotOffered, Cell(name, scene).Outcome);

    // "Each discard pile is open information": the card taken from the top of a deck is hidden
    // until it is taken, but that the pile then holds a card is public whatever the card is.
    [Theory]
    [Rule("rr:discard-pile.2")]
    [InlineData("discardTop(yourDeck)->if(not(exists{discardPile}),dealDamage)", "dealt", false)]
    [InlineData("discardTop(yourDeck)->if(not(exists{discardPile}),dealDamage)", "worn", false)]
    [InlineData("discardTop(yourDeck)->if(exists{discardPile},dealDamage)", "dealt", true)]
    public void ACardDiscardedFromTheTopOfADeckIsKnownToBeInItsDiscardPile(string name, string scene, bool offered) =>
        AssertOffered(name, scene, offered);

    // "If a player deck empties, the player shuffles their discard pile to make a new deck. That
    // player immediately deals themself one facedown encounter card from the top of the encounter
    // deck." On the spent scene each deck holds one card, so both discard piles are made into
    // decks and hold nothing, whichever cards they held.
    [Theory]
    [Rule("rr:player-deck.1")]
    [Rule("rr:encounter-deck.1")]
    [InlineData("discardTop(yourDeck)->if(exists{discardPile},dealDamage)", false)]
    [InlineData("discardTop(yourDeck)->if(not(exists{discardPile}),dealDamage)", true)]
    [InlineData("discardTop(yourDeck)->if(exists{encounterDiscard},dealDamage)", false)]
    [InlineData("discardTop(yourDeck)->if(not(exists{encounterDiscard}),dealDamage)", true)]
    public void ADiscardPileMadeIntoADeckIsKnownToBeEmpty(string name, bool offered) =>
        AssertOffered(name, "spent", offered);

    // The effect reads the board the payment leaves. A card's traits are those printed on it
    // (rr:traits) and those a continuous effect grants or removes; no constant ability in play
    // on these scenes reads a pile, so discarding a card to one leaves every trait as it reads.
    // That reading is ours.
    [Theory]
    [Rule("rr:initiating-abilities.step.5")]
    [InlineData("discardTop(yourDeck)->if(hasTrait(you,AERIAL),dealDamage)", false)]
    [InlineData("discardTop(yourDeck)->if(not(hasTrait(you,AERIAL)),dealDamage)", true)]
    public void ACurrentTraitDoesNotDependOnAPileNoConstantAbilityReads(string name, bool offered) =>
        Assert.All(SoundnessScenes.Names, scene => AssertOffered(name, scene, offered));

    private static void AssertOffered(string name, string scene, bool offered)
    {
        var cell = Cell(name, scene);

        Assert.Equal(offered ? SoundnessOutcome.Ran : SoundnessOutcome.NotOffered, cell.Outcome);
        Assert.Empty(cell.Failures);
    }
}

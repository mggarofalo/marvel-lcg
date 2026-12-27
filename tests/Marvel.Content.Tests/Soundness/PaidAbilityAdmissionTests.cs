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
    [InlineData("seq(exhaust(this),exhaust(you))->if(not(exists[ally]),dealDamage)")]
    [InlineData("exhaust(this)->forEach(0,dealDamage)")]
    [InlineData("placeThreatOnMainScheme->if(namedInPlay(Vulture),dealDamage)")]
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
}

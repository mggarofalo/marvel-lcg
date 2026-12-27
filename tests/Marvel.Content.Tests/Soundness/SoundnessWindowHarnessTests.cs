using Marvel.Content.Behavior;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>The window harness's own instruments can see what they are there to see.</summary>
public sealed class SoundnessWindowHarnessTests
{
    [Theory]
    [InlineData("actor", "\"this\"", true)]
    [InlineData("actor", "\"you\"", false)]
    [InlineData("actor", "{\"kind\":\"ally\",\"controller\":\"you\"}", true)]
    [InlineData("actor", "{\"title\":\"Rhino\"}", false)]
    [InlineData("actor", "{\"trait\":\"HERO_FOR_HIRE\"}", true)]
    [InlineData("actor", "{\"notTrait\":\"HERO_FOR_HIRE\"}", false)]
    [InlineData("target", "\"theVillain\"", true)]
    [InlineData("target", "{\"kind\":[\"villain\",\"minion\"]}", true)]
    [InlineData("target", "{\"owner\":\"you\"}", false)]
    [InlineData("subject", "\"this\"", false)]
    [InlineData("subject", "{\"kind\":\"ally\"}", false)]
    public void TheHarnessReadsARoleFromTheBoardItself(string role, string written, bool holds)
    {
        // Black Cat attacks the villain: she is the actor, the villain the target, and nothing is the subject.
        var scene = SoundnessScenes.Deal("dealt", AuthoredCards.Runner());
        var world = scene.World;
        var mover = scene.Find(new SceneCard(SoundnessBook.Mover));
        var participants = new SoundnessParticipants();
        participants.Observe(world);
        var attack = Occurrence.ForAttack(7, [Steps.AttackInitiated], world, world.Facts,
            mover.ObjectId, SoundnessProducers.Villain(world).ObjectId, 0);

        Assert.Equal(holds, participants.Holds(world, attack, new(role, "written", written), mover));
    }

    [Fact]
    public void ARoleOfAFacedownCardThatWasNeverInPlayIsUndecided()
    {
        // The top card of the encounter deck has no public facts, so the harness expects nothing of it.
        var scene = SoundnessScenes.Deal("dealt", AuthoredCards.Runner());
        var world = scene.World;
        var mover = scene.Find(new SceneCard(SoundnessBook.Mover));
        var hidden = world.AreaOf(DeckType.EncounterDeck).Cards[^1];
        var participants = new SoundnessParticipants();
        participants.Observe(world);
        var boost = new Occurrence(7, ["WhenBoostCardTurnedFaceup"], Subject: hidden.ObjectId, Player: 0);

        Assert.Null(participants.Holds(world, boost, new("subject", "written", "{\"kind\":\"minion\"}"), mover));
        Assert.False(participants.Holds(world, boost, new("subject", "written", "\"this\""), mover));
    }

    [Fact]
    public void ADefeatedParticipantKeepsWhatWasReadOfItInPlay()
    {
        // rr:leaves-play.1: the card in the discard pile is "a new copy", so the participant is
        // read as it last stood in play.
        var scene = SoundnessScenes.Deal("dealt", AuthoredCards.Runner());
        var world = scene.World;
        var mover = scene.Find(new SceneCard(SoundnessBook.Mover));
        var identity = world.Seats[0].IdentityCard;
        var participants = new SoundnessParticipants();
        participants.Observe(world);
        var attack = Occurrence.ForAttack(7, [Steps.AttackEnds], world, world.Facts,
            SoundnessProducers.Villain(world).ObjectId, mover.ObjectId, 0);

        scene.Apply(new MoveSceneCard(new SceneCard(SoundnessBook.Mover), new SceneDestination(SceneZone.PlayerDiscard, 0)));
        participants.Observe(world);

        Assert.False(participants.InPlay(mover));
        Assert.True(participants.Holds(world, attack, new("target", "written", "{\"kind\":\"ally\",\"title\":\"Black Cat\"}"), identity));
    }

    [Fact]
    public void TheWitnessStopsTheGameInAWindowTheProgramDoesNotAnswer()
    {
        // The identity is not the actor of Black Cat's attack, so the program is not offered;
        // the window is seen all the same.
        var program = SoundnessWindowGrammar.RolePrograms().Single(written =>
            written.Program.Name == "Response@WhenAttackEnds/allyAttack/mover:actor=you");

        Assert.All(SoundnessWindowProbe.Run(program), cell =>
        {
            Assert.Equal(SoundnessOutcome.NotOffered, cell.Outcome);
            Assert.Empty(cell.Failures);
        });
    }

    [Fact]
    public void TheWindowGeneratorEnumeratesTheSameProgramsInTheSameOrder()
    {
        var first = SoundnessWindowGrammar.Programs();
        var second = SoundnessWindowGrammar.Programs();

        Assert.Equal(first.Select(program => program.Program.Effect), second.Select(program => program.Program.Effect));
        Assert.Equal(first.Count, first.Select(program => program.Program.Name).Distinct(StringComparer.Ordinal).Count());
        Assert.DoesNotContain(first.Select(program => program.Program.Name),
            SoundnessGrammar.Programs().Select(program => program.Name).ToHashSet(StringComparer.Ordinal).Contains);
    }
}

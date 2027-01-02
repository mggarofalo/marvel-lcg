using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>Which occurrences a trigger answers: a role is one named card, or criteria its captured facts meet.</summary>
public sealed class TriggerRoleTests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void TheVillainInATriggerIsTheActiveVillain(int attacker, bool offered)
    {
        // pack:mc03:new-rules: "Any card effect that refers to “the villain” only refers to the active
        // villain." ruling:a683efe4c30d11b5: in Wrecking Crew "any card ability (played, triggered,
        // Action, constant, keyword) that refers to “the villain” always refers to the active villain".
        // 01001a Spider-Sense: "When the villain initiates an attack against you, draw 1 card."
        var (world, groups, _) = WreckingEncounterCardFixture.Create("07009", 3);
        var runner = AuthoredCards.Runner();
        world.Abilities = runner;
        world.EncounterTopology!.SelectActive(groups[0].Villain, "setup", []);
        world.Agenda.Add(new PhaseStep(new EnemyAttackOperation(), 1, 1, Subject: groups[attacker].Villain.ObjectId, Seat: 0));

        Assert.Equal(offered, OfferedTo(world, runner, world.Seats[0].IdentityCard));
    }

    [Fact]
    [Rule("rr:after")]
    public void TheVillainOfAnAttackIsTheOneActiveWhenItBeganThoughTheCounterMovesBeforeItEnds()
    {
        // rr:after: "The word “after” refers to a game occurrence that just concluded." The
        // occurrence is the villain's attack. No rule says which villain an after-ability means
        // once the active counter (pack:mc03:new-rules: "moved by card effects") has moved during
        // that attack, so answering for the villain that attacked is ours.
        // 07009 Escaped Convict, as a boost: moves the active counter, and "that villain attacks
        // you after this attack".
        var (world, groups, convict) = WreckingEncounterCardFixture.Create("07009", 0);
        var root = System.Text.Json.Nodes.JsonNode.Parse(AuthoredCards.Text)!;
        var cards = root["cards"]!.AsArray();
        foreach (var existing in cards.Where(card => card!["card"]!.GetValue<string>() == "01001a").ToArray())
            cards.Remove(existing);
        cards.Add(System.Text.Json.Nodes.JsonNode.Parse(
            "{\"card\":\"01001a\",\"abilities\":[{\"trigger\":{\"event\":\"WhenAttackEnds\",\"timing\":\"Response\","
            + "\"actor\":\"theVillain\",\"player\":\"you\"},\"effect\":{\"draw\":{\"player\":\"you\",\"count\":1}}}]}"));
        var runner = new AbilityRunner(AbilityCatalog.Parse(root.ToJsonString()));
        world.Abilities = runner;
        world.EncounterTopology!.SelectActive(groups[0].Villain, "setup", []);
        for (int index = 0; index < 4; index++) groups[index].Scheme.PlaceTokens("k_threat", index == 2 ? 0 : 5);
        World.MoveToTop(convict, groups[0].Deck);
        world.Agenda.Add(new PhaseStep(new EnemyAttackOperation(), 1, 1, Subject: groups[0].Villain.ObjectId, Seat: 0));

        var answered = Attackers(world, runner, world.Seats[0].IdentityCard);

        Assert.Same(groups[2], world.EncounterTopology.Active);
        Assert.Equal([groups[0].Villain.ObjectId, groups[2].Villain.ObjectId], answered);
    }

    [Fact]
    public void ATargetOrSubjectThatWasTheVillainStaysTheVillainOfAnOccurrenceUnderWay()
    {
        // The same engine choice for every role: the villain of an occurrence is the one active
        // when it began (pack:mc03:new-rules names the active villain; no rule dates the reference).
        var (world, groups, _) = WreckingEncounterCardFixture.Create("07009", 3);
        var source = world.Seats[0].IdentityCard;
        world.EncounterTopology!.SelectActive(groups[0].Villain, "setup", []);
        var occurrence = Occurrence.ForAttack(7, [Steps.AttackInitiated], world, world.Facts,
            source.ObjectId, groups[0].Villain.ObjectId, 0);
        world.Windows.Open(occurrence, WindowKind.Interrupt);
        var theVillain = AbilityTriggerRole.Of(AbilityTriggerReference.TheVillain);
        var first = OccurrenceRoleCapture.Capture(world, groups[0].Villain);
        var second = OccurrenceRoleCapture.Capture(world, groups[2].Villain);
        Assert.True(AbilityTriggerRoleMatching.Role(world, theVillain, source, first, null, occurrence));
        Assert.False(AbilityTriggerRoleMatching.Role(world, theVillain, source, second, null, occurrence));

        world.EncounterTopology.SelectActive(groups[2].Villain, "test", []);

        Assert.True(AbilityTriggerRoleMatching.Role(world, theVillain, source, first, null, occurrence));
        Assert.False(AbilityTriggerRoleMatching.Role(world, theVillain, source, second, null, occurrence));
        // An occurrence that begins after the counter moved means the villain now active.
        var later = Occurrence.ForAttack(8, [Steps.AttackInitiated], world, world.Facts,
            source.ObjectId, groups[2].Villain.ObjectId, 0);
        Assert.True(AbilityTriggerRoleMatching.Role(world, theVillain, source, second, null, later));
        Assert.False(AbilityTriggerRoleMatching.Role(world, theVillain, source, first, null, later));
    }

    [Fact]
    [Rule("rr:leaves-play.1")]
    public void AFilterReadsWhatADepartedParticipantWasAndNotTheCopyThatLeftPlay()
    {
        // "When a card leaves play, there is no memory of its previous state and it is considered
        // to be a new copy of the card."
        var (world, groups, _) = WreckingEncounterCardFixture.Create("07009", 3);
        var source = world.Seats[0].IdentityCard;
        var minion = world.CreateCard("07008", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        string title = EffectiveCards.Title(minion, world.Facts);
        var captured = OccurrenceRoleCapture.Capture(world, minion);
        var bare = captured with { Characteristics = null };
        var titled = new AbilityCardFilter([CardKind.Minion]) { Title = title };

        CardPlacement.Arrange(minion, groups[0].Discard);

        Assert.True(AbilityTriggerRoleFilters.Meets(world, titled, source, captured, null));
        Assert.False(AbilityTriggerRoleFilters.Meets(world, titled with { Title = "Another" }, source, captured, null));
        // Kind is a fact the occurrence already holds; a title nothing captured is not read from the copy.
        Assert.True(AbilityTriggerRoleFilters.Meets(world, new AbilityCardFilter([CardKind.Minion]), source, bare, null));
        Assert.Throws<RulesNotImplementedException>(() => AbilityTriggerRoleFilters.Meets(world, titled, source, bare, null));
    }

    [Fact]
    [Rule("rr:interrupt.3")]
    public void EachWindowCapturesAParticipantStillInPlayAndKeepsTheLastCaptureOfOneThatLeft()
    {
        // "An interrupt ability is resolved when its triggering condition initiates, but before that
        // triggering condition resolves." rr:after: a response answers "a game occurrence that just
        // concluded". The card is read as each window finds it.
        var (world, groups, _) = WreckingEncounterCardFixture.Create("07009", 3);
        var minion = world.CreateCard("07008", groups[0].Deck);
        var occurrence = new Occurrence(7, [Steps.CardEntersPlay], Subject: minion.ObjectId, Player: 0);

        OccurrenceRoleCapture.Refresh(world, occurrence);
        Assert.False(occurrence.SubjectFacts!.Characteristics!.InPlay);

        World.MoveToTop(minion, world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        OccurrenceRoleCapture.Refresh(world, occurrence);
        var inPlay = occurrence.SubjectFacts!;
        Assert.True(inPlay.Characteristics!.InPlay);
        Assert.Equal(minion.Incarnation, inPlay.Characteristics.Incarnation);

        CardPlacement.Arrange(minion, groups[0].Discard);
        OccurrenceRoleCapture.Refresh(world, occurrence);
        Assert.Same(inPlay, occurrence.SubjectFacts);
    }

    [Fact]
    public void TraitAndClassCriteriaAreReadFromTheCapture()
    {
        var (world, _, _) = WreckingEncounterCardFixture.Create("07009", 3);
        var source = world.Seats[0].IdentityCard;
        var blackCat = world.CreateCard("01002", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        var facts = OccurrenceRoleCapture.Capture(world, blackCat);
        string trait = Traits.Of(world, blackCat, world.Facts)[0];
        var ally = new AbilityCardFilter([CardKind.Ally]);

        Assert.True(AbilityTriggerRoleFilters.Meets(world, ally with { Trait = trait }, source, facts, null));
        Assert.False(AbilityTriggerRoleFilters.Meets(world, ally with { NotTrait = trait }, source, facts, null));
        Assert.False(AbilityTriggerRoleFilters.Meets(world, ally with { Trait = "NO_SUCH_TRAIT" }, source, facts, null));
        Assert.True(AbilityTriggerRoleFilters.Meets(world, ally with { Classes = ["Hero"] }, source, facts, null));
        Assert.False(AbilityTriggerRoleFilters.Meets(world, ally with { Classes = ["Aggression"] }, source, facts, null));
        Assert.True(AbilityTriggerRoleFilters.Meets(world, ally with { ControlledByYou = true, OwnedByYou = true }, source, facts, null));
        Assert.False(AbilityTriggerRoleFilters.Meets(world, ally with { ControlledByYou = true }, source, facts, restricted: 1));
        Assert.False(AbilityTriggerRoleFilters.Meets(world, new AbilityCardFilter([CardKind.Minion]), source, facts, null));
    }

    [Theory]
    [InlineData("\"this\"")]
    [InlineData("\"attachedTo\"")]
    [InlineData("\"you\"")]
    [InlineData("\"theVillain\"")]
    [InlineData("{\"kind\":[\"villain\",\"minion\"]}")]
    [InlineData("{\"kind\":\"treachery\"}")]
    [InlineData("{\"kind\":\"event\",\"class\":\"Aggression\"}")]
    [InlineData("{\"kind\":\"ally\",\"trait\":\"GUARDIAN\",\"controller\":\"you\",\"owner\":\"you\",\"notTrait\":\"X\",\"title\":\"T\",\"set\":\"s\"}")]
    public void ARoleIsOneOfFourBindingsOrTheSelectorsCriteria(string role)
    {
        foreach (string name in new[] { "subject", "actor", "target" })
            Assert.NotNull(Lower(name, role).Abilities.Single().Trigger);
    }

    [Theory]
    [InlineData("\"villain\"")]
    [InlineData("\"enemy\"")]
    [InlineData("\"friendly\"")]
    [InlineData("\"game\"")]
    [InlineData("\"chosen\"")]
    [InlineData("{\"select\":{\"kind\":\"ally\"}}")]
    [InlineData("{\"kind\":\"ally\",\"in\":\"yourDiscardPile\"}")]
    [InlineData("{\"kind\":\"minion\",\"engagedWith\":\"you\"}")]
    [InlineData("{\"kind\":\"ally\",\"except\":\"this\"}")]
    [InlineData("{\"kind\":\"ally\",\"playArea\":\"you\"}")]
    [InlineData("{\"kind\":\"notAKind\"}")]
    public void ARoleRefusesAnyOtherWordAndCriteriaTheOccurrenceHoldsNoFactFor(string role)
    {
        foreach (string name in new[] { "subject", "actor", "target" })
            Assert.Throws<AbilityException>(() => Lower(name, role));
    }

    [Fact]
    public void AbsentRolesPlaceNoConstraintAndNoSubjectIsAssumed()
    {
        var trigger = AbilityLowering.Book(AbilityCatalog.Parse(
            "{\"cards\":[{\"card\":\"01002\",\"abilities\":[{\"trigger\":{\"event\":\"WhenVillainPhaseBegins\",\"timing\":\"ForcedResponse\"},"
            + "\"effect\":{\"draw\":{\"player\":\"you\",\"count\":1}}}]}]}")).Abilities.Single().Trigger;

        Assert.Null(trigger.Subject);
        Assert.Null(trigger.Actor);
        Assert.Null(trigger.Target);
    }

    [Fact]
    public void TreacheryIsAKindOnlyARoleNames()
    {
        // rr:treachery: a treachery is revealed and resolved; it is never in play to be selected.
        Assert.Throws<AbilityException>(() => AbilityLowering.Book(AbilityCatalog.Parse(
            "{\"cards\":[{\"card\":\"01002\",\"abilities\":[{\"trigger\":{\"event\":\"WhenActionTriggered\",\"timing\":\"Action\",\"subject\":\"this\"},"
            + "\"effect\":{\"exhaust\":{\"select\":{\"kind\":\"treachery\"}}}}]}]}")));
    }

    private static AbilityProgram Lower(string name, string role) => AbilityLowering.Book(AbilityCatalog.Parse(
        "{\"cards\":[{\"card\":\"01002\",\"abilities\":[{\"trigger\":{\"event\":\"WhenAttackEnds\",\"timing\":\"Response\",\"" + name + "\":" + role
        + "},\"effect\":{\"draw\":{\"player\":\"you\",\"count\":1}}}]}]}"));

    // Works the agenda, declining every opportunity, and lists the actor of each occurrence the card's ability was offered for.
    private static List<int> Attackers(World world, AbilityRunner runner, Card card)
    {
        List<int> actors = [];
        for (int asked = 0; asked < 64; asked++)
        {
            if (Sequence.Work(world, world.Facts, runner, []) is not { } prompt) return actors;
            if (prompt.Asking == Question.Opportunity && prompt.Affordances.Any(option => option.AnchorId == card.ObjectId)
                && world.Windows.Current!.Value.Occurrence.Actor is var actor && !actors.Contains(actor))
                actors.Add(actor);
            Sequence.Answer(world, world.Facts, runner, prompt,
                prompt.Cancellable ? Decision.Decline : Decision.Take(prompt.Affordances[0].Id), []);
        }
        throw new InvalidOperationException("still asking");
    }

    // Works the agenda, declining every opportunity, and says whether one offered the card's ability.
    private static bool OfferedTo(World world, AbilityRunner runner, Card card)
    {
        bool offered = false;
        for (int asked = 0; asked < 32; asked++)
        {
            if (Sequence.Work(world, world.Facts, runner, []) is not { } prompt) return offered;
            offered |= prompt.Asking == Question.Opportunity && prompt.Affordances.Any(option => option.AnchorId == card.ObjectId);
            Sequence.Answer(world, world.Facts, runner, prompt,
                prompt.Cancellable ? Decision.Decline : Decision.Take(prompt.Affordances[0].Id), []);
        }
        throw new InvalidOperationException("still asking");
    }
}

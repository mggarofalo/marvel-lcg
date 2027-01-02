using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>Holds the kernel words that read an enemy activation to one reading each.</summary>
/// <remarks>
/// The rows are written for these tests on shipped card codes: 04146 prints a Boost ability, and
/// 01006 is a support the player controls. What each row says is ours; what it must do is the rule's.
/// </remarks>
public sealed class ActivationWordTests
{
    // The boost card marks the activating enemy tough, stunned if it is attacking and confused
    // if it is scheming.
    private const string Marks = """
        {"cards":[{"card":"04146","abilities":[{"trigger":{"timing":"Boost","event":"WhenCardRevealed","subject":"this"},"effect":{"seq":[
          {"giveStatus":{"card":"activatingEnemy","status":"tough"}},
          {"if":{"test":{"activationIs":"attack"},"then":{"giveStatus":{"card":"activatingEnemy","status":"stunned"}}}},
          {"if":{"test":{"activationIs":"scheme"},"then":{"giveStatus":{"card":"activatingEnemy","status":"confused"}}}}]}}]}]}
        """;

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [Rule("rr:activation")]
    [Rule("rr:boost-boost-icon.6")]
    public void TheActivatingEnemyAndItsKindAreReadOffTheOneActivationInProgress(bool minion, bool scheme)
    {
        // rr:activation: "There are two types of enemy activations: an attack activation and a
        // scheme activation. Whenever an enemy attacks or schemes, it is considered to have
        // activated." One reading serves a villain and a minion, attacking and scheming.
        // rr:boost-boost-icon.6 lets the minion hold a boost card: one dealt outside its
        // activation "remains facedown on that enemy until that enemy activates".
        var runner = new AbilityRunner(AbilityCatalog.Parse(Marks));
        var (_, world) = Playing(_ => { }, hero: !scheme, abilities: runner);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var other = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var (enemy, bystander) = minion ? (other, villain) : (villain, other);
        if (minion)
            world.CreateCard("04146", world.AreaOf(DeckType.BoostCardsDeck, enemy.Area.PlayArea, enemy.ObjectId));
        else
            World.MoveToTop(world.CreateCard("04146", world.AreaOf(DeckType.EncounterDeck)), world.AreaOf(DeckType.EncounterDeck));

        world.Agenda.Add(new PhaseStep(scheme ? new EnemySchemeOperation() : new EnemyAttackOperation(),
            1, 2, Subject: enemy.ObjectId, Seat: 0));
        Agendas.Finish(world, world.Facts, runner);

        Assert.True(Statuses.Has(world, enemy, Statuses.Tough));
        Assert.Equal(!scheme, Statuses.Has(world, enemy, Statuses.Stunned));
        Assert.Equal(scheme, Statuses.Has(world, enemy, Statuses.Confused));
        Assert.False(Statuses.Has(world, bystander, Statuses.Tough));
        Assert.False(Statuses.Has(world, bystander, Statuses.Stunned));
        Assert.False(Statuses.Has(world, bystander, Statuses.Confused));
        Assert.Null(world.Activation);
    }

    [Theory]
    [InlineData("attack")]
    [InlineData("scheme")]
    [Rule("rr:activation")]
    public void NoActivationIsOfEitherKindWhileNoEnemyIsActivating(string kind)
    {
        // "Whenever an enemy attacks or schemes, it is considered to have activated": on the
        // player's turn no enemy is doing either, so the test is false for both kinds.
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[{"card":"01006","abilities":[{"trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},"effect":
              {"if":{"test":{"activationIs":"KIND"},"then":{"giveStatus":{"card":"theVillain","status":"stunned"}},
                "else":{"giveStatus":{"card":"theVillain","status":"tough"}}}}}]}]}
            """.Replace("KIND", kind, StringComparison.Ordinal)));
        var (_, world) = Playing(board => InPlay(board, "01006"), hero: true, abilities: runner);
        var villain = world.TheCardIn(DeckType.VillainArea)!;

        runner.ExecuteAction(world, new PlayerAction(Assert.Single(runner.Actions(world, 0)), [], []));
        Agendas.Finish(world, world.Facts, runner);

        Assert.Null(world.Activation);
        Assert.True(Statuses.Has(world, villain, Statuses.Tough));
        Assert.False(Statuses.Has(world, villain, Statuses.Stunned));
    }

    [Fact]
    [Rule("rr:activation")]
    public void NamingTheActivatingEnemyWhileNoEnemyActivatesRaises()
    {
        // "Whenever an enemy attacks or schemes, it is considered to have activated." With no
        // activation and no boost card resolving there is no such enemy; the word raises
        // rather than pick one.
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[{"card":"01006","abilities":[{"trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},"effect":
              {"giveStatus":{"card":"activatingEnemy","status":"tough"}}}]}]}
            """));

        // The turn's prompt asks whether the action has a target, which reads the word.
        var raised = Assert.Throws<RulesNotImplementedException>(() =>
            Playing(board => InPlay(board, "01006"), hero: true, abilities: runner));

        Assert.Contains("no enemy is activating", raised.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"theVillain\"", false)]
    [InlineData("\"activatingEnemy\"", false)]
    [InlineData("""{"select":{"kind":"minion"}}""", true)]
    [Rule("rr:enemy")]
    [Rule("rr:boost-boost-icon.6")]
    public void TheEnemySlotGivesTheBoostCardToWhicheverEnemyItsSelectionNames(string selection, bool minion)
    {
        // rr:enemy: "An enemy is a minion or villain." The slot takes any one-card selection,
        // and the card goes to the enemy it names. rr:boost-boost-icon.6: given to an enemy
        // "outside of its own activation, that boost card remains facedown on that enemy".
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[{"card":"04146","abilities":[{"trigger":{"timing":"Boost","event":"WhenCardRevealed","subject":"this"},"effect":
              {"giveAdditionalBoost":{"enemy":"ENEMY"}}}]}]}
            """.Replace("\"ENEMY\"", selection, StringComparison.Ordinal)));
        var (_, world) = Playing(_ => { }, hero: true, abilities: runner);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var hydra = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var deck = world.AreaOf(DeckType.EncounterDeck);
        World.MoveToTop(world.CreateCard("04076", deck), deck);
        World.MoveToTop(world.CreateCard("04146", deck), deck);
        int before = deck.Cards.Count;

        world.Agenda.Add(new PhaseStep(new EnemyAttackOperation(), 1, 2, Subject: villain.ObjectId, Seat: 0));
        Agendas.Finish(world, world.Facts, runner);

        // The activation's own boost card and the additional one both left the deck.
        Assert.Equal(before - 2, deck.Cards.Count);
        var waiting = world.AreaOf(DeckType.BoostCardsDeck, hydra.Area.PlayArea, hydra.ObjectId).Cards;
        Assert.Equal(minion ? 1 : 0, waiting.Count);
        Assert.Empty(world.AreaOf(DeckType.BoostCardsDeck, villain.Area.PlayArea, villain.ObjectId).Cards);
    }

    [Theory]
    [InlineData("04146", false, 2)]
    [InlineData("04146", true, 0)]
    [InlineData("01164", false, 2)]
    [InlineData("01164", true, 0)]
    [InlineData("02035", false, 2)]
    [InlineData("02035", true, 0)]
    [Rule("rr:boost-boost-icon.4")]
    public void ABoostCardGivenForThisActivationGoesOnlyToTheEnemyThatIsActivating(string boost, bool minionActivates, int taken)
    {
        // Printed 01164 and 02035: "Boost: Give the villain 1 additional boost card for this
        // activation." Ruling fba0af85176f8559, of that sentence turned up while a minion
        // activates: "No; since the villain is not activating, do not give it a boost card."
        // rr:boost-boost-icon.4: "additional boost cards are cumulative", so the activating
        // villain takes the activation's own card and one more. 04146 carries the row alone.
        var runner = boost == "04146"
            ? new AbilityRunner(AbilityCatalog.Parse("""
                {"cards":[{"card":"04146","abilities":[{"trigger":{"timing":"Boost","event":"WhenCardRevealed","subject":"this"},"effect":
                  {"giveAdditionalBoost":{"enemy":"theVillain","during":"activation"}}}]}]}
                """))
            : Marvel.Content.Tests.Cards.AuthoredCards.Runner();
        var (_, world) = Playing(_ => { }, hero: true, abilities: runner);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var hydra = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var deck = world.AreaOf(DeckType.EncounterDeck);
        World.MoveToTop(world.CreateCard("04076", deck), deck);
        if (minionActivates)
            world.CreateCard(boost, world.AreaOf(DeckType.BoostCardsDeck, hydra.Area.PlayArea, hydra.ObjectId));
        else
            World.MoveToTop(world.CreateCard(boost, deck), deck);
        int before = deck.Cards.Count;

        world.Agenda.Add(new PhaseStep(new EnemyAttackOperation(), 1, 2,
            Subject: (minionActivates ? hydra : villain).ObjectId, Seat: 0));
        Agendas.Finish(world, world.Facts, runner);

        Assert.Equal(before - taken, deck.Cards.Count);
        Assert.Empty(world.AreaOf(DeckType.BoostCardsDeck, villain.Area.PlayArea, villain.ObjectId).Cards);
        Assert.Empty(world.AreaOf(DeckType.BoostCardsDeck, hydra.Area.PlayArea, hydra.ObjectId).Cards);
    }

    [Fact]
    public void ForThisActivationNamesOnlyAnActivationAndSaysSoInItsPhrase()
    {
        var failure = Assert.Throws<AbilityException>(() =>
        {
            Marvel.Content.Tests.Soundness.SoundnessBook.Program("""{"giveAdditionalBoost":{"enemy":"theVillain","during":"attack"}}""");
        });
        Assert.Contains("giveAdditionalBoost/during", failure.Message, StringComparison.Ordinal);

        var villain = new AbilityCardSelection.Query(AbilityCardQuery.Villain);
        Assert.Equal("give the villain an additional boost card for this activation, if it is activating",
            AbilityEffectPhrase.Clause(new AbilityEffect.CardAction(AbilityCardInstruction.GiveBoostForActivation, villain)));
        Assert.Equal("give the villain an additional boost card",
            AbilityEffectPhrase.Clause(new AbilityEffect.CardAction(AbilityCardInstruction.GiveAdditionalBoost, villain)));
    }
}

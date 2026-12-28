using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Rules.Tests.Play;

/// <summary>The one operation that turns a card, and the flip an ability schedules.</summary>
public sealed class CardFlipTests : LifecycleRulesTestBase
{
    [Rule("rr:flip.2.2")]
    [Rule("rr:damage.2")]
    [Fact]
    public void AFlipFromAnAllyToAnotherCardTypeDiscardsItsDamageTokens()
    {
        // "all attached cards, tucked cards, status cards, and tokens are discarded from the
        // card", and "Damage on an ally or minion is tracked by damage tokens."
        var facts = new Facts();
        var world = Board(facts);
        var card = world.CreateCard("ally,environment", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        card.TakeDamage(2);
        var events = new List<GameEvent>();
        Assert.True(CardFlip.Turn(world, facts, card, new CardTurn.Side("environment"), "test", events));
        Assert.Equal("environment", card.FaceId);
        Assert.Equal(0, card.Damage);
        var health = Assert.Single(events.OfType<FieldSet>(), set => set.Field == "health");
        Assert.Equal((1, 3), (health.From, health.To));
    }

    [Rule("rr:flip.2.1")]
    [Fact]
    public void AFlipToTheSameCardTypeKeepsDamage()
    {
        var facts = new Facts();
        var world = Board(facts);
        var card = world.CreateCard("sideA,sideB", world.AreaOf(DeckType.SideSchemesArea));
        card.TakeDamage(2);
        Assert.True(CardFlip.Turn(world, facts, card, new CardTurn.Side("sideB"), "test", []));
        Assert.Equal(2, card.Damage);
    }

    [Rule("rr:form-change-form.2")]
    [Fact]
    public void AnIdentityTurnedToItsOtherSideKeepsEverything()
    {
        // "When a player changes form, only the form changes. The character retains their
        // sustained damage, status cards, lasting effects, attached cards, tucked cards, tokens,
        // and current state (ready or exhausted)." Hero and alter-ego are different card types,
        // and this rule is the specific one.
        var facts = new Facts();
        var world = Board(facts);
        var identity = world.Seats[0].IdentityCard;
        identity.TakeDamage(3);
        identity.PlaceTokens("c_progress", 2);
        identity.Exhaust();
        var attached = world.CreateCard("upgrade", world.AreaOf(DeckType.UpgradesArea, identity.Area.PlayArea, identity.ObjectId, 0));
        Assert.True(CardFlip.Turn(world, facts, identity, new CardTurn.Side("hero"), "test", []));
        Assert.Equal("hero", identity.FaceId);
        Assert.Equal(3, identity.Damage);
        Assert.Equal(2, identity.Tokens["c_progress"]);
        Assert.False(identity.Ready);
        Assert.Equal(identity.ObjectId, attached.Area.Host);
    }

    [Fact]
    public void ACardTurnedFacedownWhereItLiesKeepsEverything()
    {
        // Ours: rr:flip.2 compares the card types of two faces, and a card back has none.
        var facts = new Facts();
        var world = Board(facts);
        var card = world.CreateCard("ally", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        card.TakeDamage(1);
        card.PlaceTokens("c_charge", 2);
        int copy = card.Incarnation;
        Assert.True(CardFlip.Turn(world, facts, card, new CardTurn.Facing(false), "test", []));
        Assert.False(card.FaceUp);
        Assert.Equal("ally", card.FaceId);
        Assert.Equal((1, 2, copy), (card.Damage, card.Tokens["c_charge"], card.Incarnation));
        Assert.False(CardFlip.Turn(world, facts, card, new CardTurn.Facing(false), "test", []));
    }

    [Rule("rr:flip")]
    [Rule("rr:flip.1")]
    [Rule("rr:double-sided-card")]
    [Fact]
    public void TurningACardOverArrivesAtItsOtherSideOrItsBack()
    {
        // "turn that card upside down so that the face that was faceup is now facedown." A card
        // of three sides flips "any time the faceup side of the card changes", to a side no rule
        // names. "A card is double-sided if neither of its sides has a card back", so it never
        // lies facedown.
        var facts = new Facts();
        var world = Board(facts);
        var area = world.AreaOf(DeckType.SideSchemesArea);
        var one = world.CreateCard("upgrade", area);
        var two = world.CreateCard("sideA,sideB", area);
        var three = world.CreateCard("sideA,sideB,environment", area);
        Assert.Equal(new CardTurn.Facing(false), CardFlip.Over(one));
        Assert.Equal(new CardTurn.Side("sideB"), CardFlip.Over(two));
        Assert.Null(CardFlip.Over(three));
        Assert.False(CardFlip.Changes(two, new CardTurn.Facing(false)));
        Assert.False(CardFlip.Changes(two, new CardTurn.Side("sideA")));
        Assert.False(CardFlip.Changes(two, new CardTurn.Side("environment")));
        one.TurnFaceDown();
        Assert.Equal(new CardTurn.Facing(true), CardFlip.Over(one));
    }

    [Rule("rr:form-change-form.6.2")]
    [Rule("rr:form-change-form.1")]
    [Fact]
    public void AFlipIsAFormChangeWhenAPlayersFormsDiffer()
    {
        var facts = new Facts();
        facts.Forms["gamma"] = "energy";
        var world = Board(facts);
        var identity = world.Seats[0].IdentityCard;
        var form = world.CreateCard("gamma", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), identity.ObjectId, cardOwner: 0));
        var plain = world.CreateCard("upgrade", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), identity.ObjectId, cardOwner: 0));
        var scheme = world.CreateCard("sideA,sideB", world.AreaOf(DeckType.SideSchemesArea));
        Assert.True(CardFlip.ChangesForms(world, facts, form, new CardTurn.Facing(false)));
        Assert.False(CardFlip.ChangesForms(world, facts, form, new CardTurn.Facing(true)));
        Assert.False(CardFlip.ChangesForms(world, facts, plain, new CardTurn.Facing(false)));
        Assert.False(CardFlip.ChangesForms(world, facts, scheme, new CardTurn.Side("sideB")));
        Assert.True(CardFlip.ChangesForms(world, facts, identity, new CardTurn.Side("hero")));
    }

    [Rule("rr:interrupt.3")]
    [Rule("rr:form-change-form.6.2")]
    [Fact]
    public void AScheduledFlipTurnsTheCardInsideItsWindowAndNamesTheOccurrence()
    {
        // The card has not turned when the step is scheduled: an interrupt resolves before its
        // triggering condition does. A flip that changes a form is a form change that never
        // spends the voluntary one; any other flip answers WhenCardFlipped.
        var facts = new Facts();
        facts.Forms["gamma"] = "energy";
        var world = Board(facts);
        var seat = world.Seats[0];
        seat.FormChangedInRound = 4;
        var form = world.CreateCard("gamma", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), seat.IdentityCard.ObjectId, cardOwner: 0));
        form.TurnFaceDown();
        var scheme = world.CreateCard("sideA,sideB", world.AreaOf(DeckType.SideSchemesArea));
        var receipt = new EffectCompletion(1, 2);
        CardFlipOperation.Schedule(world, form, new CardTurn.Facing(true), "test", 0, receipt);
        CardFlipOperation.Schedule(world, scheme, new CardTurn.Side("sideB"), "test", 1, receipt);
        Assert.False(form.FaceUp);
        Assert.Equal("sideA", scheme.FaceId);
        Assert.Equal([Steps.FormChanged, CardFlipOperation.Flipped], world.Agenda.Outstanding.Select(step => step.What));
        Assert.Equal([form.ObjectId, scheme.ObjectId], world.Agenda.Outstanding.Select(step => step.Subject));
        Assert.Equal(0, world.Agenda.Outstanding[0].Seat);

        var events = new List<GameEvent>();
        Assert.Null(Sequence.Work(world, facts, new NoCardAbilities(), events));
        Assert.True(form.FaceUp);
        Assert.Equal("sideB", scheme.FaceId);
        Assert.Equal(2, receipt.Applied);
        Assert.Equal(4, seat.FormChangedInRound);
        Assert.Equal(2, events.OfType<CardsFlipped>().Count(flipped => flipped.Verb == CardFlip.Verb && flipped.FaceUp));
    }

    [Rule("rr:leaves-play.1")]
    [Rule("rr:ability.1")]
    [Fact]
    public void AScheduledFlipOfACardThatLeftPlayDoesNothing()
    {
        // "When a card leaves play ... it is considered to be a new copy of the card", and
        // "Card abilities only interact with cards that are in play".
        var facts = new Facts();
        var world = Board(facts);
        var scheme = world.CreateCard("sideA,sideB", world.AreaOf(DeckType.SideSchemesArea));
        var receipt = new EffectCompletion(1, 1);
        CardFlipOperation.Schedule(world, scheme, new CardTurn.Side("sideB"), "test", 0, receipt);
        Discard.Card(world, scheme, "test", []);
        var events = new List<GameEvent>();
        Assert.Null(Sequence.Work(world, facts, new NoCardAbilities(), events));
        Assert.Equal("sideA", scheme.FaceId);
        Assert.Equal(0, receipt.Applied);
        Assert.Empty(events.OfType<CardsFlipped>());
    }
}

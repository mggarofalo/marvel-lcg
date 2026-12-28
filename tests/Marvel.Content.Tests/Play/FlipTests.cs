using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>The <c>flip</c> effect, run as a support's Action on a dealt Core board with probe cards added.</summary>
public sealed class FlipTests
{
    // 32031a Solid and 32031b Phased: one upgrade of two sides, both "Mass form".
    private const string Solid = "32031a,32031b";
    // 21002 Gamma: an upgrade of one side, "Energy form", which lies facedown until Spectrum changes to it.
    private const string Gamma = "21002";
    // 50105a Holding Cell, an environment, and 50105b Flying Inhuman, an ally.
    private const string HoldingCell = "50105a,50105b";

    private static AbilityRunner Book(string effect, string others = "") => new(AbilityCatalog.Parse($$"""
        { "cards": [ { "card": "{{AuthoredCards.AuntMay}}", "abilities": [ {
            "trigger": { "event": "WhenActionTriggered", "timing": "Action" },
            "effect": {{effect}}
        } ] }{{others}} ] }
        """));

    private static (Game Game, World World, Card Source, Card Probe) Playing(
        AbilityRunner book, string probe, DeckType area, Action<Card>? arrange = null, bool attached = true)
    {
        Card? source = null;
        Card? made = null;
        var (game, world) = ActionAbilitySupportFixtures6.Playing(board =>
        {
            var identity = board.Seats[0].IdentityCard;
            source = board.CreateCard(AuthoredCards.AuntMay, board.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0));
            made = board.CreateCard(probe, attached
                ? board.AreaOf(area, identity.Area.PlayArea, identity.ObjectId, 0)
                : board.AreaOf(area));
            arrange?.Invoke(made);
        }, hero: true, abilities: book);
        return (game, world, source!, made!);
    }

    private static Affordance? Action(Game game, Card source) =>
        game.Pending!.Affordances.SingleOrDefault(item => item.AnchorId == source.ObjectId && item.Verb == Game.ActionVerb);

    [Rule("rr:flip")]
    [Rule("rr:flip.2.1")]
    [Fact]
    public void AFlipTurnsATwoSidedCardOverAndItKeepsItsCounters()
    {
        // "turn that card upside down so that the face that was faceup is now facedown"; with
        // the same card type "the card retains all attached cards, tucked cards, status cards, and tokens."
        var (game, _, source, solid) = Playing(Book("""{"flip":{"card":{"select":{"title":"Solid"}}}}"""),
            Solid, DeckType.UpgradesArea, card => card.PlaceTokens("c_charge", 2));
        game.Resolve(Decision.Take(Action(game, source)!.Id));
        Assert.Equal("32031b", solid.FaceId);
        Assert.True(solid.FaceUp);
        Assert.Equal(2, solid.Tokens["c_charge"]);
    }

    [Rule("rr:initiating-abilities.step.2")]
    [Theory]
    [InlineData("""{"flip":{"card":{"select":{"title":"Solid"}},"to":{"faceUp":"true"}}}""")]
    [InlineData("""{"flip":{"card":{"select":{"title":"Solid"}},"to":{"faceUp":"false"}}}""")]
    [InlineData("""{"flip":{"card":{"select":{"title":"Nobody"}}}}""")]
    public void AFlipThatWouldTurnNoCardIsNotOffered(string effect)
    {
        // "If the card or ability does not have at least one valid target, it cannot be played
        // or initiated." A faceup card is not flipped faceup, and rr:double-sided-card gives a
        // two-sided card no card back to lie facedown on.
        var (game, _, source, solid) = Playing(Book(effect), Solid, DeckType.UpgradesArea);
        Assert.Null(Action(game, source));
        Assert.Equal("32031a", solid.FaceId);
        Assert.True(solid.FaceUp);
    }

    [Rule("rr:flip")]
    [Theory]
    [InlineData("""{"flip":{"card":{"select":{"kind":"upgrade","title":"Gamma"}},"to":{"faceUp":"true"}}}""", false, true)]
    [InlineData("""{"flip":{"card":{"select":{"form":"energy","owner":"you"}},"to":{"faceUp":"false"}}}""", true, false)]
    [InlineData("""{"flip":{"card":{"select":{"kind":"upgrade","title":"Gamma"}}}}""", false, true)]
    [InlineData("""{"flip":{"card":{"select":{"kind":"upgrade","title":"Gamma"}}}}""", true, false)]
    public void AFlipTurnsACardWithABackFaceupOrFacedownWhereItLies(string effect, bool startsFaceUp, bool endsFaceUp)
    {
        // 21001a: "choose a facedown energy form upgrade → flip that card faceup"; 21001b: "turn
        // all your energy form upgrades facedown." The card stays where it is, with what it holds.
        var (game, _, source, gamma) = Playing(Book(effect), Gamma, DeckType.UpgradesArea, card =>
        {
            card.PlaceTokens("c_charge", 1);
            if (!startsFaceUp) card.TurnFaceDown();
        });
        var area = gamma.Area;
        game.Resolve(Decision.Take(Action(game, source)!.Id));
        Assert.Equal(endsFaceUp, gamma.FaceUp);
        Assert.Same(area, gamma.Area);
        Assert.Equal(1, gamma.Tokens["c_charge"]);
    }

    [Rule("rr:flip.2.2")]
    [Fact]
    public void AFlipToAnotherCardTypeDiscardsWhatTheCardHolds()
    {
        // "A different card type from the previous face, all attached cards, tucked cards,
        // status cards, and tokens are discarded from the card." 50105a is an environment and
        // 50105b an ally.
        Card? attached = null;
        var (game, world, source, cell) = Playing(Book("""{"flip":{"card":{"select":{"title":"Holding Cell"}}}}"""),
            HoldingCell, DeckType.EnvironmentArea, card => card.PlaceTokens("c_lock", 3), attached: false);
        attached = world.CreateCard(AuthoredCards.AuntMay, world.AreaOf(DeckType.UpgradesArea, cell.Area.PlayArea, cell.ObjectId, 0));
        game.Resolve(Decision.Take(Action(game, source)!.Id));
        Assert.Equal("50105b", cell.FaceId);
        Assert.Equal(0, cell.Tokens["c_lock"]);
        Assert.Equal(DeckType.DiscardPile, attached.Area.Type);
    }

    [Rule("rr:form-change-form.6.2")]
    [Rule("rr:after")]
    [Fact]
    public void FlippingAFormCardFaceupIsAFormChangeItsOwnResponseAnswers()
    {
        // Changing an additional form "does count as changing form for the purpose of
        // triggering card effects". 21002: "Hero Response: After you change to this form, deal
        // 1 damage to an enemy." The response is read off the card once it shows its face.
        var book = Book("""{"flip":{"card":{"select":{"title":"Gamma"}},"to":{"faceUp":"true"}}}""", $$"""
            , { "card": "{{Gamma}}", "abilities": [ {
                "trigger": { "event": "WhenFormChanged", "timing": "Response", "subject": "this", "form": "hero" },
                "effect": { "dealDamage": { "cards": "theVillain", "amount": 1 } }
            } ] }
            """);
        var (game, world, source, gamma) = Playing(book, Gamma, DeckType.UpgradesArea, card => card.TurnFaceDown());
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        int round = game.Round;
        game.Resolve(Decision.Take(Action(game, source)!.Id));
        Assert.True(gamma.FaceUp);
        Assert.NotEqual(round, world.Seats[0].FormChangedInRound);
        var response = Assert.Single(game.Pending!.Affordances, item => item.AnchorId == gamma.ObjectId);
        game.Resolve(Decision.Take(response.Id));
        Assert.Equal(1, villain.Damage);
    }

    [Rule("rr:form-change-form.6.2")]
    [Fact]
    public void FlippingAFormCardFacedownDoesNotAnswerAfterYouChangeToThisForm()
    {
        // The card that turned facedown shows no face, so "after you change to this form" is
        // not true of it and its ability is not active.
        var book = Book("""{"flip":{"card":{"select":{"form":"energy"}},"to":{"faceUp":"false"}}}""", $$"""
            , { "card": "{{Gamma}}", "abilities": [ {
                "trigger": { "event": "WhenFormChanged", "timing": "Response", "subject": "this", "form": "hero" },
                "effect": { "dealDamage": { "cards": "theVillain", "amount": 1 } }
            } ] }
            """);
        var (game, _, source, gamma) = Playing(book, Gamma, DeckType.UpgradesArea);
        game.Resolve(Decision.Take(Action(game, source)!.Id));
        Assert.False(gamma.FaceUp);
        Assert.DoesNotContain(game.Pending!.Affordances, item => item.AnchorId == gamma.ObjectId);
    }

    [Rule("rr:triggering-condition")]
    [Fact]
    public void AFlipThatChangesNoFormAnswersWhenCardFlippedOnTheSideThatThenShows()
    {
        // 39003b: "Forced Response: After The Champion flips to this side, each player draws 1
        // card." The row is on the side the flip arrives at.
        var book = Book("""{"flip":{"card":{"select":{"title":"Holding Cell"}}}}""", """
            , { "card": "50105b", "abilities": [ {
                "trigger": { "event": "WhenCardFlipped", "timing": "ForcedResponse", "subject": "this" },
                "effect": { "dealDamage": { "cards": "theVillain", "amount": 2 } }
            } ] }
            """);
        var (game, world, source, _) = Playing(book, HoldingCell, DeckType.EnvironmentArea, attached: false);
        game.Resolve(Decision.Take(Action(game, source)!.Id));
        Assert.Equal(2, world.TheCardIn(DeckType.VillainArea)!.Damage);
    }

    [Theory]
    [InlineData("""{"seq":[{"flip":{"card":{"select":{"title":"Solid"}}}},{"draw":{"player":"you","count":1}}]}""")]
    [InlineData("""{"then":{"effect":{"flip":{"card":{"select":{"title":"Solid"}}}},"then":{"draw":{"player":"you","count":1}}}}""")]
    [InlineData("""{"and":[{"flip":{"card":{"select":{"title":"Solid"}}}},{"draw":{"player":"you","count":1}}]}""")]
    [InlineData("""{"forEach":{"count":2,"effect":{"flip":{"card":{"select":{"title":"Solid"}}}}}}""")]
    public void AnEffectThatCouldFollowAFlipIsRefusedBeforeTheAbilityIsOffered(string effect)
    {
        // No projection follows a flip, so a later step would be judged on a board that is no
        // longer the board. That refusal is ours.
        Card? solid = null;
        var error = Assert.Throws<RulesNotImplementedException>(() =>
            Playing(Book(effect), Solid, DeckType.UpgradesArea, card => solid = card));
        Assert.Contains("flip", error.Message);
        Assert.Equal("32031a", solid!.FaceId);
    }

    [Fact]
    public void AFlipLastInASequenceAndInsideAChoiceIsOffered()
    {
        var (game, world, source, solid) = Playing(Book("""
            {"seq":[{"dealDamage":{"cards":"theVillain","amount":1}},
                    {"chooseCard":{"from":{"select":{"form":"mass"}},"effect":{"flip":{"card":"chosen"}}}}]}
            """), Solid, DeckType.UpgradesArea);
        game.Resolve(Decision.Take(Action(game, source)!.Id));
        game.Resolve(Decision.Take(Assert.Single(game.Pending!.Affordances, item => item.AnchorId == solid.ObjectId).Id));
        Assert.Equal(1, world.TheCardIn(DeckType.VillainArea)!.Damage);
        Assert.Equal("32031b", solid.FaceId);
    }

    [Rule("rr:flip.1")]
    [Fact]
    public void FlippingACardOfThreeSidesRaises()
    {
        // "A foldable, 'three-sided' card is considered to have flipped any time the faceup side
        // of the card changes": the rule does not say which side a flip arrives at.
        var error = Assert.Throws<RulesNotImplementedException>(() => Playing(
            Book("""{"flip":{"card":{"select":{"kind":"upgrade","controller":"you"}}}}"""),
            "32031a,32031b,21002", DeckType.UpgradesArea));
        Assert.Contains("3 sides", error.Message);
    }

    [Fact]
    public void TheOfferDescribesTheFlip()
    {
        var (game, _, source, _) = Playing(Book("""{"flip":{"card":{"select":{"title":"Gamma"}},"to":{"faceUp":"true"}}}"""),
            Gamma, DeckType.UpgradesArea, card => card.TurnFaceDown());
        Assert.Equal("Flip all cards titled Gamma faceup.", Action(game, source)!.Description);
    }

    [Rule("rr:flip")]
    [Theory]
    // The criterion keeps the cards lying the way asked; without it both are kept.
    [InlineData(""" "kind":"upgrade","title":"Gamma","faceUp":"true" """, true, true)]
    [InlineData(""" "kind":"upgrade","title":"Gamma","faceUp":"true" """, false, false)]
    [InlineData(""" "kind":"upgrade","title":"Gamma","faceUp":"false" """, false, true)]
    [InlineData(""" "kind":"upgrade","title":"Gamma","faceUp":"false" """, true, false)]
    [InlineData(""" "kind":"upgrade","title":"Gamma" """, false, true)]
    // A form is granted by a faceup card; with faceUp false the criterion keeps the facedown cards whose face would grant it.
    [InlineData(""" "form":"energy" """, true, true)]
    [InlineData(""" "form":"energy" """, false, false)]
    [InlineData(""" "form":"energy","faceUp":"false" """, false, true)]
    [InlineData(""" "form":"energy","faceUp":"false" """, true, false)]
    [InlineData(""" "form":"mass","faceUp":"false" """, false, false)]
    public void TheFaceUpCriterionKeepsCardsLyingOneWay(string criteria, bool faceUp, bool selected)
    {
        var (game, _, source, _) = Playing(
            Book("{\"if\":{\"test\":{\"exists\":{\"select\":{" + criteria + "}}},\"then\":{\"dealDamage\":{\"cards\":\"theVillain\",\"amount\":1}}}}"),
            Gamma, DeckType.UpgradesArea, card => { if (!faceUp) card.TurnFaceDown(); });
        Assert.Equal(selected, Action(game, source) is not null);
    }

    [Rule("rr:form-change-form.6.2")]
    [Fact]
    public void AFacedownFormUpgradeIsChosenAndFlippedFaceupAndItsResponseAnswers()
    {
        // 21001a: "choose a facedown energy form upgrade → flip that card faceup to change to that
        // energy form", and 21002: "After you change to this form, deal 1 damage to an enemy."
        string gamma = $$"""
            , { "card": "{{Gamma}}", "abilities": [ {
                "trigger": { "event": "WhenFormChanged", "timing": "ForcedResponse", "subject": "this" },
                "effect": { "dealDamage": { "cards": "theVillain", "amount": 1 } }
            } ] }
            """;
        var (game, world, source, card) = Playing(
            Book("""{"chooseCard":{"from":{"select":{"kind":"upgrade","form":"energy","faceUp":"false","controller":"you"}},"effect":{"flip":{"card":"chosen","to":{"faceUp":"true"}}}}}""", gamma),
            Gamma, DeckType.UpgradesArea, made => made.TurnFaceDown());
        game.Resolve(Decision.Take(Action(game, source)!.Id));
        if (!card.FaceUp)
            game.Resolve(Decision.Take(Assert.Single(game.Pending!.Affordances, item => item.AnchorId == card.ObjectId).Id));
        Assert.True(card.FaceUp);
        Assert.Equal(1, world.TheCardIn(DeckType.VillainArea)!.Damage);
    }

    [Theory]
    [InlineData("""{"select":{"in":"yourDiscardPile","faceUp":"true"}}""", "only of the cards in play")]
    [InlineData("""{"select":{"kind":"upgrade","faceUp":"down"}}""", "expected 'true' or 'false'")]
    public void AFaceUpCriterionTheLoaderCannotReadIsRefused(string selection, string message)
    {
        var error = Assert.ThrowsAny<Exception>(() => Book("{\"dealDamage\":{\"cards\":" + selection + ",\"amount\":1}}"));
        Assert.Contains(message, error.Message, StringComparison.Ordinal);
    }
}

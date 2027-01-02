using Marvel.Cards.Binding;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Soundness;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Cards;

/// <summary>The word <c>area</c>: how a row names a declared area, and what binding it to the setup dataset refuses.</summary>
public sealed class DeclaredAreaLoweringTests
{
    private const string Trigger = """{"event":"WhenActionTriggered","timing":"Action","subject":"this"}""";

    private static readonly AreaDeclaration Deck = SoundnessDeclaredAreas.Declarations[0];
    private static readonly AreaDeclaration Pile = SoundnessDeclaredAreas.Declarations[1];

    private static AbilityBook Row(string effect, string card = "test") =>
        AbilityCatalog.Parse($$"""{"cards":[{"card":"{{card}}","abilities":[{"trigger":{{Trigger}},"effect":{{effect}}}]}]}""");

    private static AbilityEffect Bound(string effect) =>
        Assert.Single(AbilityLowering.Book(Row(effect), SoundnessDeclaredAreas.Declarations).On("test")).Effect;

    [Fact]
    [Rule("rr:in-play-and-out-of-play.4")]
    public void TheWordStandsWhereAPlaceStandsAndCarriesItsDeclaration()
    {
        // "Card abilities only interact with, and can only target, cards that are in play, unless
        // the ability text specifically refers to an out-of-play area or element."
        var top = Assert.IsType<AbilityEffect.MoveCard>(Bound(
            """{"moveCard":{"card":{"topOf":{"area":"vault_deck"}},"to":{"area":"the_vault"}}}"""));
        var deck = Assert.IsType<AbilityDeck.Declared>(Assert.IsType<AbilityCardSelection.TopOf>(top.Cards).Deck);
        Assert.Equal(new AbilityDeclaredArea("vault_deck", Deck), deck.Area);
        Assert.Equal(AbilityMoveDestination.Declared, top.To);
        Assert.Null(top.Position);
        Assert.Equal(new AbilityDeclaredArea("the_vault", Pile), top.DeclaredArea);
        Assert.Equal(DeckType.DeclaredPile, top.DeclaredArea!.Type);

        var shuffled = Assert.IsType<AbilityEffect.MoveCard>(Bound(
            """{"moveCard":{"cards":{"select":{"in":{"area":"vault_discard_pile"},"kind":"sideScheme"}},"to":{"area":"vault_deck"},"position":"shuffled"}}"""));
        var filter = Assert.IsType<AbilityCardSelection.Filtered>(shuffled.Cards).Filter;
        Assert.Equal([AbilitySearchArea.Declared], filter.Areas);
        // A deck's discard pile is named by its own id and bound to the deck's declaration.
        Assert.Equal(new AbilityDeclaredArea("vault_discard_pile", Deck), filter.DeclaredArea);
        Assert.Equal(DeckType.DeclaredDiscardPile, filter.DeclaredArea!.Type);
        Assert.True(filter.OutOfPlay);
        Assert.False(filter.ReadsHiddenArea);
        Assert.Equal(AbilityDeckPosition.Shuffled, shuffled.Position);
        Assert.Equal(DeckType.DeclaredDeck, shuffled.DeclaredArea!.Type);
    }

    [Fact]
    public void APlaceIsPhrasedByItsPrintedNameWithItsArticleWhenItHasOne()
    {
        // The wording is ours; the names are the declaration's.
        var place = Assert.IsType<AbilityEffect.MoveCard>(Bound("""{"moveCard":{"card":{"topOf":{"area":"vault_deck"}},"to":{"area":"the_vault"}}}"""));
        var shuffle = Assert.IsType<AbilityEffect.MoveCard>(Bound(
            """{"moveCard":{"cards":{"select":{"in":{"area":"vault_discard_pile"}}},"to":{"area":"vault_deck"},"position":"shuffled"}}"""));

        Assert.Equal("Put Hulk into The Vault", AbilityMoveDescription.Instruction(place, "Hulk"));
        Assert.Equal("put into The Vault", AbilityMoveDescription.Purpose(place));
        Assert.Equal("Shuffle Hulk into the vault deck", AbilityMoveDescription.Instruction(shuffle, "Hulk"));
        Assert.Equal("the vault deck", AbilitySelectionPhrase.Deck(((AbilityCardSelection.TopOf)place.Cards).Deck));
        Assert.Contains("in the vault discard pile", AbilitySelectionPhrase.Of(shuffle.Cards), StringComparison.Ordinal);
    }

    [Theory]
    [Rule("rr:deck.1")]
    // An id the setup dataset does not declare.
    [InlineData("""{"moveCard":{"card":"this","to":{"area":"nowhere"}}}""", "no area 'nowhere' is declared in the setup dataset")]
    [InlineData("""{"reveal":{"topOf":{"area":"nowhere"}}}""", "no area 'nowhere' is declared")]
    // rr:deck.1: "The order of cards within a deck cannot be altered unless a player is instructed
    // to do so": only a deck has a top, and a card enters one only by the shuffle the move names.
    [InlineData("""{"reveal":{"topOf":{"area":"the_vault"}}}""", "'the_vault' is declared as a pile; only a deck has a top card")]
    [InlineData("""{"reveal":{"topOf":{"area":"vault_discard_pile"}}}""", "declared as a discard pile")]
    [InlineData("""{"moveCard":{"card":"this","to":{"area":"the_vault"},"position":"shuffled"}}""", "only a deck has a top card or is shuffled into")]
    [InlineData("""{"moveCard":{"card":"this","to":{"area":"vault_deck"}}}""", "a card enters it only 'shuffled'")]
    [InlineData("""{"dealDamage":{"cards":"theVillain","amount":{"count":{"select":{"in":{"area":"vault_deck"}}}}}}""", "declared as a deck, which is hidden")]
    public void BindingRefusesAnUndeclaredIdAndAUseThatDoesNotFitTheKind(string effect, string refusal)
    {
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Book(Row(effect), SoundnessDeclaredAreas.Declarations));

        Assert.Contains(refusal, failure.Message, StringComparison.Ordinal);
        Assert.Equal("test", failure.Location!.Card);
        Assert.EndsWith("/area", failure.Location!.Path, StringComparison.Ordinal);
    }

    [Theory]
    [Rule("rr:move.1")]
    [InlineData("""{"moveCard":{"card":"this","to":{"area":"vault_deck"},"position":"top"}}""", "only your deck takes a 'top' or 'bottom' position")]
    [InlineData("""{"moveCard":{"card":"this","to":{"area":"vault_deck"},"position":"bottom"}}""", "only your deck takes a 'top' or 'bottom' position")]
    // rr:move.1: "When an element moves, it cannot move to its same (current) placement."
    [InlineData("""{"moveCard":{"cards":{"select":{"in":{"area":"the_vault"}}},"to":{"area":"the_vault"}}}""", "cannot move to the area it is selected from (rr:move.1)")]
    [InlineData("""{"moveCard":{"cards":{"select":{"in":{"area":"the_vault"}}},"to":"yourHand"}}""", "does not move into your hand or deck")]
    [InlineData("""{"moveCard":{"card":{"topOf":{"area":"vault_deck"}},"to":"yourHand"}}""", "does not move into your hand or deck")]
    [InlineData("""{"dealDamage":{"cards":"theVillain","amount":{"count":{"select":{"in":["encounterDiscardPile",{"area":"the_vault"}]}}}}}""", "a declared area is selected alone")]
    [InlineData("""{"dealDamage":{"cards":"theVillain","amount":{"count":{"select":{"in":{"zone":"the_vault"}}}}}}""", "'zone' is not an area a selection reads")]
    [InlineData("""{"discard":{"topOf":{"area":"vault_deck"}}}""", "a discard does not take a declared deck's top")]
    [InlineData("""{"shuffle":{"area":"vault_deck"}}""", "at 'effect/shuffle'")]
    [InlineData("""{"search":{"in":{"area":"vault_deck"},"for":{},"then":{"moveCard":{"card":"chosen","to":"yourHand"}}}}""", "at 'effect/search/in'")]
    [InlineData("""{"putIntoPlay":{"card":{"topOf":{"area":"vault_deck"}},"where":"printedDestination"}}""", "at 'effect/putIntoPlay/card")]
    public void TheLoweringRefusesTheFormsNoRowNeedsYet(string effect, string refusal)
    {
        // Which forms are built is ours: each refused one waits for a printed card that needs it.
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Book(Row(effect), SoundnessDeclaredAreas.Declarations));

        Assert.Contains(refusal, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ARowLowersOnItsOwnAndThenCarriesNoDeclaration()
    {
        // A row read before any setup dataset is known names the id and nothing else: it can be
        // classed and digested, and cannot be phrased or run.
        var program = AbilityLowering.Book(Row("""{"moveCard":{"card":{"topOf":{"area":"anything_at_all"}},"to":{"area":"some_pile"}}}"""));
        var move = Assert.IsType<AbilityEffect.MoveCard>(Assert.Single(program.On("test")).Effect);

        Assert.False(program.AreasBound);
        Assert.Equal(new AbilityDeclaredArea("some_pile", null), move.DeclaredArea);
        Assert.Throws<InvalidOperationException>(() => move.DeclaredArea!.Phrase);
        Assert.Throws<InvalidOperationException>(() => move.DeclaredArea!.Type);
        Assert.Equal(["anything_at_all", "some_pile"], program.AreasNamed["test"]);
    }

    [Fact]
    public void ABoundBookRecordsTheIdsEachFaceNamesAndNothingForAFaceThatNamesNone()
    {
        var program = AbilityLowering.Book(AbilityCatalog.Parse("""
            {"cards":[
              {"card":"a","abilities":[{"trigger":TRIGGER,"effect":{"reveal":{"topOf":{"area":"vault_deck"}}}},
                                       {"trigger":TRIGGER,"effect":{"moveCard":{"card":"this","to":{"area":"the_vault"}}}}]},
              {"card":"b","abilities":[{"trigger":TRIGGER,"effect":{"dealDamage":{"cards":"theVillain","amount":1}}}]}]}
            """.Replace("TRIGGER", Trigger, StringComparison.Ordinal)), SoundnessDeclaredAreas.Declarations);

        Assert.True(program.AreasBound);
        Assert.Equal(["the_vault", "vault_deck"], program.AreasNamed["a"]);
        Assert.False(program.AreasNamed.ContainsKey("b"));
        // The shipped book, bound to the shipped declarations: the eight Rise of Red Skull faces that name a deck.
        Assert.True(AuthoredCards.Program.AreasBound);
        Assert.Equal(
            ["04060", "04061a", "04062b", "04063b"],
            AuthoredCards.Program.AreasNamed.Where(named => named.Value.SequenceEqual(["experimental_weapons_deck"])).Select(named => named.Key).Order(StringComparer.Ordinal));
        Assert.Equal(
            ["04128a", "04128b", "04129a", "04129b"],
            AuthoredCards.Program.AreasNamed.Where(named => named.Value.SequenceEqual(["side_scheme_deck"])).Select(named => named.Key).Order(StringComparer.Ordinal));
        Assert.Equal(8, AuthoredCards.Program.AreasNamed.Count);
    }

    [Theory]
    [InlineData("""{"event":"WhenAttackEnds","timing":"Response","actor":{"in":{"area":"the_vault"}}}""")]
    public void ATriggerRoleNamesNoArea(string trigger)
    {
        string json = """{"cards":[{"card":"test","abilities":[{"trigger":""" + trigger
            + ""","effect":{"dealDamage":{"cards":"this","amount":1}}}]}]}""";

        Assert.Throws<AbilityException>(() => AbilityLowering.Book(AbilityCatalog.Parse(json), SoundnessDeclaredAreas.Declarations));
    }

    [Fact]
    public void AnAttachToNamesNoDeclaredArea()
    {
        // An attachTo is lowered where no book's binder stands, so the shared refusal answers.
        string json = """{"cards":[{"card":"test","attachTo":{"select":{"in":{"area":"the_vault"}}},"abilities":[]}]}""";

        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Book(AbilityCatalog.Parse(json), SoundnessDeclaredAreas.Declarations));

        Assert.Contains("a declared area is named only in an ability's effect, cost or condition", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMacroTraceSurvivesABinderOnTheLocation()
    {
        // The macro trace is keyed by a fresh location; a bound lowering must still find it.
        string json = """
            {"macros":{"vaulted":{"params":{},"body":{"moveCard":{"card":"this","to":{"area":"the_vault"}}}}},
             "cards":[{"card":"test","abilities":[{"trigger":TRIGGER,"effect":{"use":{"vaulted":{}}}}]}]}
            """.Replace("TRIGGER", Trigger, StringComparison.Ordinal);

        var program = AbilityLowering.Book(AbilityCatalog.Parse(json), SoundnessDeclaredAreas.Declarations);

        Assert.NotNull(program.ExpansionAt("test", 0, "effect"));
        Assert.Equal(["the_vault"], program.AreasNamed["test"]);
    }

    [Fact]
    public void AGameMustBringEveryAreaItsDealtCardsName()
    {
        var program = AbilityLowering.Book(Row("""{"moveCard":{"card":"this","to":{"area":"the_vault"}}}"""), SoundnessDeclaredAreas.Declarations);
        var brought = new AreaDeclarations(SoundnessDeclaredAreas.Declarations.Select(declaration => new BroughtArea(declaration, World.Scenario)));
        var other = new AreaDeclarations([new BroughtArea(Deck, World.Scenario)]);

        AbilityAreaDeal.Require(program, ["test", "untouched"], brought);
        AbilityAreaDeal.Require(program, ["untouched"], AreaDeclarations.Empty);
        var refused = Assert.Throws<RulesNotImplementedException>(() => AbilityAreaDeal.Require(program, ["untouched", "test"], other));
        Assert.Contains("'test' names the declared area 'the_vault', which no scenario, encounter set or identity of this game brings",
            refused.Message, StringComparison.Ordinal);
        // The discard pile's id is brought with its deck.
        var pile = AbilityLowering.Book(Row("""{"moveCard":{"cards":{"select":{"in":{"area":"vault_discard_pile"}}},"to":"removedFromGame"}}"""),
            SoundnessDeclaredAreas.Declarations);
        AbilityAreaDeal.Require(pile, ["test"], other);
    }

    [Fact]
    public void ABookLoweredAloneCannotDealACardThatNamesAnArea()
    {
        var unbound = AbilityLowering.Book(Row("""{"moveCard":{"card":"this","to":{"area":"the_vault"}}}"""));
        var brought = new AreaDeclarations(SoundnessDeclaredAreas.Declarations.Select(declaration => new BroughtArea(declaration, World.Scenario)));

        Assert.Throws<InvalidOperationException>(() => AbilityAreaDeal.Require(unbound, ["test"], brought));
        AbilityAreaDeal.Require(unbound, ["untouched"], brought);
    }
}

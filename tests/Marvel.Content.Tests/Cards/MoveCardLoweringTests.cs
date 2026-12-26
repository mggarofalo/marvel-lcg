using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Cards;

public sealed class MoveCardLoweringTests
{
    private static readonly AbilityLocation Location = new("01005", 0, "effect");

    [Rule("rr:move")]
    [Theory]
    [InlineData("card", false)]
    [InlineData("cards", true)]
    public void TheSelectionKeyNamesOneCardOrEach(string key, bool each)
    {
        // rr:move: "Some abilities allow players to move game elements, such as cards".
        var move = Lower($$"""{"{{key}}":"this","to":"ownerHand"}""");
        Assert.Equal(new AbilityEffect.MoveCard(
            new AbilityCardSelection.Bound(AbilityCardBinding.This), AbilityMoveDestination.OwnerHand, null, each), move);
    }

    [Theory]
    [InlineData("""{"to":"ownerHand"}""")]
    [InlineData("""{"card":"this","cards":"this","to":"ownerHand"}""")]
    public void AMoveNamesExactlyOneSelection(string fields)
    {
        var error = Assert.Throws<AbilityException>(() => Lower(fields));
        Assert.Contains("a move names either the 'card' or the 'cards' it moves", error.Message, StringComparison.Ordinal);
    }

    [Rule("rr:deck.1")]
    [Theory]
    [InlineData("yourDeck", "top", AbilityDeckPosition.Top)]
    [InlineData("yourDeck", "bottom", AbilityDeckPosition.Bottom)]
    [InlineData("ownerDeck", "shuffled", AbilityDeckPosition.Shuffled)]
    [InlineData("encounterDeck", "shuffled", AbilityDeckPosition.Shuffled)]
    public void ADeckDestinationNamesItsPosition(string to, string position, AbilityDeckPosition expected)
    {
        // rr:deck.1 gives every deck an order, so a move into one says where the card goes.
        var move = Lower($$"""{"card":"this","to":"{{to}}","position":"{{position}}"}""");
        Assert.Equal(expected, move.Position);
    }

    [Fact]
    public void ADeckDestinationWithoutAPositionIsRejected()
    {
        var error = Assert.Throws<AbilityException>(() => Lower("""{"card":"this","to":"yourDeck"}"""));
        Assert.Contains("a move into a deck needs a 'position'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("removedFromGame")]
    [InlineData("yourHand")]
    [InlineData("ownerHand")]
    [InlineData("ownerDiscardPile")]
    public void OnlyADeckTakesAPosition(string to)
    {
        var error = Assert.Throws<AbilityException>(() => Lower($$"""{"card":"this","to":"{{to}}","position":"top"}"""));
        Assert.Contains("effect/moveCard/position", error.Message, StringComparison.Ordinal);
        Assert.Contains("only a move into a deck takes a 'position'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("ownerDeck", "top")]
    [InlineData("ownerDeck", "bottom")]
    [InlineData("encounterDeck", "top")]
    [InlineData("encounterDeck", "bottom")]
    public void OnlyYourDeckTakesATopOrBottomPosition(string to, string position)
    {
        var error = Assert.Throws<AbilityException>(() =>
            Lower($$"""{"card":"this","to":"{{to}}","position":"{{position}}"}"""));
        Assert.Contains("effect/moveCard/position", error.Message, StringComparison.Ordinal);
        Assert.Contains("only your deck takes a 'top' or 'bottom' position", error.Message, StringComparison.Ordinal);
    }

    [Rule("rr:deck.1")]
    [Fact]
    public void EveryDestinationAndPositionEitherLowersToAPerformedMoveOrIsRefused()
    {
        // The pairs the move execution performs; lowering refuses every other pair,
        // so no game reaches a move the engine cannot make.
        var performed = new HashSet<(string, string?)>
        {
            ("removedFromGame", null), ("yourHand", null), ("ownerHand", null), ("ownerDiscardPile", null),
            ("yourDeck", "top"), ("yourDeck", "bottom"), ("yourDeck", "shuffled"),
            ("ownerDeck", "shuffled"), ("encounterDeck", "shuffled"),
        };
        foreach (string to in new[] { "removedFromGame", "yourHand", "ownerHand", "ownerDiscardPile", "yourDeck", "ownerDeck", "encounterDeck" })
        {
            foreach (string? position in new[] { null, "top", "bottom", "shuffled" })
            {
                string at = position is null ? "" : $$""","position":"{{position}}" """;
                string fields = $$"""{"card":"this","to":"{{to}}"{{at}}}""";
                if (performed.Contains((to, position))) Lower(fields);
                else Assert.Throws<AbilityException>(() => Lower(fields));
            }
        }
    }

    [Fact]
    public void AnUnknownPositionIsRejected()
    {
        var error = Assert.Throws<AbilityException>(() =>
            Lower("""{"card":"this","to":"yourDeck","position":"middle"}"""));
        Assert.Contains("'middle' is not a supported deck position", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMoveCostReturnsOnlyThisCardToItsOwnersHand()
    {
        Assert.IsType<AbilityCost.ReturnSourceToHand>(Cost("""{"card":"this","to":"ownerHand"}"""));
        foreach (var fields in new[]
                 {
                     """{"cards":"this","to":"ownerHand"}""",
                     """{"card":"this","to":"yourHand"}""",
                     """{"card":"chosen","to":"ownerHand"}""",
                 })
        {
            var error = Assert.Throws<AbilityException>(() => Cost(fields));
            Assert.Contains("a moveCard cost may only return this card to its owner's hand", error.Message, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("removedFromGame", null, "Remove this card from the game", "remove from the game")]
    [InlineData("yourHand", null, "Add this card to your hand", "add to your hand")]
    [InlineData("ownerHand", null, "Return this card to its owner's hand", "return to its owner's hand")]
    [InlineData("ownerDiscardPile", null, "Place this card in its owner's discard pile", "place in its owner's discard pile")]
    [InlineData("yourDeck", "top", "Place this card on top of your deck", "place on top of your deck")]
    [InlineData("yourDeck", "bottom", "Place this card on the bottom of your deck", "place on the bottom of your deck")]
    [InlineData("ownerDeck", "shuffled", "Shuffle this card into its owner's deck", "shuffle into its owner's deck")]
    [InlineData("encounterDeck", "shuffled", "Shuffle this card into the encounter deck", "shuffle into the encounter deck")]
    public void EveryDestinationIsDescribedInOnePlace(string to, string? position, string summary, string purpose)
    {
        string at = position is null ? "" : $$""","position":"{{position}}" """;
        var move = Lower($$"""{"card":"this","to":"{{to}}"{{at}}}""");
        Assert.Equal(summary, AbilityMoveDescription.Summary(move));
        Assert.Equal(purpose, AbilityMoveDescription.Purpose(move));
        Assert.Equal(summary.Replace("this card", "Hulk", StringComparison.Ordinal),
            AbilityMoveDescription.Instruction(move, "Hulk"));
    }

    [Fact]
    public void OnlyABoundSelectionHasASummary()
    {
        Assert.Null(AbilityMoveDescription.Summary(Lower("""{"cards":{"titled":"Hulk"},"to":"ownerHand"}""")));
        Assert.Equal("Add the chosen card to your hand",
            AbilityMoveDescription.Summary(Lower("""{"card":"chosen","to":"yourHand"}""")));
    }

    private static AbilityEffect.MoveCard Lower(string fields) =>
        Assert.IsType<AbilityEffect.MoveCard>(AbilityLowering.Effect(Map(fields), Location));

    private static AbilityCost Cost(string fields) =>
        AbilityLowering.Cost(Map(fields), new AbilityLocation("01005", 0, "cost"));

    private static AbilityValue.Map Map(string fields)
    {
        var effect = AbilityCatalog.Parse($$$"""
            {"cards":[{"card":"01005","abilities":[{
              "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
              "effect":{"moveCard":{{{fields}}}}
            }]}]}
            """).Abilities[0].Effect;
        return new AbilityValue.Map(
            new Dictionary<string, AbilityValue>(StringComparer.Ordinal) { [effect.Kind] = effect.Argument });
    }
}

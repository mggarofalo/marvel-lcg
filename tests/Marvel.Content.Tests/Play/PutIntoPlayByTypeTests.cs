using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Rules;
using Marvel.Rules.Play;
using Marvel.Rules.Setup;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

// Synthetic rows on printed cards; these do not change what any card does.
public sealed class PutIntoPlayByTypeTests
{
    private const string Shocker = """{"select":{"in":"encounterDiscardPile","title":"Shocker"}}""";
    private const string NickFury = """{"select":{"in":"yourDiscardPile","title":"Nick Fury"}}""";

    [Theory]
    [Rule("rr:minion")]
    [Rule("rr:engage")]
    [InlineData(0)]
    [InlineData(1)]
    public void AMinionEngagesThePlayerResolvingTheAbilityWhenTheRowNamesNoPlayer(int resolver)
    {
        // rr:engage: "Unless otherwise specified by the encounter card itself, or by the effect
        // that put the minion into play, a minion engages the player who revealed it or put it
        // into play."
        var (f, source) = Board("{\"putIntoPlay\":{\"card\":" + Shocker + "}}", resolver);
        var minion = f.Card("01103", DeckType.EncounterDiscardPile);

        Use(f, source, resolver);

        Assert.Equal(DeckType.EngagedEnemiesArea, minion.Area.Type);
        Assert.Equal(resolver, minion.Area.PlayArea.Player);
    }

    [Fact]
    [Rule("rr:engage")]
    public void AMinionEngagesThePlayerTheRowNames()
    {
        // rr:engage lets "the effect that put the minion into play" say who: here the first
        // player, while the second player resolves the ability.
        var (f, source) = Board("{\"putIntoPlay\":{\"card\":" + Shocker + ",\"player\":\"firstPlayer\"}}", resolver: 1);
        var minion = f.Card("01103", DeckType.EncounterDiscardPile);
        Assert.Equal(0, f.World.FirstPlayer);

        Use(f, source, resolver: 1);

        Assert.Equal(DeckType.EngagedEnemiesArea, minion.Area.Type);
        Assert.Equal(0, minion.Area.PlayArea.Player);
    }

    [Theory]
    [Rule("rr:play-put-into-play")]
    [InlineData(null, 1)]
    [InlineData("firstPlayer", 0)]
    public void AnAllyEntersThePlayAreaOfThePlayerItEntersFor(string? player, int seat)
    {
        // rr:play-put-into-play: the card "enters play" without being played; an ally is a
        // player card and enters a player's play area under that player's control.
        string named = player is null ? string.Empty : $",\"player\":\"{player}\"";
        var (f, source) = Board("{\"putIntoPlay\":{\"card\":" + NickFury + named + "}}", resolver: 1);
        var ally = f.World.CreateCard("01084",
            f.World.AreaOf(DeckType.DiscardPile, PlayArea.Of(1), cardOwner: 1));

        Use(f, source, resolver: 1);

        Assert.Equal(DeckType.AlliesArea, ally.Area.Type);
        Assert.Equal(seat, ally.Area.PlayArea.Player);
    }

    [Fact]
    [Rule("rr:play-put-into-play")]
    public void ATypeNoRowPutsIntoPlayRaisesInsteadOfLandingSomewhere()
    {
        // The rules give a support a place only when it is played; where one put into play
        // by an ability goes, and under whose control, is not implemented.
        var (f, source) = Board("""{"putIntoPlay":{"card":{"select":{"in":"yourDiscardPile","title":"Avengers Mansion"}}}}""", resolver: 0);
        f.World.CreateCard("01091", f.World.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0));

        var error = Assert.Throws<RulesNotImplementedException>(() => Use(f, source, resolver: 0));

        Assert.Contains("a Support, into play", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    [Rule("rr:event")]
    [Rule("rr:in-play-and-out-of-play.1")]
    public void ACardOfATypeThatIsNeverInPlayStaysWhereItIs()
    {
        // rr:event: "the event is not in play". rr:in-play-and-out-of-play.1 lists the player
        // card types that are in play, and an event is not one. That putting one into play
        // does nothing is ours.
        var (f, source) = Board("""{"putIntoPlay":{"card":{"select":{"in":"yourDiscardPile","title":"Great Responsibility"}}}}""", resolver: 0);
        var played = f.World.CreateCard("01061", f.World.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0));

        Use(f, source, resolver: 0);

        Assert.Equal(DeckType.DiscardPile, played.Area.Type);
    }

    [Fact]
    [Rule("rr:initiating-abilities")]
    public void AnAbilityWhoseCardIsNotThereIsNotOffered()
    {
        // rr:initiating-abilities: an ability that cannot change the game state cannot be
        // initiated. With no Shocker in the discard pile nothing can enter play.
        var (f, source) = Board("{\"putIntoPlay\":{\"card\":" + Shocker + "}}", resolver: 0);

        Assert.DoesNotContain(f.Runner.Actions(f.World, 0), action => action.Card == source.ObjectId);
    }

    [Fact]
    [Rule("pack:mc11:areas")]
    public void OnlyAVillainEntersAGameArea()
    {
        // pack:mc11:areas adds a villain to a player's own game area; an ally found by a row
        // that names the game area is not put into that player's play area instead.
        var (f, source) = Board("{\"putIntoPlay\":{\"card\":" + NickFury + ",\"where\":\"yourGameArea\"}}", resolver: 0);
        var ally = f.World.CreateCard("01084", f.World.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0));

        Assert.Throws<RulesNotImplementedException>(() => Use(f, source, resolver: 0));

        Assert.Equal(DeckType.DiscardPile, ally.Area.Type);
    }

    [Fact]
    [Rule("rr:first-player.2")]
    public void ACardNoPlayerResolvesEntersAMinionForTheFirstPlayer()
    {
        // rr:first-player.2: "If an encounter card requires a card ability to be resolved, a
        // game function to be performed, or a choice to be made but does not specify which
        // player should act, the first player does so." A scenario card resolved with no
        // player, as a main scheme's Setup is, puts a minion into play naming no player.
        var f = AbsorbingManFixture.Create(players: 2, extra:
            """{"card":"02027","abilities":[{"trigger":{"timing":"WhenRevealed","event":"WhenCardRevealed","subject":"this"},"effect":"""
            + "{\"putIntoPlay\":{\"card\":" + Shocker + "}}}]}");
        f.World.FirstPlayer = 1;
        var minion = f.Card("01103", DeckType.EncounterDiscardPile);

        f.Reveal("02027", player: -1);
        f.Finish();

        Assert.Equal(DeckType.EngagedEnemiesArea, minion.Area.Type);
        Assert.Equal(1, minion.Area.PlayArea.Player);
    }

    [Theory]
    [InlineData("engagedWithYou")]
    [InlineData("engagedWithFirstPlayer")]
    [InlineData("yourPlayArea")]
    [InlineData("printedDestination")]
    public void ARowCannotNameAPlaceTheCardsTypeAlreadyGives(string where)
    {
        var error = Assert.Throws<AbilityException>(() => AbilityLowering.Book(AbilityCatalog.Parse(Row(
            "{\"putIntoPlay\":{\"card\":\"this\",\"where\":\"" + where + "\"}}"))));

        Assert.Contains($"'{where}' is not a place putIntoPlay names", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AVillainEnteringTheResolversGameAreaTakesNoPlayer()
    {
        var error = Assert.Throws<AbilityException>(() => AbilityLowering.Book(AbilityCatalog.Parse(Row(
            """{"putIntoPlay":{"card":"this","player":"firstPlayer","where":"yourGameArea"}}"""))));

        Assert.Contains("takes no 'player'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    [Rule("rr:minion")]
    public void TheDescriptionSaysEngagedOnlyWhereTheRowStatesAMinion()
    {
        // rr:minion: a minion in play is engaged with a player. The description is written
        // from the row alone, so it names engagement only for a selection that states a minion.
        var minion = new AbilityCardSelection.Filtered(new AbilityCardFilter([]) { Kinds = [CardKind.Minion] });
        var self = new AbilityCardSelection.Bound(AbilityCardBinding.This);

        Assert.Contains("into play engaged with you",
            AbilityEffectPhrase.Sentence(new AbilityEffect.PutIntoPlay(minion, null, false)), StringComparison.Ordinal);
        Assert.Contains("into play engaged with the first player",
            AbilityEffectPhrase.Sentence(new AbilityEffect.PutIntoPlay(minion, AbilityPlayer.FirstPlayer, false)), StringComparison.Ordinal);
        Assert.Equal("Put this card into play.",
            AbilityEffectPhrase.Sentence(new AbilityEffect.PutIntoPlay(self, null, false)));
        Assert.Equal("Put this card into play for the first player.",
            AbilityEffectPhrase.Sentence(new AbilityEffect.PutIntoPlay(self, AbilityPlayer.FirstPlayer, false)));
        Assert.Equal("Put this card into play in your game area.",
            AbilityEffectPhrase.Sentence(new AbilityEffect.PutIntoPlay(self, null, true)));
    }

    private static string Row(string effect) =>
        """{"cards":[{"card":"01006","abilities":[{"trigger":{"timing":"Action","event":"WhenActionTriggered","subject":"this"},"effect":"""
        + effect + "}]}]}";

    private static (AbsorbingManFixture Fixture, Card Source) Board(string effect, int resolver)
    {
        var f = AbsorbingManFixture.Create(players: 2, extra:
            """{"card":"01006","abilities":[{"trigger":{"timing":"Action","event":"WhenActionTriggered","subject":"this"},"effect":"""
            + effect + "}]}");
        var source = f.World.CreateCard("01006",
            f.World.AreaOf(DeckType.SupportsArea, PlayArea.Of(resolver), cardOwner: resolver));
        return (f, source);
    }

    private static void Use(AbsorbingManFixture f, Card source, int resolver)
    {
        f.Runner.ExecuteAction(f.World, new PlayerAction(
            Assert.Single(f.Runner.Actions(f.World, resolver), action => action.Card == source.ObjectId), [], []));
        f.Finish();
    }
}

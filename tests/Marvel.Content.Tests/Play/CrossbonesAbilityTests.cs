using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class CrossbonesAbilityTests
{
    [Theory]
    [InlineData("04058")]
    [InlineData("04059")]
    [InlineData("04060")]
    public void OnlyALiveWeaponAttachmentGrantsPiercing(string face)
    {
        // Printed Crossbones: "While Crossbones has a Weapon attachment, his attacks gain piercing."
        var (world, villain) = Board(face);
        Assert.False(Keywords.Has(world, villain, "piercing", world.Facts));
        world.CreateCard("04065", world.AreaOf(DeckType.UpgradesArea, PlayArea.Villains, villain.ObjectId));
        Assert.False(Keywords.Has(world, villain, "piercing", world.Facts));
        var gun = world.CreateCard("04064", world.AreaOf(DeckType.UpgradesArea, PlayArea.Villains, villain.ObjectId));
        Assert.True(Keywords.Has(world, villain, "piercing", world.Facts));
        Discard.Card(world, gun, "test", []);
        Assert.False(Keywords.Has(world, villain, "piercing", world.Facts));
    }

    [Theory]
    [InlineData("04058")]
    [InlineData("04059")]
    [InlineData("04060")]
    [Rule("rr:boost-boost-icon")]
    [Rule("rr:attach-to")]
    public void AWeaponDealtAsABoostCardIsNotAWeaponAttachment(string face)
    {
        // rr:boost-boost-icon: "the villain is given one facedown card from the encounter deck, as
        // a boost card". rr:attach-to: a card is attached to a game element "as it enters play".
        // A boost card has not entered play, so the Machine Gun lying there is not an attachment
        // Crossbones has.
        var (world, villain) = Board(face);
        var gun = world.CreateCard("04064", world.AreaOf(DeckType.BoostCardsDeck, PlayArea.Villains, villain.ObjectId));
        Assert.Equal(villain.ObjectId, gun.Area.Host);
        Assert.False(Keywords.Has(world, villain, "piercing", world.Facts));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Rule("rr:attach-to.3.1")]
    public void StageTwoFindsMachineGunInEitherPileAndInitializesItsAmmo(bool discarded)
    {
        // An ability causing attachment to a specific game element replaces its attach-to instruction.
        var (world, villain) = Board("04059", players: 2);
        var gun = world.CreateCard("04064", world.AreaOf(discarded ? DeckType.EncounterDiscardPile : DeckType.EncounterDeck));
        world.CreateCard("01104", world.AreaOf(DeckType.EncounterDeck));
        AuthoredCards.Runner().ExecuteReveal(world, villain, 0);
        Assert.Equal(villain.ObjectId, gun.Area.Host);
        Assert.Equal(DeckType.UpgradesArea, gun.Area.Type);
        Assert.Equal(4, gun.Tokens["c_ammo"]);
        Assert.True(Keywords.Has(world, villain, "piercing", world.Facts));
    }

    [Theory]
    [InlineData(false, 4)]
    [InlineData(true, 1)]
    [Rule("rr:status-cards.1")]
    public void HardAsNailsHealsOnlyWhenToughCannotBeGiven(bool alreadyTough, int damage)
    {
        // "A character cannot have more than one status card of each type at a time."
        // 04068 explicitly heals 3 instead when the villain cannot receive tough.
        var (world, villain) = Board("04058");
        villain.TakeDamage(4);
        if (alreadyTough) Statuses.Give(world, villain, "tough");
        var card = world.CreateCard("04068", world.AreaOf(DeckType.RevealingArea));
        AuthoredCards.Runner().ExecuteReveal(world, card, 0);
        Assert.True(Statuses.Has(world, villain, "tough"));
        Assert.Equal(damage, villain.Damage);
    }

    [Fact]
    public void CorneredStaffCountsPrintedBoostsButNotBoostStars()
    {
        // 04071: "Discard 1 [per-player] cards ... Place 1 additional threat here for each boost icon."
        var (world, _) = Board("04058", players: 2);
        var deck = world.AreaOf(DeckType.EncounterDeck);
        world.CreateCard("01104", deck);
        world.CreateCard("04064", deck); // Three boost icons.
        world.CreateCard("04068", deck); // A boost star, no boost icons.
        var card = world.CreateCard("04071", world.AreaOf(DeckType.SideSchemesArea));
        Reveal.Resolve(world, world.Facts, card, 0, []);
        AuthoredCards.Runner().ExecuteReveal(world, card, 0);
        Sequence.Finish(world, world.Facts, AuthoredCards.Runner(), []);
        Assert.Equal(6, card.Tokens["k_threat"]);
        Assert.Equal(2, world.AreaOf(DeckType.EncounterDiscardPile).Cards.Count);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void AssaultActivatesAgainstTheDefeaterInThatPlayersCurrentForm(int defeater, bool hero)
    {
        // 04070: "Crossbones activates against the player who defeated this scheme."
        var (world, villain) = Board("04058", players: 2);
        if (!hero) Forms.Change(world.Seats[defeater], world.Facts);
        Statuses.Give(world, villain, "stunned");
        Statuses.Give(world, villain, "confused");
        var scheme = world.CreateCard("04070", world.AreaOf(DeckType.SideSchemesArea));

        Defeat.Scheme(world, world.Facts, scheme, "defeat", [], by: defeater,
            recordOn: new Occurrence(1, []));
        Sequence.Finish(world, world.Facts, AuthoredCards.Runner(), []);

        Assert.Equal(!hero, Statuses.Has(world, villain, "stunned"));
        Assert.Equal(hero, Statuses.Has(world, villain, "confused"));
        Assert.Equal(DeckType.EncounterDiscardPile, scheme.Area.Type);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FullAutoOnlyDiscardsBoostCardsInHeroForm(bool hero)
    {
        // 04067's alter-ego branch gains surge; only its hero branch discards Crossbones' ATK cards.
        var (world, _) = Board("04058");
        if (!hero) Forms.Change(world.Seats[0], world.Facts);
        var deck = world.AreaOf(DeckType.EncounterDeck);
        world.CreateCard("01104", deck);
        var boost = world.CreateCard("04064", deck);
        var treachery = world.CreateCard("04067", world.AreaOf(DeckType.RevealingArea));
        var runner = AuthoredCards.Runner();

        Assert.Single(runner.WhenRevealedAbilities(world, treachery, 0));
        runner.ExecuteReveal(world, treachery, 0);

        Assert.Equal(hero ? DeckType.EncounterDiscardPile : DeckType.DealtEncounterCardsDeck, boost.Area.Type);
        Assert.Single(deck.Cards);
        Assert.Equal(hero ? 0 : 1, world.AreaOf(DeckType.DealtEncounterCardsDeck, PlayArea.Of(0)).Cards.Count);
    }

    private static (World World, Card Villain) Board(string face, int players = 1)
    {
        var facts = CardCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));
        var world = new World(facts, players);
        for (int player = 0; player < players; player++)
        {
            var seat = world.CreateSeat("p" + player);
            seat.IdentityCard = world.CreateCard("01001a,01001b", seat.Hero);
        }
        world.Abilities = AuthoredCards.Runner();
        return (world, world.CreateCard(face, world.AreaOf(DeckType.VillainArea)));
    }
}



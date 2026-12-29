using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;
using static Marvel.Content.Tests.Play.ScarletWitchBoards;

namespace Marvel.Content.Tests.Play;

// Actual production rows on synthetic boards; no public pack admission.
public sealed class ScarletWitchBoostCountTests
{
    private const string ChaosManipulation = "15027";

    [Fact]
    [Rule("rr:would")]
    public void TheCrestRaisesAChaosManipulationCountSoLuminousAttacks()
    {
        // rr:would: "establishes a higher timing priority for those abilities than
        // interrupts to the same triggering condition without the word 'would.'"
        // Ruling 310c4caa404d0f5a: Luminous's "2 or more boost icons" is a count
        // Chaos Control and the Crest can change.
        var runner = AuthoredCards.Runner();
        var world = Board();
        var identity = world.Seats[0].IdentityCard;
        var crest = InPlay(world, Crest, DeckType.UpgradesArea);
        var luminous = world.CreateCard(Luminous, world.AreaOf(DeckType.EncounterDiscardPile));
        var top = Stack(world, OneBoost)[0];
        Reveal(world, runner, ChaosManipulation);
        var counts = new List<string>();
        var seen = Drive(world, runner, prompt =>
        {
            if (IsCount(world, prompt))
                counts.Add(string.Join(",", prompt.Affordances.Select(offer => world.Cards[offer.AnchorId].FaceId)));
            if (IsCount(world, prompt) && OfferOn(prompt, crest) is { } exhaust) return Decision.Take(exhaust.Id);
            if (prompt.Affordances.Count == 2 && prompt.Affordances.All(offer => offer.AnchorId == crest.ObjectId))
                return Decision.Take(prompt.Affordances[0].Id);
            return null;
        });
        // The would interrupt is offered alone first; the Crest follows in its own tier.
        Assert.Equal([Hero, Crest], counts.Take(2));
        Assert.Equal(DeckType.EncounterDiscardPile, top.Area.Type);
        Assert.False(crest.Ready);
        Assert.Equal(DeckType.EngagedEnemiesArea, luminous.Area.Type);
        // Luminous attacks undefended for her printed 2.
        Assert.Equal(2, identity.Damage);
        Assert.NotEmpty(seen);
    }

    [Fact]
    [Rule("rr:replacement-effect.1")]
    public void ChaosControlCountsTheNextCardInsteadAndIsLimitedOncePerPhase()
    {
        // rr:replacement-effect.1: a replacement "replaces the resolution of a triggering condition".
        var runner = AuthoredCards.Runner();
        var world = Board();
        var identity = world.Seats[0].IdentityCard;
        var luminous = world.CreateCard(Luminous, world.AreaOf(DeckType.EncounterDiscardPile));
        var cards = Stack(world, ZeroBoost, TwoBoost, OneBoost);
        Reveal(world, runner, ChaosManipulation);
        int offered = 0;
        Drive(world, runner, prompt =>
        {
            if (IsCount(world, prompt) && OfferOn(prompt, identity) is { } chaos)
            {
                offered++;
                return Decision.Take(chaos.Id);
            }
            return null;
        });
        // Stampede (1) is replaced by Charge (2), so Luminous enters and attacks.
        Assert.All(cards[1..], card => Assert.Equal(DeckType.EncounterDiscardPile, card.Area.Type));
        Assert.Equal(DeckType.EngagedEnemiesArea, luminous.Area.Type);
        Assert.Equal(2, identity.Damage);
        // Luminous's own count discards Advance (0); Chaos Control is spent this phase.
        Assert.Equal(DeckType.EncounterDiscardPile, cards[0].Area.Type);
        Assert.Equal(1, offered);
    }

    [Fact]
    [Rule("rr:identity.4")]
    public void AnUnobservedCountOpensNoWindow()
    {
        // rr:identity.4: "The facedown side of an identity card is considered to be
        // out of play", so the alter-ego has no Chaos Control and there is no Crest.
        var runner = AuthoredCards.Runner();
        var world = Board(AlterEgo);
        var luminous = world.CreateCard(Luminous, world.AreaOf(DeckType.EncounterDiscardPile));
        Stack(world, OneBoost);
        Reveal(world, runner, ChaosManipulation);
        var seen = Drive(world, runner, _ => null);
        Assert.DoesNotContain(seen, prompt => IsCount(world, prompt));
        Assert.Equal(DeckType.EngagedEnemiesArea, luminous.Area.Type);
        // One boost icon: Luminous does not activate.
        Assert.Equal(0, world.Seats[0].IdentityCard.Damage);
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 2)]
    [Rule("rr:basic-power.1.1")]
    public void TheCrestChangesTheCountScarletWitchTheAllyAddsToHerBasicAttack(bool crestUsed, int damage)
    {
        // Ruling 4e1ff06e6c235760: "The specific timing point in which you can trigger the
        // Crest or Chaos Control is when you are using Gambit's THW or ATK, as this is when
        // you're 'counting' the boost icons." 14002 counts the same way: "For each boost icon
        // discarded this way, Scarlet Witch gets +1 to that power for this use." Her ATK is 1,
        // Stampede prints one boost icon, and the Crest adds one for this count.
        var runner = AuthoredCards.Runner();
        var world = Board();
        var villain = world.AreaOf(DeckType.VillainArea).Cards[0];
        var crest = InPlay(world, Crest, DeckType.UpgradesArea);
        var wanda = InPlay(world, "14002", DeckType.AlliesArea);
        var top = Stack(world, OneBoost)[0];
        int windows = 0;

        AllyBasicPowers.AllyPower(world, world.Facts, wanda, villain, BasicPowers.AttackVerb, []);
        Drive(world, runner, prompt =>
        {
            if (IsCount(world, prompt)) windows++;
            if (OfferOn(prompt, wanda) is { } interrupt) return Decision.Take(interrupt.Id);
            if (!crestUsed) return null;
            if (IsCount(world, prompt) && OfferOn(prompt, crest) is { } exhaust) return Decision.Take(exhaust.Id);
            if (prompt.Affordances.Count == 2 && prompt.Affordances.All(offer => offer.AnchorId == crest.ObjectId))
                return Decision.Take(prompt.Affordances[0].Id);
            return null;
        });

        // The count opened its interrupt window while the discard's icons were being counted.
        Assert.True(windows > 0);
        Assert.Equal(DeckType.EncounterDiscardPile, top.Area.Type);
        Assert.Equal(!crestUsed, crest.Ready);
        Assert.Equal(damage, villain.Damage);
    }
}
